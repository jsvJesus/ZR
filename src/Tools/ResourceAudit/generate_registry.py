"""Deterministic source/data inventory. Reads files only; does not run SO or .NET code.

Run from the repository root: python src/Tools/ResourceAudit/generate_registry.py
Outputs docs/audit/{item,resource}-*.json and the native NPC metadata snapshot.
This is an offline data tool, not an application or test runner.
"""
from __future__ import annotations
import base64
import collections
import hashlib
import json
import os
from pathlib import Path
import re
import struct
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[3]
PACKS = ROOT / "bin/packs"
OUT = ROOT / "docs/audit"
CLASS_FILES = {"AMMO": "ammo", "ARTIFACT": "artifacts", "BUFF": "consumables",
               "CLOTH": "clothing", "EXPLOSION": "explosives", "GADGET": "gadgets",
               "LOOT": "loot", "PART": "parts", "WEAPON": "weapons"}
SYSTEM = {0, 11010, 11020, 11021, 11025, 11030, 11031, 11035}
SLOT_NAMES = dict(zip(range(101, 134), "Head Body Legs Hands Helmet Eyes Mouth Ears UnderwearLegs UnderwearBody Underpants Undershirt UnderwearFoot MiddleShirt Hat CosmeticHat Jacket CosmeticBody Pants CosmeticPants Gloves CosmeticGloves Shoes CosmeticShoes Vest Armor Backpack Feet Arms Hair Moustache Beard Belt".split()))
MODEL_EXTS = {".model", ".visual", ".mfm"}
PATH_EXTS = MODEL_EXTS | {".primitives", ".animation", ".dds", ".tga", ".bmp", ".png", ".jpg", ".wav", ".ogg", ".mp3", ".bank", ".xml", ".fx", ".sco", ".scb", ".particle"}

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def rel(path):
    return path.relative_to(ROOT).as_posix()

def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2, sort_keys=True) + "\n", encoding="utf-8")

def decode(value):
    if isinstance(value, list): return [decode(v) for v in value]
    if isinstance(value, dict):
        if list(value) == ["$tuple"]: return tuple(decode(v) for v in value["$tuple"])
        return {int(k[3:]) if k.startswith("$i:") else k[3:] if k.startswith("$s:") else k: decode(v) for k, v in value.items()}
    return value

def strings(value, field=""):
    if isinstance(value, str): yield field, value.strip().replace("\\", "/")
    elif isinstance(value, dict):
        for key, child in value.items(): yield from strings(child, field + "/" + str(key))
    elif isinstance(value, (list, tuple)):
        for i, child in enumerate(value): yield from strings(child, field + "/" + str(i))

def positive(value):
    if isinstance(value, dict): return any(positive(v) for v in value.values())
    if isinstance(value, (list, tuple)): return any(positive(v) for v in value)
    return isinstance(value, (int, float)) and value > 0

