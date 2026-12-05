# Offline migration and publication evidence

Verification scope: source reading and literal/data/hash analysis only. No builds, tests, test applications, original SDK code or .NET applications were executed. C# loading, rendering and networking remain unverified at runtime.

## Reproducible commands

From the project root, using Python 3.12+ and ripgrep:

```powershell
python src/Tools/DataAudit/migrate_data.py .
python src/Tools/DataAudit/publish_data.py .
```

The first command recursively inventories local PYSON with `rg --hidden --no-ignore` (excluding `.git` and `obj`), parses literals without evaluating expressions, compares source SHA-256/encoding/full literal trees and decoded strings with the existing archive, checks typed JSON semantic round trips, and exports subsystem payloads. Differing existing project payloads cause an explicit conflict and are retained. Resumed imports may append recovered manifest entries and widen generated schema root shapes without losing existing entries/constraints. The generated reconciliation report is refreshed. The original SDK remains intact.

The second command requires the item manifest, six item schemas and the current `docs/audit/item-integration-registry.json` bound to the exact manifest SHA-256, catalog version and all nine definition hashes. It writes a local, versioned public/server pair under `artifacts/data-publication/`; complete pairs become visible by renaming a staging directory. Existing different or extra files cause refusal. It neither builds nor deploys. `CatalogPublication.Publish(AssetPaths, string)` is the editor counterpart and takes a fresh C# catalog snapshot when explicitly invoked by the editor; that API was inspected, not run here.

## Reconciliation

`migration-reconciliation.json` records all **308** local source files, **304** unique contents and **4** duplicate copies. All 308 source paths match the previous archive inventory; none is missing or blocked. All source literal trees, decoded strings and typed JSON semantic round trips were checked. There is one approved public camera payload and 307 private import-only snapshots. Every record includes source and archive hashes, encoding, destination, subsystem, root kind, count and duplicate provenance.

The prior report's 307 converted/one excluded result omitted `removed.pyson`. It is now archived and privately imported. Physical newlines in quoted strings occur in that source: the offline reader retains them. No removed record is added to the runtime item catalog. `perks.pyson` contains tuple dictionary keys; typed JSON now preserves them using `$t:` followed by base64-encoded UTF-8 typed JSON arrays. Existing `$i:`, `$f:`, `$b:`, `$s:` and `$tuple` representations remain reversible. Arbitrary-size integer values and based integer literals are preserved. Confirmed mixed UTF-8/CP1251 bytes retain the same decoding as the original archive.

The content-addressed archive remains in `artifacts/audit/pyson-json-v2/objects/`, including the newly recovered removed-catalog object. `PysonMigration` now converts archived data instead of excluding it and accepts semantically identical existing archives regardless of JSON indentation. Item import refuses to overwrite differing edited definitions; it preserves unknown manifest fields and requires the existing project categories, attachment profiles and six schemas.

## Data and schemas

`bin/packs/data/manifest.json` and `server/Data/manifest.json` share source version `fd13f9c43d07d6be3cf0bccb905e32cdc58a32fe2c39a59dc002a45732339be6`. Their rows contain payload and schema checksums, original path/hash/encoding, subsystem/root/count and activation policy. Payloads retain unknown properties, lists, dictionary key types, tuples, identifiers and original formula/unit strings. Original lexical numeric spelling remains in the archive; project JSON numbers preserve semantic values.

Public data is explicitly limited to `cameras/tracker_global.json` and `schemas/cameras.schema.json`. Private imports have separate schemas for `creatures`, `items-archive`, `presentation`, `progression`, `quests`, `reputation`, `rules` and `world`. These are preservation schemas for observed root shapes with unknown fields allowed. They do not claim that every original gameplay mechanic, cross-catalog reference, formula or unit has been interpreted. All private rows are `import-only-unreviewed` and have no automatic spawn/grant activation. Their semantic adaptation continues in the subsystem's roadmap stage.

`CharacterCameraProfiles` now reads checksum-validated public typed JSON and validates camera vectors/distances. No PYSON fallback remains. `World.csproj` no longer copies source PYSON and excludes the literal parser from runtime compilation. It copies only explicit development JSON catalogs/configuration and does not automatically publish those full authoritative files.

## Publication boundary

`migration-publication.json` names the materialized package version, directories, file counts and exact static readiness registry hash. Both package manifests carry the same `dataVersion` and `catalogVersion`; each lists file SHA-256 values. The server item manifest has `packageKind=server` and a hashed, complete `integration.json`, tied to the catalog version. This lets a dedicated server use an approved readiness snapshot without client model/texture files. The offline snapshot reports its static method explicitly; it does not claim execution of `ItemIntegrationAudit`.

The public package has only item display DTOs (IDs/classes/categories, names/descriptions/icons/model paths), category display DTOs, approved camera JSON/schema, known item-name/description localization assets, and an NPC appearance projection. It excludes authoritative definitions/effects, unknown item fields, shop group probabilities, private import snapshots, quest sources/questers/barter lists and source locations. NPC private source fields stay in the server snapshot. The Python materializer uses source-label fallbacks and supplies packed localization assets; it does not claim to have run the C# packed-localization reader.

The public `display-json-v1` package is a network-facing display projection. The present Local Play client still consumes the full development catalog; loading the reduced public package into that legacy client requires the later networking/display consumer work. No claim of an end-to-end multiplayer or rendered client verification is made.

## Confirmed shop attachment purpose

`migration-shop-attaches.json` records 60 uniquely named shop profiles, 61 item `AttachShopBB` references covering 56 profiles, and 91 component references to 57 unique existing item IDs. No profile or component reference is missing. SDK and working files are semantically equal despite different byte formatting.

The confirmed consumer is `WeaponDefaultComponents.Initialize`: a weapon's `AttachShopBB` selects a profile; only deterministic groups/items with 100% chance and quantity exactly one are eligible, and actual `WeaponModuleRules.CanFit` still validates each component. These are default weapon-component profiles. Their probability/group structure is not a general authorization to publish loot/economy tables or to activate arbitrary source spawns.

## Remaining verification limits

Build/run, graphical camera behavior, C# serialization/loading, gameplay grants and headless server behavior are deliberately unexecuted under the project restriction. Unreviewed subsystem data is preserved and private, not represented as completed mechanics. Public display package consumption, network version handshake and automatic deployment belong to later stages. Original PYSON remains available only as import/audit source; runtime compiled source has no literal parser or PYSON load calls.
