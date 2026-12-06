"""Materialize a local public/server pair from verified data and static audit evidence.

Does not build or launch .NET. Does not deploy. Readiness comes verbatim from the
bound offline registry, not from an asserted execution of the C# runtime audit.
"""
from __future__ import annotations

import json
import sys
import uuid
from pathlib import Path
from migrate_data import json_bytes, sha, write_preserved

CLASSES = {"ammo", "artifacts", "consumables", "clothing", "explosives", "gadgets", "loot", "parts", "weapons"}
ITEM_FILES = {"definitions/" + name + ".json" for name in CLASSES} | {"effects.json"}
SCHEMAS = {"schemas/" + name + ".schema.json" for name in ("typed-json", "item", "manifest", "categories", "effects", "integration")}


def child(root, relative):
    candidate = (root / relative).resolve()
    if not candidate.is_relative_to(root.resolve()) or ":" in relative or Path(relative).is_absolute():
        raise ValueError("unsafe publication path: " + relative)
    current = root / relative
    while current != root:
        if current.is_symlink() or current.is_junction():
            raise ValueError("publication path traverses a symbolic link/junction: " + str(current))
        current = current.parent
    return candidate


def verified(root, relative, expected):
    data = child(root, relative).read_bytes()
    if sha(data) != expected:
        raise ValueError("checksum mismatch: " + str(root / relative))
    return data


def subsystems(root, prefix, audience, target):
    data = (root / "manifest.json").read_bytes()
    manifest = json.loads(data)
    if manifest["schemaVersion"] != 1 or manifest["audience"] != audience or manifest["policy"] != "explicit-public-allowlist-v1":
        raise ValueError("invalid subsystem manifest: " + str(root))
    for row in manifest["files"]:
        if audience == "public" and (row["path"] != "cameras/tracker_global.json" or row["sourcePath"] != "sdk/scripts/common/data/items_pyson/tracker_global.pyson" or row["schema"] != "schemas/cameras.schema.json"):
            raise ValueError("unapproved public subsystem: " + row["path"])
        if audience == "server-private" and not row["path"].startswith("imported/"):
            raise ValueError("private package only accepts imported snapshots")
        target[prefix + "/" + row["path"]] = verified(root, row["path"], row["sha256"])
        schema = row["schema"]
        if not schema.startswith("schemas/") or not schema.endswith(".schema.json"):
            raise ValueError("invalid schema path")
        target[prefix + "/" + schema] = verified(root, schema, row["schemaSha256"])
    target[prefix + "/manifest.json"] = data


