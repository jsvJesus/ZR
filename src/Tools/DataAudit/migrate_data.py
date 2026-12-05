"""Offline literal-only PYSON reconciliation and subsystem export (Python 3.11+).

This program reads data; it never imports, evaluates or executes SDK scripts.
Run: python src/Tools/DataAudit/migrate_data.py <project-root>
Existing differing project JSON is retained and reported as a conflict.
"""
from __future__ import annotations

import hashlib
import base64
import json
import math
import re
import subprocess
import sys
from pathlib import Path

NUMBER = re.compile(r"[+-]?(?:0[xX][0-9a-fA-F]+[lL]?|0[bB][01]+[lL]?|0[oO][0-7]+[lL]?|(?:[0-9]+\.[0-9]*|\.[0-9]+)(?:[eE][+-]?[0-9]+)?|[0-9]+[eE][+-]?[0-9]+|[0-9]+[lL]?)")
STRING_PREFIX = re.compile(r"(?i)(?:ur|ru|br|rb|u|r|b)?(?=['\"])")
RESOURCE_PATH = re.compile(r"(?i)(['\"])(soGUI[\\/][^'\"\r\n]*?\.dds)\1")
CAMERA = "sdk/scripts/common/data/items_pyson/tracker_global.pyson"
ITEMS = {"AMMO", "ARTIFACT", "BUFF", "CLOTH", "EXPLOSION", "GADGET", "LOOT", "PART", "WEAPON"}


def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def json_bytes(value) -> bytes:
    return (json.dumps(value, ensure_ascii=False, indent=2, allow_nan=False) + "\n").encode("utf-8")


def decode(data: bytes) -> tuple[str, str]:
    for bom, codec, name in [(b"\xff\xfe\x00\x00", "utf-32-le", "utf-32le"), (b"\x00\x00\xfe\xff", "utf-32-be", "utf-32be"), (b"\xef\xbb\xbf", "utf-8", "utf-8-bom"), (b"\xff\xfe", "utf-16-le", "utf-16le"), (b"\xfe\xff", "utf-16-be", "utf-16be")]:
        if data.startswith(bom):
            return data[len(bom):].decode(codec), name
    try:
        return data.decode("utf-8"), "utf-8"
    except UnicodeDecodeError:
        # Preserve every valid UTF-8 sequence; only invalid individual bytes use
        # the confirmed legacy CP1251 fallback, matching PysonMigration.Decode.
        return "".join(bytes([ord(c) - 0xDC00]).decode("cp1251") if 0xDC80 <= ord(c) <= 0xDCFF else c for c in data.decode("utf-8", "surrogateescape")), "utf-8+windows-1251"


