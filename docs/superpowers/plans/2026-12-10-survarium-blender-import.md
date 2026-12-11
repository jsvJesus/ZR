# Survarium Blender Import Implementation Plan

> **For agentic workers:** use superpowers:executing-plans to implement this plan task-by-task. User authorized full implementation in this session.

**Goal:** Import unpacked Survarium models as static textured meshes in Blender 3.6.

**Architecture:** Dependency-free binary readers separate from Blender integration. Read model settings for LOD/material bindings, create ordinary meshes, and report individual failures during batch import.

**Tech Stack:** Python 3.10, Blender 3.6 Python API, standard library.

**Spec:** `docs/superpowers/specs/2026-12-10-survarium-blender-import-design.md`

## Global Constraints

- No tests, test applications, project builds, or Blender execution. User AGENTS.md overrides skill test workflows.
- Source resources are read-only; no skeletons, weights, or Armature modifiers.
- Highest available LOD default; other LODs optional.
- Work in a new self-contained tool directory in the current checkout; preserve unrelated files.
- User's «да делай всё» authorizes proceeding without additional plan approvals.

## Review Focus

- Vertex-color static models also have stride 32: identify layouts from export type, not stride alone.
- Skinned layouts 44–47 contain 1–4 bone influences, which shift UV offsets.
- LOD tables may be empty/incomplete; retain unassigned surfaces and explain fallback.
- Binary files may be missing or truncated; validate boundaries before reading or allocating Blender data.
- DDS formats may be unsupported in Blender 3.6; report image failures while retaining geometry.

### Task 1: Resource readers

Files: `src/Tools/BlenderSurvarium/io_scene_survarium/config.py`, `model.py`.

Interfaces: `read_config(path) -> dict`, `discover_models(path, recursive) -> list[Path]`,
`read_model(path, all_lods, warn) -> list[Surface]`, `read_geometry(path, vertex_type, warn) -> Geometry`.

- [x] Implement checked config tree reader for inline scalar and referenced string/vector records.
- [x] Implement block traversal, export type layouts, half-float UVs and 16/32-bit indices.
- [x] Implement selection normalization, model discovery, settings LOD/material mapping, fallbacks.
- [x] Review offsets against original binary resources using static analysis, without executing addon.

### Task 2: Blender integration

Files: `materials.py`, `importer.py`, `__init__.py` in the addon directory above.

Interfaces: `MaterialLibrary.material(name) -> bpy.types.Material`,
`import_models(context, paths, options) -> ImportReport`, Blender import operator and preferences.

- [x] Implement material instance parsing, texture path resolution, node graphs and missing image reports.
- [x] Implement mesh construction, primary/secondary UV/optional color, coordinate conversion, per-model/per-LOD collections and cleanup on failure.
- [x] Implement folder/file selection, recursive batch option, paths, scale/axis options, detailed report and progress.
- [x] Statically inspect Blender API usage against installed 3.6 scripts/API documentation.

### Task 3: Review and delivery

Files: tool `README.md`, `FORMAT.md`, `artifacts/BlenderSurvarium` package; installed addon copy.

- [x] Review final source for corrupt input, false LOD filtering, partial import failures and UI usability.
- [x] Parse source using Python 3.10 AST without importing or executing addon code.
- [x] Create installable ZIP (source packaging only, no compilation/build), copy addon into Blender 3.6 addons directory.
- [x] Compare source/installed/archive contents using hashes and inspect archive paths.
- [x] Document known limits and installation/import steps, report actual verification scope.

## Execution record

- Tasks 1 and 2 implemented inline. No addon functions imported or executed.
- Native bundled Python 3.10 AST parsing of all five modules succeeds; local imports resolve.
- Independent static inspection: 20,041 geometry parts, seven vertex layouts, 52 absent metadata files, no malformed block boundaries/index sizes; all index buffers are 16-bit.
- Independent static inspection: 3,633 original settings trees, no malformed config trees; all have LOD hierarchy.
- Ruling: retain primary geometry/UV for missing static stride-32 metadata rather than silently guess color versus UV2 — the other fields have identical offsets, and the discarded ambiguous field is reported.
- Ruling: recompute normals rather than approximate the undecoded packed source values — shading may differ from the game.
- Ruling: comply with the user's test/build prohibition; verification is static only and does not establish Blender runtime behavior.
- Independent final code review completed with no Critical/Important findings; minor DDS failure caching issue fixed and statically inspected. No deferred minors.
- Reviewer declined runtime behavior (prohibited), exact source-normal fidelity, excluded_surfaces semantics, alternative material sets and full shader fidelity. Those limits are explicit in README/VERIFICATION; source LOD memberships remain authoritative.
- Delivery copied to `Z:/Bender/3.6/scripts/addons/io_scene_survarium`; installable source ZIP and SHA-256 manifest in `artifacts/BlenderSurvarium`.
- Original resources and unrelated checkout changes left intact; no commit/merge/push performed.