def section(path):
    data = path.read_bytes()
    if data[:4] != b"EN\xa1b":
        def xml(node): return (node.tag, (node.text or "").strip(), [xml(c) for c in node])
        return xml(ET.fromstring(data))
    if data[4] != 0: raise ValueError("unsupported PackedSection version")
    offset, table = 5, []
    while data[offset]:
        end = data.index(0, offset)
        table.append(data[offset:end].decode("utf-8"))
        offset = end + 1
    def parse(name, memory, kind=0, depth=0):
        if depth > 128: raise ValueError("PackedSection depth exceeds 128")
        if kind == 0:
            count = struct.unpack_from("<h", memory)[0]
            payload = 6 + count * 6
            previous = struct.unpack_from("<I", memory, 2)[0]
            own = previous & 0xfffffff
            children = []
            for i in range(count):
                key, end = struct.unpack_from("<hI", memory, 6 + i * 6)
                start_pos, end_pos = previous & 0xfffffff, end & 0xfffffff
                if not 0 <= start_pos <= end_pos <= len(memory) - payload: raise ValueError("invalid PackedSection child range")
                children.append(parse(table[key], memory[payload+start_pos:payload+end_pos], end >> 28, depth + 1))
                previous = end
            return (name, parse(name, memory[payload:payload+own], struct.unpack_from("<I", memory, 2)[0] >> 28, depth+1)[1], children)
        if kind == 1: text = memory.decode("utf-8", errors="replace")
        elif kind == 2: text = str(int.from_bytes(memory, "little", signed=True))
        elif kind == 3: text = " ".join(map(str, struct.unpack("<" + "f"*(len(memory)//4), memory)))
        elif kind == 4: text = "true" if memory else "false"
        elif kind == 5: text = base64.b64encode(memory).decode()
        else: raise ValueError("invalid PackedSection type")
        return (name, text, [])
    return parse("root", data[offset+1:])

def walk(node, field=""):
    field += "/" + node[0]
    yield field, node[0], node[1]
    for child in node[2]: yield from walk(child, field)

def main():
    paths = sorted((p for p in PACKS.rglob("*") if p.is_file()), key=lambda p: p.as_posix().casefold())
    files = {p.relative_to(PACKS).as_posix().casefold(): p for p in paths}
    consumers = collections.defaultdict(set)
    dependencies, metadata_errors, metadata_details, animation_actions = {}, {}, {}, {}
    def resolve(reference, texture=False):
        reference = reference.strip().replace("\\", "/")
        if reference.lower().startswith("packs/"): reference = reference[6:]
        if reference.lower().startswith("data/objectsdepot/"): reference = "models/" + reference[18:]
        if ":" in reference or any(p in ("", ".", "..") for p in reference.split("/")):
            return None, "unsafe or invalid relative asset path"
        candidates = [reference]
        if reference.lower().startswith("models/"): candidates.append("objects/" + reference[7:])
        if texture: candidates += [str(Path(p).with_suffix(".dds")).replace("\\", "/") for p in candidates]
        for p in candidates:
            if p.casefold() in files: return files[p.casefold()].relative_to(PACKS).as_posix(), None
        return None, "resource absent from local bin/packs (checked " + ", ".join(candidates) + ")"

    def dependency(reference, field, kind, blocking=True):
        path, reason = resolve(reference, kind == "texture")
        candidate = reference.replace("\\", "/")
        if candidate.lower().startswith("packs/"): candidate = candidate[6:]
        case_matches = None
        if path:
            if candidate.casefold() == path.casefold(): case_matches = candidate == path
            elif candidate.lower().startswith("models/") and ("objects/" + candidate[7:]).casefold() == path.casefold():
                case_matches = "objects/" + candidate[7:] == path
            elif kind == "texture":
                dds = str(Path(candidate).with_suffix(".dds")).replace("\\", "/")
                if dds.casefold() == path.casefold(): case_matches = dds == path
        return {"field": field, "reference": reference, "kind": kind, "path": path,
                "status": "present" if path else "missing", "reason": reason, "pathCaseMatches":case_matches,"requiredForCurrentConsumer": blocking}

    for path in paths:
        if path.suffix.lower() not in MODEL_EXTS: continue
        key = path.relative_to(PACKS).as_posix()
        result = []
        try:
            node = section(path)
            top = {c[0]: c[1] for c in node[2]}
            all_nodes = list(walk(node))
            metadata_details[key] = {"nodefullVisual":top.get("nodefullVisual"),"nodelessVisual":top.get("nodelessVisual"),"parent":top.get("parent"),"embeddedSkeletonNodes":sum(tag=="node" and "/renderSet/" not in field for field,tag,_ in all_nodes),"animations":sum(c[0]=="animation" for c in node[2]),"actions":sum(c[0]=="action" for c in node[2])}
            if key == "characters2/basemodel/StalkerBase2.model":
                for child in node[2]:
                    fields = {c[0]:c[1] for c in child[2]}
                    if child[0] in ("animation", "action") and fields.get("name"):
                        animation_actions[fields["name"]] = {"kind":child[0],"nodes":fields.get("nodes"),"animation":fields.get("animation")}
            if path.suffix.lower() == ".model":
                visual = top.get("nodefullVisual") or top.get("nodelessVisual")
                if visual: result.append(dependency(visual if visual.endswith(".visual") else visual + ".visual", "visual", "visual"))
                elif top.get("parent"):
                    v = top["parent"]
                    result.append(dependency(v if v.endswith(".model") else v + ".model", "parent", "model"))
                else: metadata_errors[key] = "model has no visual or parent reference"
            if path.suffix.lower() == ".visual": result.append(dependency(str(Path(key).with_suffix(".primitives")).replace("\\", "/"), "visual/primitives", "primitives"))
            for field, tag, text in all_nodes:
                text = text.strip().replace("\\", "/")
                if not text: continue
                if tag == "mfm": result.append(dependency(text, field, "material"))
                elif tag == "Texture": result.append(dependency(text, field, "texture"))
                elif tag == "nodes" and "animation" in field:
                    result.append(dependency(text if text.endswith(".animation") else text + ".animation", field, "animation", False))
                elif tag == "fx": result.append(dependency(text, field, "shader", False))
            dependencies[key] = result
        except (ValueError, IndexError, KeyError, struct.error, ET.ParseError, UnicodeDecodeError) as error:
            metadata_errors[key] = type(error).__name__ + ": " + str(error)

    def required_issues(model):
        issues, seen = set(), set()
        def visit(reference, depth=0):
            target, reason = resolve(reference)
            if reason: issues.add("model '" + reference + "': " + reason); return
            if target in seen: return
            seen.add(target)
            if depth > 32: issues.add("resource nesting exceeds 32 at '" + target + "'"); return
            if target in metadata_errors: issues.add(target + ": " + metadata_errors[target])
            for dep in dependencies.get(target, []):
                if not dep["requiredForCurrentConsumer"]: continue
                if not dep["path"]: issues.add(target + ": missing " + dep["kind"] + " '" + dep["reference"] + "'")
                elif dep["kind"] in ("model", "visual", "material"): visit(dep["path"], depth + 1)
        visit(model)
        return sorted(issues), sorted(seen)

    def module_slots(item, cls):
        cat, ident, slots = item.get("GameplayCategory", item.get("Category")), item["TypeID"], item.get("SlotType", [])
        module = item.get("EquipmentModule")
        if cls == "CLOTH":
            if ident == 14020 or module == "HeadDevice": return ["HelmetDevice"]
            if module == "Visor": return ["HelmetVisor"]
            if cat in (18, 64) and ident != 17995 and 107 in slots and set(slots) <= {106,107}: return ["Mouth"]
            if cat == 21 and 133 in slots and set(slots) <= {125,133}: return ["Belt"]
        if cls == "LOOT" and (ident in (802216,802217,802225,802231) or module == "ArmorPlate"): return ["ArmorPlate"]
        if cls == "ARTIFACT" and item.get("Equipable"): return ["Artifact1", "Artifact2", "Artifact3"]
        return []

    def appearance(item, cls):
        if cls != "CLOTH" or item["TypeID"] in SYSTEM or not item.get("ModelNames"): return None
        default = item["TypeID"] in (27520,27525,54810) and any("adidas" in v for v in item["ModelNames"].values())
        if not default and (positive(item.get("Defence")) or positive(item.get("EquipEffect")) or item.get("AddInventorySlots",0) > 0 or module_slots(item,cls) or item.get("WearableCategory", "").lower() == "equipment"): return None
        groups = {102:"Jacket",110:"Jacket",112:"Jacket",114:"Jacket",117:"Jacket",118:"Jacket",103:"Pants",109:"Pants",111:"Pants",119:"Pants",120:"Pants",128:"Shoes",113:"Shoes",123:"Shoes",124:"Shoes",101:"Head",104:"Hands",121:"Hands",122:"Hands",130:"Hair",131:"Moustache",132:"Beard",106:"Eyes",107:"Mouth",108:"Ears",115:"Hat",116:"Hat"}
        slots = item.get("SlotType", [])
        if not slots or any(s not in groups for s in slots): return None
        result = {groups[s] for s in slots}
        return next(iter(result)) if len(result) == 1 else None

    items, sources, all_ids = [], [], []
    events_path = PACKS / "sounds/available-events.txt"
    events = set(events_path.read_text(encoding="utf-8-sig").splitlines())
    supported_effects = {170,214,409,417,508,515,801,807}
    npc_presets = {"Trader":[35010,36015,52020],"Medic":[31030,36015,52020],"Technician":[30020,30070,56020],"Guard":[36020,36025,56010]}
    for cls, filename in CLASS_FILES.items():
        path = PACKS / "items/definitions" / (filename + ".json")
        data = decode(json.loads(path.read_text(encoding="utf-8-sig")))
        source = PACKS / "items" / (cls + ".pyson")
        original = [int(v) for v in re.findall(rb'"TypeID"\s*:\s*(-?\d+)', source.read_bytes())]
        ids = [item["TypeID"] for item in data]
        sources.append({"class":cls,"source":rel(source),"sourceSha256":sha(source),"json":rel(path),"jsonSha256":sha(path),"sourceCount":len(original),"effectiveCount":len(ids),"missingIds": sorted(set(original)-set(ids)),"newIds":sorted(set(ids)-set(original))})
        for item in data:
            ident, raw_slots = item["TypeID"], item.get("SlotType", [])
            editor = item.get("_editor", {})
            group = appearance(item, cls)
            modules = module_slots(item, cls)
            weapon_slot = item.get("weaponSlot", 2 if item.get("GunType") in (1,2) else 1)
            slots = (["PrimaryWeapon", "SecondaryPrimaryWeapon"] if weapon_slot == 1 else ["SecondaryWeapon"] if weapon_slot == 2 else []) if cls == "WEAPON" else modules
            combat = cls == "CLOTH" and (127 in raw_slots or any(s in (105,125,126) for s in raw_slots) or positive(item.get("Defence")) or item.get("WearableCategory", "").lower() == "equipment")
            if not slots and combat and not group: slots = [SLOT_NAMES[s] for s in raw_slots if s in SLOT_NAMES]
            visible = {"PrimaryWeapon","SecondaryPrimaryWeapon","SecondaryWeapon","Helmet","Armor","Gloves","Backpack","Mouth","Belt","HelmetDevice","HelmetVisor","ArmorPlate","Artifact1","Artifact2","Artifact3"}
            slots = [s for s in slots if s in visible]
            if group or ident in SYSTEM: slots = []
            gameplay_category = item.get("GameplayCategory", item.get("Category",0))
            part = cls == "PART" and item.get("CanDetach") and (gameplay_category in (54,55,11,7,30,61) or (gameplay_category==9 and item.get("PartType")==2))
            kind = "system" if ident in SYSTEM else "customization" if group else "equipment" if slots else "weapon-module" if part else "inventory"
            issues, refs, model_paths = [], [], set()
            if ident in SYSTEM: issues.append("System/body/error template: retained by ID, not available for item grants.")
            enabled = editor.get("enabled", editor.get("Enabled", True))
            if not enabled: issues.append("Definition is disabled in the catalog.")
            if cls == "WEAPON" and not slots: issues.append("Unsupported weaponSlot: current weapon slots require 1 or 2.")
            if cls == "WEAPON" and not item.get("ModelPath"): issues.append("Weapon ModelPath is missing.")
            if cls == "CLOTH" and ident not in SYSTEM:
                if not slots and not group: issues.append("Clothing has no supported equipment/module slots or compatible appearance group.")
                if not item.get("ModelNames"): issues.append("Clothing has no base ModelNames for the character composition consumer.")
            future = []
            effect_entries = ([item["Effect"]] if isinstance(item.get("Effect"), dict) else []) + (item.get("SubEffects",[]) if isinstance(item.get("SubEffects"),list) else [])
            effect_ids = sorted({x.get("Effect") for x in effect_entries if isinstance(x,dict) and isinstance(x.get("Effect"),int)})
            can_use = item.get("CanUse",False) and cls in ("BUFF", "LOOT")
            action = "none"
            if can_use:
                good_time = isinstance(item.get("Action_use_time"),(int,float)) and 0 <= item["Action_use_time"] <= 300
                healing = isinstance(item.get("Effect"),dict) and item["Effect"].get(0,0) > 0
                if item.get("NY_teleport") or item.get("art_save_teleport"): reason = "teleport action requires the world-transition subsystem"
                elif item.get("RandomEffect"): reason = "RandomEffect has no current consumable executor"
                elif not good_time or not (healing or supported_effects.intersection(effect_ids)): reason = "Action_use_time/effects are absent, invalid or unsupported by ItemUseDefinition"
                else: reason = None
                action = "blocked" if reason else "consumable"
                if reason: issues.append("Declared use action unavailable: " + reason + ".")
            if cls == "EXPLOSION": future.append("Throw/explosion execution: roadmap 9; inventory stacking is supported.")
            if cls == "GADGET": future.append("Special gadget actions require their subsystem; inventory transport is supported.")
            if cls == "PART" and not part: future.append("Non-detachable/unsupported part is a carried component; crafting/repair: roadmap 14.")
            unsupported = sorted(set(effect_ids)-supported_effects)
            if action == "consumable":
                issues.extend("Declared use effect " + str(effect) + " has no PlayerConsumableEffects executor." for effect in unsupported)
            if unsupported: future.append("Consumable effects without current PlayerConsumableEffects executor: " + ", ".join(map(str, unsupported)))
            tracker_bindings = []
            for field, value in strings(item):
                if field.startswith("/_meta_"): continue
                if field.startswith("/tracker/") and "hand_actionHvat" in field and value:
                    tracker_bindings.append({"field":field,"name":value,"baseModel":"characters2/basemodel/StalkerBase2.model","binding":animation_actions.get(value),"status":"declared-in-base-model" if value in animation_actions else "unresolved-name"})
                ext = Path(value).suffix.lower()
                if ext not in PATH_EXTS or not ("/" in value or ext == ".model"): continue
                kind_ref = "model" if ext == ".model" else "texture" if ext in (".dds",".tga",".bmp",".png",".jpg") else "source-reference"
                required = field.startswith(("/ModelNames","/AlternativeModelsList")) or (not group and field.startswith(("/ModelPath","/OnFlorModel","/IconName")))
                record = dependency(value, field, kind_ref, required)
                refs.append(record)
                if record["path"]: consumers[record["path"]].add("item:"+str(ident)+":"+field)
                if ext == ".model" and record["requiredForCurrentConsumer"]: model_paths.add(value)
                if field == "/IconName" and not group and not record["path"]: issues.append("IconName resource missing: '"+value+"'.")
            if not item.get("IconName") and kind not in ("system", "customization"): issues.append("Inventory IconName is missing.")
            closure = set()
            for model in sorted(model_paths):
                errors, deps = required_issues(model)
                issues.extend(errors)
                closure.update(deps)
                for target in deps: consumers[target].add("item:"+str(ident)+":dependency")
            sound = item.get("InventorySound", "")
            sound_event = "event:/ui/inventory/put/" + sound if sound else None
            presets = sorted(name for name, members in npc_presets.items() if ident in members)
            items.append({"typeId":ident,"class":cls,"categoryId":item.get("Category",0),"source":rel(source),"definition":rel(path),"scriptName":item.get("_script_name_",""),"enabled":enabled,"systemTemplate":ident in SYSTEM,"role":kind,"allowedSlots":slots,"sourceSlots":raw_slots,"customizationGroup":group,"skinId":-ident if group else None,"stackLimit":editor.get("maxStack",editor.get("MaxStack",1000 if cls in ("AMMO","EXPLOSION","LOOT") else 1)),"maxCondition":item.get("MaxCondition"),"dropOnDeath":editor.get("dropOnDeath",editor.get("DropOnDeath",True)),"sourceDropPercent":item.get("DropPercent"),"use":action,"canUseSource":bool(item.get("CanUse")),"effects":effect_ids,"futureMechanics":future,"resources":refs,"modelDependencyClosure":sorted(closure),"inventorySound":{"source":sound,"candidateEvent":sound_event,"available":sound_event in events if sound_event else False,"consumer":"No InventorySound consumer in current C#; event names are candidates, not confirmed playback."},"npcAppearancePresets":presets,"isReady":not issues,"status":("blocked-" if issues else "ready-")+kind,"issues":sorted(set(issues))})
            all_ids.append(ident)
            items[-1]["trackerClipBindings"] = tracker_bindings
            items[-1]["gameplayCategoryId"] = gameplay_category
            if group:
                items[-1]["skinId"] = {27520:1,27525:2,54810:3}.get(ident, -ident)
                items[-1]["appearanceOwnership"] = "baseline-default" if ident in (27520,27525,54810) else "explicit-account-ownership-or-held-item; removing last held item revokes inventory selection"

    npc_source = ROOT / "sdk/scripts/common/data/AdditionalNPCParametersData.json"
    npc_data = json.loads(npc_source.read_text(encoding="utf-8-sig"))
    quests = ROOT / "sdk/scripts/common/data/Quests/QuestsAutogenerator"
    questers = sorted(p.stem for p in quests.glob("*.json"))
    npc_fields = {"npcID","ru_name","en_name","prof_name","head_preset_name","BarterListName","space","fractionID"}
    npc_snapshot = {"schemaVersion":1,"source":rel(npc_source),"sourceSha256":sha(npc_source),"questSources":[{"path":rel(p),"sha256":sha(p)} for p in sorted(quests.glob("*.json"))],"questers":questers,"records":{name:{field:value for field,value in npc.items() if field in npc_fields} for name,npc in npc_data.items() if isinstance(npc,dict)}}
    write(PACKS/"config/npc-catalog.json", npc_snapshot)
    actors = []
    for template, npc in sorted(npc_data.items()):
        if not isinstance(npc,dict) or npc.get("npcID",0) <= 0: continue
        profession = npc.get("prof_name","")
        trade = bool(npc.get("BarterListName")) or "trader" in template.lower() or profession in ("TRADER","WEAPONER","ARMORER","BARMAN")
        preset = "Medic" if profession == "DOCTOR" else "Technician" if profession in ("ENGINEER","ARMORER") or "repair" in template.lower() else "Guard" if "guard" in template.lower() else "Trader" if trade else "Civilian"
        actors.append({"npcId":npc["npcID"],"templateId":template,"source":rel(npc_source),"appearanceConsumer":"NpcAppearance.Load/CharacterLoader.LoadIdle","currentPreset":preset,"equipmentTypeIds":npc_presets.get(preset,[27520,27525,54810]),"sourceHeadPreset":npc.get("head_preset_name",""),"sourceLocation":npc.get("space",""),"barterList":npc.get("BarterListName",""),"questMetadataAvailable":template in questers,"limitations":["Source head preset is retained metadata; source-specific face resolution is unavailable.","Trade/quest candidates do not implement trading or quest execution (roadmap 14)."]})

    actor_resources = []
    def actor_resource(kind, name, model, source, field, type_id=None, limits=None):
        model = model.replace("\\", "/")
        target, reason = resolve(model)
        errors, closure = required_issues(model)
        if reason: errors.append(reason)
        if target:
            consumers[target].add("actor:" + kind + ":" + source + ":" + field)
            for child in closure: consumers[child].add("actor:" + kind + ":dependency")
        actor_resources.append({"kind":kind,"name":name,"modelPath":target or model,"source":source+":"+field,"sourceSha256":sha(ROOT/source),"typeId":type_id,"isReady":not errors,"issues":sorted(set(errors)),"limitations":limits or [],"authoredModelPath":model})

    containers_source = ROOT/"sdk/scripts/common/EnumProps/Containers.json"
    for ident, model in json.loads(containers_source.read_text(encoding="utf-8-sig"))["model_index"]["values"]:
        actor_resource("LootContainer", "SO container " + str(ident), model, rel(containers_source), "model_index/"+str(ident), limits=["Container.pyc_dis explicitly binds modelSelect to this enum and search/open interaction; current loot rules supply contents."])
    box_source = ROOT/"sdk/scripts/common/data/box_models.pyson"
    box_import = ROOT/"server/Data/imported/world/sdk/scripts/common/data/box_models.json"
    if box_import.exists():
        for ident, box in decode(json.loads(box_import.read_text(encoding="utf-8-sig"))).items():
            if isinstance(box,dict) and isinstance(box.get("normal"),str):
                actor_resource("LootCrate", box.get("name", "SO box " + str(ident)), box["normal"], rel(box_source), str(ident)+"/normal", limits=["Visual reuse only: BoxStatus/AgroBox source defines movable cargo and damage phases; cargo/damage mechanics are not transplanted into loot crates."])
    creature_config = ROOT/"sdk/scripts/common/data/Creatures/__config__.json"
    model_root = json.loads(creature_config.read_text(encoding="utf-8-sig"))["models_root"]
    archive = ROOT/"server/Data/imported/creatures"
    for imported in sorted(archive.rglob("*.json")):
        data = decode(json.loads(imported.read_text(encoding="utf-8-sig")))
        if not isinstance(data,dict) or not isinstance(data.get("model"),str): continue
        source = imported.relative_to(archive).with_suffix(".pyson").as_posix()
        if not (ROOT/source).is_file(): continue
        actor_resource("MobSpawn", Path(source).parent.name + "/" + Path(source).stem, model_root + data["model"], source, "model", limits=["models_root is explicit in Creatures/__config__.json and Creature.pyc_dis; static model preview only, AI/combat/creature animation state execution remains roadmap 11."])
    for source in sorted((ROOT/"sdk/scripts/common/data/Monsters").glob("*.json")):
        data = json.loads(source.read_text(encoding="utf-8-sig"))
        if isinstance(data.get("model"),str):
            actor_resource("MobSpawn", "Monster/"+source.stem, data["model"], rel(source), "model", limits=["Explicit Monster model binding; static preview only, monster AI/state machine not executed."])
    for item in items:
        if item["class"] != "ARTIFACT": continue
        models = [r for r in item["resources"] if r["kind"]=="model" and (r["field"] in ("/OnFlorModel","/ModelPath") or r["field"].startswith("/ModelNames/"))]
        if models:
            model = next((r for r in models if r["path"]), models[0])
            actor_resource("LootSpawn", "Artifact ["+str(item["typeId"])+"]", model["reference"], item["source"], model["field"], item["typeId"], ["DroppedItem.pyc_dis explicitly uses OnFlorModel; current LootSpawn preserves the item TypeID. Anomaly extraction/QTE remains roadmap 13."])
    actor_blockers = [
        {"kind":"Gatherable","reason":"No confirmed source mapping from an actual harvest/herb actor to a model was found. Flora-looking filenames and TriggerObject/DungeonButton enum membership alone do not prove gatherable semantics. Existing manual Gatherable.InteractionModel remains supported.","sources":["sdk/scripts/common/EnumProps/ModelSelector.json","sdk/scripts/common/EnumProps/DungeonButton.json","sdk/scripts/client/TriggerObject.pyc_dis"]},
        {"kind":"LootCorpse","reason":"Original avatar/creature corpses reuse dynamic actor composition and death animation, not a separately confirmed static corpse catalog. Container enum corpse-looking paths remain classified as explicit source containers. Existing manual LootCorpse.InteractionModel remains supported.","sources":["sdk/scripts/client/Avatar.pyc_dis","sdk/scripts/client/Creature.pyc_dis","sdk/scripts/common/EnumProps/Containers.json"]}
    ]
    write(PACKS/"config/actor-resources.json", {"schemaVersion":1,"items":sorted(actor_resources,key=lambda item:(item["kind"],item["name"],item["source"]))})
    for path, deps in dependencies.items():
        for dep in deps:
            if dep["path"]: consumers[dep["path"]].add("asset:"+path+":"+dep["field"])

    resources = []
    for path in paths:
        key = path.relative_to(PACKS).as_posix()
        ext = path.suffix.lower()
        if ext not in PATH_EXTS and ext not in (".fcd",".spt",".ctree",".texformat"): continue
        category = "model" if ext in (".model",".sco",".scb") else "mesh" if ext in (".visual",".primitives") else "texture-ui" if ext in (".dds",".tga",".png",".bmp",".jpg") else "animation" if ext in (".animation",".fcd") else "sound" if ext in (".wav",".ogg",".mp3",".bank") else "material" if ext in (".mfm",".fx") else "particles" if key.startswith(("particles/","sfx/")) else "other"
        resources.append({"path":key,"kind":category,"bytes":path.stat().st_size,"metadataSha256":sha(path) if ext in MODEL_EXTS else None,"metadata":metadata_details.get(key),"consumers":sorted(consumers[key]),"dependencies":dependencies.get(key,[]),"metadataIssue":metadata_errors.get(key),"provenance":"local bin/packs snapshot; licensing/author permissions not established by filesystem presence","coverage":"metadata association only; no rendering, playback or binary mesh validation"})

    sdk_extensions = PATH_EXTS | {".fla",".swf",".as",".gif",".xbm",".xpm",".fcd",".skc",".spt",".ctree",".texformat",".def",".msk"}
    source_duplicates = collections.defaultdict(list)
    sdk_count = 0
    for path in sorted((ROOT/"sdk").rglob("*")):
        if not path.is_file() or path.suffix.lower() not in sdk_extensions: continue
        sdk_count += 1
        ext, digest = path.suffix.lower(), sha(path)
        source_duplicates[digest].append(rel(path))
        key = rel(path)
        counterpart, _ = resolve(path.relative_to(ROOT/"sdk").as_posix())
        exact_duplicate = None
        if counterpart and sha(PACKS/counterpart) == digest:
            exact_duplicate = counterpart
            source_duplicates[digest].append("bin/packs/"+counterpart)
        kind = "authoring-ui" if ext in (".fla",".swf",".as") else "source-configuration" if ext in (".def",".msk",".xml") else "source-resource"
        resources.append({"path":key,"kind":kind,"bytes":path.stat().st_size,"sourceSha256":digest,"consumers":["SDK study/import source"],"runtimeCounterpart":counterpart,"identicalRuntimeCopy":exact_duplicate,"status":"study-only" if ext in (".fla",".as",".swf") else "source-only","blocker":"FLA/ActionScript are authoring/study inputs, not executable UI runtime." if ext in (".fla",".as",".swf") else "Not published from SDK automatically; runtime use requires explicit supported consumer and resource mapping.","provenance":"local SDK source; retained without execution","coverage":"source bytes/hash and candidate runtime association only"})

    manifest = PACKS/"items/manifest.json"
    manifest_data = json.loads(manifest.read_text(encoding="utf-8-sig"))
    write(OUT/"item-integration-registry.json", {"schemaVersion":1,"catalogVersion":manifest_data["catalogVersion"],"sourceManifestSha256":sha(manifest),"method":"Offline source/data inspection; runtime audit is authoritative after editor saves. Generated statuses use metadata dependency traversal and current rule projection, not execution of C#.","sourceCoverage":sources,"duplicateTypeIds":sorted(i for i,n in collections.Counter(all_ids).items() if n>1),"counts":{"items":len(items),"byClass":dict(collections.Counter(i["class"] for i in items)),"byStatus":dict(collections.Counter(i["status"] for i in items)),"appearanceGroups":dict(collections.Counter(i["customizationGroup"] for i in items if i["customizationGroup"]))},"items":sorted(items,key=lambda i:i["typeId"])})
    write(OUT/"resource-registry.json", {"schemaVersion":1,"counts":{"packFiles":sum(p.is_file() for p in PACKS.rglob("*")),"sdkResources":sdk_count,"inventoriedResources":len(resources),"byKind":dict(collections.Counter(r["kind"] for r in resources)),"metadataErrors":len(metadata_errors),"pathCaseMismatches":sum(dep.get("pathCaseMatches") is False for ds in dependencies.values() for dep in ds),"unassociated":sum(not r["consumers"] for r in resources)},"scope":"Every recognized resource file in bin/packs and SDK authoring/resources. Source PYSON archives are covered separately by migration audit. Unassociated assets are retained, not presumed unused.","sourceDuplicateGroups":[{"sha256":digest,"paths":sorted(set(group))} for digest,group in sorted(source_duplicates.items()) if len(set(group))>1],"resources":resources})
    write(OUT/"resource-actor-associations.json", {"schemaVersion":1,"source":rel(npc_source),"sourceSha256":sha(npc_source),"npcCount":len(actors),"actors":actors,"npcPresets":npc_presets,"modelMappings":actor_resources,"unresolvedKinds":actor_blockers})
    print(json.dumps({"items":len(items),"resources":len(resources),"actors":len(actors),"statuses":dict(collections.Counter(i["status"] for i in items)),"metadataErrors":len(metadata_errors)},sort_keys=True))

if __name__ == "__main__": main()