class LiteralReader:
    def __init__(self, text: str, path: str):
        self.text, self.path, self.p, self.count = text, path, 0, 0

    def error(self, message):
        line = self.text.count("\n", 0, self.p) + 1
        column = self.p - self.text.rfind("\n", 0, self.p)
        raise ValueError(f"{self.path}:{line}:{column}: {message}")

    def space(self):
        while self.p < len(self.text):
            if self.text[self.p].isspace() or self.text[self.p] == "\ufeff":
                self.p += 1
            elif self.text[self.p] == "#":
                while self.p < len(self.text) and self.text[self.p] not in "\r\n":
                    self.p += 1
            else:
                return

    def take(self, char):
        self.space()
        if self.p < len(self.text) and self.text[self.p] == char:
            self.p += 1
            return True
        return False

    def read(self):
        result = self.value(0)
        self.space()
        if self.p != len(self.text):
            self.error("trailing content after literal")
        return result

    def value(self, depth):
        self.count += 1
        if depth > 64 or self.count > 2_000_000:
            self.error("literal complexity limit exceeded")
        self.space()
        start = self.p
        if start == len(self.text):
            self.error("unexpected end of literal")
        char = self.text[self.p]
        if char in "{[(":
            self.p += 1
            close = {"{": "}", "[": "]", "(": ")"}[char]
            children = []
            while not self.take(close):
                child = self.value(depth + 1)
                if char == "{":
                    if not self.take(":"):
                        self.error("expected dictionary colon")
                    child = {"key": child, "value": self.value(depth + 1)}
                children.append(child)
                before = self.p
                self.space()
                if self.p == len(self.text):
                    self.error("unterminated structure")
                if self.text[self.p] == close:
                    continue
                if self.take(","):
                    continue
                if char == "{" and before != self.p:
                    continue  # SO permits a newline instead of a dictionary comma.
                self.error("expected element separator")
            return {"kind": {"{": "dictionary", "[": "list", "(": "tuple"}[char], "entries" if char == "{" else "items": children}
        match = STRING_PREFIX.match(self.text, self.p)
        if match:
            prefix = match[0].lower()
            self.p += len(prefix)
            quote = self.text[self.p]
            triple = self.text.startswith(quote * 3, self.p)
            resource = RESOURCE_PATH.match(self.text, self.p) if not triple and "r" not in prefix else None
            if resource:
                self.p += len(resource[0])
                return {"kind": "string", "literal": self.text[start:self.p], "text": resource[2].replace("\\\\", "\\")}
            self.p += 3 if triple else 1
            result = []
            while self.p < len(self.text):
                if self.text.startswith(quote * (3 if triple else 1), self.p):
                    self.p += 3 if triple else 1
                    literal = self.text[start:self.p]
                    text = "".join(result)
                    # Legacy unescaped soGUI paths must retain \b, \f etc.
                    if not triple and "r" not in prefix:
                        resource = re.fullmatch(r"(?i)(?:u|b)?(['\"])(soGUI[\\/][^'\"\r\n]*?\.dds)\1", literal)
                        if resource:
                            text = resource[2].replace("\\\\", "\\")
                    return {"kind": "string", "literal": literal, "text": text}
                c = self.text[self.p]
                self.p += 1
                # Retain malformed-but-unambiguous multiline SO export strings
                # in the archived removed catalog. No SDK script is executed.
                if c != "\\":
                    result.append(c)
                    continue
                if self.p == len(self.text):
                    self.error("unterminated string escape")
                c = self.text[self.p]
                self.p += 1
                if "r" in prefix:
                    result.append("\\" + c)
                elif c in "\\\"'nrtabfv":
                    result.append({"\\": "\\", '"': '"', "'": "'", "n": "\n", "r": "\r", "t": "\t", "a": "\a", "b": "\b", "f": "\f", "v": "\v"}[c])
                elif c in "xuU":
                    digits = {"x": 2, "u": 4, "U": 8}[c]
                    result.append(chr(int(self.text[self.p:self.p + digits], 16)))
                    self.p += digits
                elif c in "01234567":
                    octal = c
                    while len(octal) < 3 and self.p < len(self.text) and self.text[self.p] in "01234567":
                        octal += self.text[self.p]
                        self.p += 1
                    result.append(chr(int(octal, 8)))
                elif c in "\r\n":
                    if c == "\r" and self.p < len(self.text) and self.text[self.p] == "\n":
                        self.p += 1
                else:
                    result.append("\\" + c)
            self.error("unterminated string")
        match = NUMBER.match(self.text, self.p)
        if match:
            token = match[0]
            self.p = match.end()
            if self.p < len(self.text) and (self.text[self.p].isalnum() or self.text[self.p] in "_."):
                self.error("invalid number continuation")
            based = token.lstrip("+-").lower().startswith(("0x", "0b", "0o"))
            return {"kind": "float" if not based and any(c in token.lower() for c in ".e") else "integer", "literal": token}
        for token, kind in [("True", "boolean"), ("False", "boolean"), ("None", "null")]:
            if self.text.startswith(token, self.p):
                self.p += len(token)
                return {"kind": kind, "literal": token}
        self.error("unsupported expression (SDK code is never executed)")


def integer(token):
    token = token.rstrip("lL")
    return int(token, 0) if token.lstrip("+-").lower().startswith(("0x", "0b", "0o")) else int(token, 10)


