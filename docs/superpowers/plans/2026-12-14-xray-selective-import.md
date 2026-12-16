# Selective X-Ray Import Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox syntax for tracking.

**Goal:** Import selected level geometry, LODs, trees, FastPath and details in Blender 3.6.

**Architecture:** Extend the installed io_scene_xray operators. Preserve the existing
level readers, add lazy external buffers, and filter visuals before object creation.
Reconstruct detail instances from density slots with shared geometry.

**Tech Stack:** Python 3.10, Blender 3.6 Python API, standard library.

**Spec:** ../specs/2026-12-14-xray-selective-import-design.md

## Global Constraints

- No tests, test applications, Blender execution or builds; static analysis only.
- Edit Z:/Bender/3.6/scripts/addons/io_scene_xray, retain a backup.
- No new dependencies. Existing full import remains available.

## Review Focus

- Companion files missing or version mismatch: report actionable import errors.
- Filtered children and parents: preserve IDs and skip absent objects.
- LOD-only: avoid reading external vertex/index buffers.
- FastPath: use its own container indices and no invented UVs/materials.
- Huge details grids: skip out-of-bounds rows and enforce the instance limit.

### Task 1: Selective level import

Files relative to the installed addon: formats/level/imp/{ops,main,geom,visual}.py,
new formats/level/imp/{selection,buffers}.py; formats/ogf/imp/gcontainer.py.

- [x] Add mode/bounds/limit properties; resolve geom/geomx to companion level.
- [x] Add lazy geometry buffer load_range reads; close file handles in finally.
- [x] Filter visuals with original ID slots, retained hierarchy, bounded geometry.
- [x] Read FastPath containers separately and create position-only meshes.
- [x] Inspect all callers of level.visuals and buffer consumers.

### Task 2: Detail distribution

Files: formats/details/{ops,imp}.py and new formats/details/scatter.py.

- [x] Add optional scatter controls and context fields.
- [x] Decode slots v3 and v2, sample density with a deterministic seed.
- [x] Create shared Geometry Nodes instances in a collection; enforce bounds and count.
- [x] Keep original slots import optional and independent of distribution.

### Task 3: Static verification and documentation

- [x] Parse all addon Python files with ast.parse, without importing the addon.
- [x] Review indices, coordinate conversion, property registration and errors.
- [x] Save instructions including full import, component modes and detail limits.
- [x] Record backup path and explicitly state runtime verification was not performed.

## Execution record

Implemented directly in the user-specified installed addon. No project source
files, existing staged changes, branches or commits were altered. The project
contains unrelated concurrent changes; they were left intact.

Ruling: use static analysis instead of test-driven checks because the user's
AGENTS.md explicitly prohibits creating/running tests and builds. Runtime Blender
behavior remains unverified.

Ruling: details scatter is an approximate density preview, using slot base height
without terrain projection. Exact per-plant transforms are not present in the
input. This may put plants below/above sloping ground; documented in the guide.

Ruling: retain full-level hierarchy when unfiltered; flatten component/limited
imports, retaining selected LOD parent relationships. Services are omitted for
limited full-level imports because their sector roots may have been filtered out.

Ruling: use Geometry Nodes instances rather than one object per plant; they keep
large previews compact but may require realizing instances before mesh export.

Fresh read-only review: review_xray_import. Fixed its findings: unsupported RNA
FASTPATH enum (use NORMAL plus source marker), missing tree transforms in
FastPath, and random-stream changes at crop boundaries. No deferred findings.
Additional source review added per-selection material loading, conventional SDK
texture lookup, checked index ranges, and a conservative material fallback for
older OGF versions. All Python sources parsed with the bundled Python 3.10 AST.

Backup: Z:/Bender/xray_import_backup_20261214_012134/io_scene_xray.
Guide: Z:/Bender/3.6/scripts/addons/io_scene_xray/IMPORT_LEVEL_GEOMETRY.md.
Reviewable diff: 2026-12-14-xray-selective-import.patch (alongside this plan).