def main(root, output):
    root, output = root.resolve(), output.resolve()
    if output.is_relative_to((root / "bin/packs").resolve()):
        raise ValueError("publication output must be outside working packs")
    item_root = root / "bin/packs/items"
    manifest_data = (item_root / "manifest.json").read_bytes()
    manifest = json.loads(manifest_data)
    registry_data = (root / "docs/audit/item-integration-registry.json").read_bytes()
    registry = json.loads(registry_data)
    if registry["catalogVersion"] != manifest["catalogVersion"] or registry["sourceManifestSha256"] != sha(manifest_data):
        raise ValueError("static readiness registry is stale; refresh it before publication")
    for source in registry["sourceCoverage"]:
        verified(root, source["json"], source["jsonSha256"])
    public, server, records = {}, {}, []
    if {row["path"] for row in manifest["files"]} != ITEM_FILES or len(manifest["files"]) != len(ITEM_FILES):
        raise ValueError("item file allowlist mismatch")
    for row in manifest["files"]:
        data = verified(item_root, row["path"], row["sha256"])
        server["packs/items/" + row["path"]] = data
        if row["class"] != "EFFECTS":
            records.extend((row["class"], record) for record in json.loads(data))
    for field, hash_field, expected in [("categoriesPath", "categoriesSha256", "categories.json"), ("attachmentsPath", "attachmentsSha256", "shopAttaches.json")]:
        if manifest[field] != expected:
            raise ValueError("unexpected item dependency path")
        server["packs/items/" + expected] = verified(item_root, expected, manifest[hash_field])
    if {row["path"] for row in manifest["schemaFiles"]} != SCHEMAS or len(manifest["schemaFiles"]) != len(SCHEMAS):
        raise ValueError("item schema allowlist mismatch")
    for row in manifest["schemaFiles"]:
        server["packs/items/" + row["path"]] = verified(item_root, row["path"], row["sha256"])
    ids = {record["TypeID"] for _, record in records}
    if len(ids) != len(records) or ids != {item["typeId"] for item in registry["items"]}:
        raise ValueError("readiness snapshot must cover every unique item ID")
    integration = {"schemaVersion": 1, "catalogVersion": manifest["catalogVersion"], "verification": registry["method"], "sourceRegistrySha256": sha(registry_data), "items": [{"typeId": item["typeId"], "isReady": item["isReady"], "status": item["status"], "issues": item["issues"], "slots": item["allowedSlots"], "customizationGroup": item["customizationGroup"]} for item in sorted(registry["items"], key=lambda item: item["typeId"])]}
    integration_data = json_bytes(integration)
    server["packs/items/integration.json"] = integration_data
    manifest.update(packageKind="server", integrationPath="integration.json", integrationSha256=sha(integration_data))
    server["packs/items/manifest.json"] = json_bytes(manifest)
    display_items = []
    normalize = lambda value: value.replace("\\", "/").lstrip("/") if isinstance(value, str) else ""
    for item_class, record in sorted(records, key=lambda pair: pair[1]["TypeID"]):
        metadata = record.get("_editor", {})
        label = metadata.get("name") or record.get("nameRU") or record.get("nameEN") or record.get("_script_name_", "").replace("_", " ") or "Item " + str(record["TypeID"])
        names = [name.strip() for name in label.split("|") if name.strip()]
        display_items.append({"typeId": record["TypeID"], "itemClass": item_class, "categoryId": record["Category"], "name": names[1] if len(names) > 1 else label, "shortName": names[0] if names else label, "description": metadata.get("description") or record.get("descriptionRU") or record.get("descriptionEN") or "", "iconPath": normalize(record.get("IconName")), "shopIconPath": normalize(record.get("IconShopItem")), "modelPath": normalize(record.get("ModelPath")), "floorModelPath": normalize(record.get("OnFlorModel")), "modelNames": list(dict.fromkeys(normalize(value) for value in record.get("ModelNames", {}).values() if isinstance(value, str)))})
    public["packs/display/items.json"] = json_bytes(display_items)
    categories = json.loads(server["packs/items/categories.json"])["categories"]
    public["packs/display/categories.json"] = json_bytes([{key: category.get(key) for key in ("id", "parentId", "name", "localizationKey", "classes")} for category in categories])
    # Packed localization is a display asset. Source-label fallback above is
    # explicit; this utility does not pretend to run BigWorldSection.Read.
    for language in ("English", "Russian"):
        for filename in ("ItemsNames.xml", "ItemsDescription.xml"):
            path = root / "bin/packs/local" / language / filename
            if path.exists():
                public[f"packs/local/{language}/{filename}"] = path.read_bytes()
    npc_path = root / "bin/packs/config/npc-catalog.json"
    if npc_path.exists():
        data = npc_path.read_bytes()
        npcs = json.loads(data)["records"]
        server["packs/config/npc-catalog.json"] = data
        public["packs/display/npcs.json"] = json_bytes([{"templateId": key, "npcId": record["npcID"], "englishName": record.get("en_name", ""), "russianName": record.get("ru_name", ""), "headPreset": record.get("head_preset_name", "")} for key, record in npcs.items() if key != "!!default"])
    subsystems(root / "bin/packs/data", "packs/data", "public", public)
    subsystems(root / "server/Data", "Data", "server-private", server)
    if (item_root / "manifest.json").read_bytes() != manifest_data or (root / "docs/audit/item-integration-registry.json").read_bytes() != registry_data:
        raise ValueError("catalog or readiness evidence changed during publication")
    combined = "\n".join(audience + "/" + key + ":" + sha(value) for audience, package in [("public", public), ("server", server)] for key, value in sorted(package.items()))

    version = sha(("publication-v2\n" + combined).encode("utf-8"))

        for audience, package in [("public", public), ("server", server)]:
            package_manifest = {
                "schemaVersion": 1,
                "dataVersion": version,
                "catalogVersion": manifest["catalogVersion"],
                "audience": "public-display" if audience == "public" else "server",
                "format": "display-json-v1" if audience == "public" else "typed-json-v1",
                "verification": "offline static registry and data hashes; C# runtime audit not executed",
                "presentation": (
                    "source-label fallback; packed display localization supplied"
                    if audience == "public"
                    else "authoritative definitions with static readiness snapshot"
                ),
                "files": [
                    {
                        "path": key,
                        "sha256": sha(value)
                    }
                    for key, value in sorted(package.items())
                ]
            }

            if audience == "server":
                package_manifest["publicManifestSha256"] = sha(
                    public["manifest.json"]
                )

            package["manifest.json"] = json_bytes(package_manifest)

        destination = output / version

    if destination.exists():
        for audience, package in [("public", public), ("server", server)]:
            directory = destination / audience
            actual = {path.relative_to(directory).as_posix() for path in directory.rglob("*") if path.is_file()}
            if actual != set(package):
                raise ValueError("existing publication has missing/extra files; left unchanged")
            for relative, data in sorted(package.items()):
                verified(directory, relative, sha(data))
    else:
        staging = output / (".publication-" + uuid.uuid4().hex)
        for audience, package in [("public", public), ("server", server)]:
            for relative, data in sorted(package.items()):
                write_preserved(child(staging / audience, relative), data)
        # A complete pair becomes visible under its version in one rename.
        # Failed staging directories are retained for diagnosis.
        staging.rename(destination)
    report = {"schemaVersion": 1, "dataVersion": version, "catalogVersion": manifest["catalogVersion"], "directory": destination.relative_to(root).as_posix() if destination.is_relative_to(root) else str(destination), "publicFiles": len(public), "serverFiles": len(server), "sourceRegistrySha256": sha(registry_data), "publicItemFields": list(display_items[0]), "excludedPublicContent": ["authoritative item definitions", "effects", "shop attachment probabilities", "loot/reward/economy configurations", "private import snapshots", "questers and barter lists", "unknown source properties"], "verification": "static data/hash analysis; no builds, tests, SDK code execution or .NET applications"}
    (root / "docs/audit/migration-publication.json").write_bytes(json_bytes(report))
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    project = Path(sys.argv[1] if len(sys.argv) > 1 else ".")
    main(project, Path(sys.argv[2]) if len(sys.argv) > 2 else project / "artifacts/data-publication")