def typed(node):
    kind = node["kind"]
    if kind == "dictionary":
        result = {}
        for entry in node["entries"]:
            key = entry["key"]
            value = typed(key)
            if key["kind"] == "string":
                name = "$s:" + value if value.startswith("$") else value
            elif key["kind"] == "integer":
                name = "$i:" + str(value)
            elif key["kind"] == "float":
                name = "$f:" + ("0" if value == 0 else format(value, ".17g"))
            elif key["kind"] == "boolean":
                name = "$b:" + str(value).lower()
            elif key["kind"] == "tuple":
                name = "$t:" + base64.b64encode(json.dumps(value["$tuple"], ensure_ascii=False, separators=(",", ":")).encode("utf-8")).decode("ascii")
            else:
                raise ValueError("unsupported dictionary key: " + key["kind"])
            if name in result:
                raise ValueError("duplicate dictionary key: " + name)
            result[name] = typed(entry["value"])
        return result
    if kind in ("list", "tuple"):
        values = [typed(item) for item in node["items"]]
        return values if kind == "list" else {"$tuple": values}
    if kind == "string":
        return node["text"]
    if kind == "integer":
        return integer(node["literal"])
    if kind == "float":
        value = float(node["literal"])
        if not math.isfinite(value):
            raise ValueError("non-finite number")
        return value
    if kind == "boolean":
        return node["literal"] == "True"
    if kind == "null":
        return None
    raise ValueError("unsupported node: " + kind)


def subsystem(path):
    p = path.lower()
    if "creatures/" in p or "/vermin/" in p or "cdevil_utils" in p or "devil_hb_disp" in p:
        return "creatures"
    if "tracker_global" in p:
        return "cameras"
    if any(x in p for x in ("clan", "perks", "knowledges", "achivments")):
        return "progression"
    if "rep_groups" in p:
        return "reputation"
    if any(x in p for x in ("quest", "speech", "stories")):
        return "quests"
    if any(x in p for x in ("worldmaps", "mapdata", "base_spawners", "mobtrap", "box_models")):
        return "world"
    if any(x in p for x in ("sounds", "subtitles", "cutscenes")):
        return "presentation"
    if any(x in p for x in ("parts_params", "grades_param", "set_abil", "effects")):
        return "rules"
    if "items_pyson" in p or "packs/items/" in p:
        return "items-archive"
    return "unclassified"


def semantic_node(node):
    kind = node["kind"]
    if kind == "dictionary":
        return (kind, [(semantic_node(e["key"]), semantic_node(e["value"])) for e in node["entries"]])
    if kind in ("list", "tuple"):
        return (kind, [semantic_node(item) for item in node["items"]])
    return (kind, typed(node))


def semantic_json(value):
    if isinstance(value, dict):
        if set(value) == {"$tuple"}:
            return ("tuple", [semantic_json(item) for item in value["$tuple"]])
        entries = []
        for name, item in value.items():
            if name.startswith("$i:"):
                key = ("integer", int(name[3:]))
            elif name.startswith("$f:"):
                key = ("float", float(name[3:]))
            elif name.startswith("$b:"):
                key = ("boolean", name[3:] == "true")
            elif name.startswith("$t:"):
                key = ("tuple", [semantic_json(part) for part in json.loads(base64.b64decode(name[3:]))])
            else:
                key = ("string", name[3:] if name.startswith("$s:") else name)
            entries.append((key, semantic_json(item)))
        return ("dictionary", entries)
    if isinstance(value, list):
        return ("list", [semantic_json(item) for item in value])
    return ("null" if value is None else "boolean" if isinstance(value, bool) else "integer" if isinstance(value, int) else "float" if isinstance(value, float) else "string", value)


def write_preserved(path, data):
    if path.exists():
        if path.read_bytes() != data:
            raise ValueError(f"existing project data differs, retained: {path}")
        return
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + ".migration.tmp")
    with temporary.open("xb") as stream:
        stream.write(data)
    try:
        temporary.rename(path)
    finally:
        temporary.unlink(missing_ok=True)


def write_manifest(path, manifest):
    if path.exists():
        existing = json.loads(path.read_text("utf-8"))
        incoming = {row["path"]: row for row in manifest["files"]}
        for row in existing["files"]:
            # Retry may append newly recovered source files, but must not lose
            # any prior row or changes made to its provenance.
            known = dict(row)
            known.pop("schemaSha256", None)
            candidate = dict(incoming.get(row["path"], {}))
            candidate.pop("schemaSha256", None)
            if known != candidate:
                raise ValueError(f"existing import manifest has changed: {path}: {row['path']}")
        existing.update(manifest)
        manifest = existing
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + ".migration.tmp")
    with temporary.open("xb") as stream:
        stream.write(json_bytes(manifest))
    temporary.replace(path)


def write_schema(path, schema):
    if path.exists():
        existing = json.loads(path.read_text("utf-8"))
        if existing.get("$id") != schema["$id"] or existing.get("x-preserveUnknownFields") is not True:
            raise ValueError(f"existing schema has a different identity, retained: {path}")
        # A resumed import can discover another root shape. Widen only the
        # generated shape metadata and retain every other existing constraint.
        existing["type"] = sorted(set(existing["type"]) | set(schema["type"]))
        existing["x-sourceRootKinds"] = sorted(set(existing["x-sourceRootKinds"]) | set(schema["x-sourceRootKinds"]))
        schema = existing
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + ".migration.tmp")
    with temporary.open("xb") as stream:
        stream.write(json_bytes(schema))
    temporary.replace(path)


def main(root):
    root = root.resolve()
    archive_root = root / "artifacts/audit/pyson-json-v2"
    legacy = json.loads((archive_root / "migration-report.json").read_text("utf-8-sig"))
    prior = {entry["sourcePath"].replace("\\", "/").lower(): entry for entry in legacy["files"]}
    records, public, private, errors = [], [], [], []
    hashes = {}
    scan = subprocess.run(["rg", "--files", "--hidden", "--no-ignore", "-g", "*.pyson", "-g", "!.git/**", "-g", "!**/obj/**"], cwd=root, capture_output=True, text=True, check=True)
    for path in sorted(root / name for name in scan.stdout.splitlines()):
        if any(part in {".git", "obj"} for part in path.parts):
            continue
        relative = path.relative_to(root).as_posix()
        data = path.read_bytes()
        source_hash = sha(data)
        entry = {"sourcePath": relative, "sourceSha256": source_hash, "subsystem": subsystem(relative)}
        try:
            if len(data) > 32 * 1024 * 1024:
                raise ValueError("maximum source size exceeded")
            text, encoding = decode(data)
            node = LiteralReader(text, relative).read()
            existing = prior.get(relative.lower())
            archive_path = archive_root / "objects" / (source_hash + ".json")
            archive = {"schemaVersion": 1, "sourceSha256": source_hash, "sourceEncoding": encoding, "data": node}
            if existing and existing["sha256"] != source_hash:
                raise ValueError("source hash differs from prior inventory")
            if archive_path.exists():
                if json.loads(archive_path.read_text("utf-8-sig")) != archive:
                    raise ValueError("archive source, encoding, structure, literal or decoded value mismatch")
                archive_status = "verified-existing"
            else:
                write_preserved(archive_path, json_bytes(archive))
                archive_status = "archived-previously-excluded" if existing else "archived-new"
            payload = typed(node)
            payload_bytes = json_bytes(payload)
            if semantic_node(node) != semantic_json(json.loads(payload_bytes)):
                raise ValueError("typed JSON semantic round-trip mismatch")
            audience = "public" if relative == CAMERA else "server-private"
            target_root = root / ("bin/packs/data" if audience == "public" else "server/Data")
            target = "cameras/tracker_global.json" if audience == "public" else "imported/" + entry["subsystem"] + "/" + relative.removesuffix(".pyson") + ".json"
            # Runtime item classes already have editable project JSON. Keep their
            # import snapshot private; never reimport over the project catalog.
            write_preserved(target_root / target, payload_bytes)
            row = {"path": target, "subsystem": entry["subsystem"], "schema": "schemas/" + entry["subsystem"] + ".schema.json", "sourcePath": relative, "sourceSha256": source_hash, "sourceEncoding": encoding, "sha256": sha(payload_bytes), "rootKind": node["kind"], "count": len(node.get("entries", node.get("items", []))), "activation": "runtime-camera" if audience == "public" else "import-only-unreviewed"}
            (public if audience == "public" else private).append(row)
            entry.update({"status": "converted", "archiveStatus": archive_status, "archivePath": archive_path.relative_to(root).as_posix(), "archiveSha256": sha(archive_path.read_bytes()), "encoding": encoding, "literalAndSemanticEquivalent": True, "typedJsonEquivalent": True, "audience": audience, "targetPath": (target_root / target).relative_to(root).as_posix(), "duplicateOf": hashes.get(source_hash), "rootKind": node["kind"], "count": row["count"]})
            hashes.setdefault(source_hash, relative)
        except (ValueError, UnicodeError, OSError, KeyError) as error:
            entry.update({"status": "blocked", "error": str(error)})
            errors.append(str(error))
        records.append(entry)
    missing = sorted(set(prior) - {r["sourcePath"].lower() for r in records})
    errors.extend("prior source unavailable: " + p for p in missing)
    version = sha(json_bytes([{k: e[k] for k in ("sourcePath", "sourceSha256")} for e in records]))
    for audience, target_root, rows in [("public", root / "bin/packs/data", public), ("server-private", root / "server/Data", private)]:
        for group in sorted({r["subsystem"] for r in rows}):
            shapes = sorted({r["rootKind"] for r in rows if r["subsystem"] == group})
            schema = {"$schema": "https://json-schema.org/draft/2020-12/schema", "$id": "urn:zonereborn:data:" + group + ":1", "title": "ZoneReborn " + group + " typed-json-v1 import", "description": "Lossless source-specific payload. Unknown fields are retained. Numeric keys use $i:/$f:/$b:, escaped strings use $s:, tuples use {$tuple:[...]}. Import-only data requires subsystem validation before activation.", "type": sorted({{"dictionary": "object", "list": "array", "tuple": "object", "string": "string", "integer": "integer", "float": "number", "boolean": "boolean", "null": "null"}[kind] for kind in shapes}), "x-sourceRootKinds": shapes, "x-preserveUnknownFields": True}
            if "object" in schema["type"]:
                schema["additionalProperties"] = True
            write_schema(target_root / "schemas" / (group + ".schema.json"), schema)
        for row in rows:
            row["schemaSha256"] = sha((target_root / row["schema"]).read_bytes())
        manifest = {"schemaVersion": 1, "format": "typed-json-v1", "dataVersion": version, "audience": audience, "policy": "explicit-public-allowlist-v1", "publicSources": [CAMERA], "files": rows}
        write_manifest(target_root / "manifest.json", manifest)
    result = {"schemaVersion": 1, "verification": "static literal parsing and data/hash comparison; no builds, tests, SDK script execution or .NET applications", "dataVersion": version, "totalFiles": len(records), "convertedFiles": sum(r["status"] == "converted" for r in records), "blockedFiles": len(errors), "uniqueSources": len(hashes), "duplicateCopies": sum(bool(r.get("duplicateOf")) for r in records), "priorUnavailable": missing, "publicFiles": len(public), "privateImportFiles": len(private), "isComplete": not errors, "files": records, "errors": errors}
    report_path = root / "docs/audit/migration-reconciliation.json"
    # This derived report may be refreshed; editable payloads are never replaced.
    report_path.parent.mkdir(parents=True, exist_ok=True)
    report_path.write_bytes(json_bytes(result))
    print(json.dumps({k: v for k, v in result.items() if k not in ("files", "errors")}, indent=2))
    for error in errors:
        print(error, file=sys.stderr)
    return 0 if not errors else 2


if __name__ == "__main__":
    raise SystemExit(main(Path(sys.argv[1] if len(sys.argv) > 1 else ".")))
