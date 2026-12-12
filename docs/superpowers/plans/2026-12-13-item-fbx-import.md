# Item FBX Import Implementation Plan

> **For agentic workers:** implement tasks sequentially in this session. User's AGENTS.md prohibits tests, test applications and builds; use source inspection and static analysis only.

**Goal:** Import FBX and assign its game model to the selected weapon or clothing item.

**Architecture:** Assimp conversion into existing BigWorld character resources; no runtime FBX dependency. Preserve skeletal bindings and weapon sockets, stage resources in a unique folder, fill Item Editor fields, and retain the existing explicit Save Changes flow.

**Tech Stack:** C#, AssimpNetter 6.0.5, Avalonia, existing packed section/primitive readers and DDS conversion.

**Spec:** `docs/superpowers/specs/2026-12-13-item-fbx-import-design.md`.

## Global constraints

- No builds, tests or test applications. No changes to the already modified item catalog files.
- New resources only; no replacement of source characters2 resources.
- No dependency installation. Read installed package documentation for API details.

### Task 1: Resource encoding

- [ ] Add `Characters/Import/CharacterResourceWriter.cs`: packed metadata and primitive binary encoding matching `PackedSection`, `PrimitiveReader` and `BigWorldPrimitives`.
- [ ] Inspect header offsets, alignment, boolean representation, signed normals, 3-influence byte weights, secondary UV and material references against readers.

### Task 2: FBX conversion

- [ ] Add `CharacterFbxImporter` and focused skeleton/geometry partials under `Characters/Import`.
- [ ] Public options: nullable rigid bone, additional texture folder. Result: model path, mesh/vertex/triangle counts and warnings.
- [ ] Preserve hierarchy/HP markers without PreTransformVertices; map clothing to avatar bones and inverse binds; support explicit rigid binding and template weapon skeleton.
- [ ] Convert UV/materials/textures using existing DDS importer. Reject unsupported weights, ambiguous names, invalid geometry/transforms and missing weapon sockets before publication.
- [ ] Validate staged resources using the production readers within the importer. Publish a unique revision directory only after validation. Remove only files created by a failed import.

### Task 3: Item Editor integration

- [ ] Add `ItemEditorWindow.ModelImport.cs`: FBX picker, binding/material settings, cancellation and safe busy/close handling.
- [ ] Fill ModelPath for weapons and ModelNames for clothing, optionally OnFlorModel; defer catalog mutation to Save Changes.
- [ ] Clear old ModelNames entries; prevent AlternativeModelsList from overriding the newly assigned clothing model.
- [ ] Add user workflow documentation and inspect the entire diff, package API usage and all consumer paths. Run `git diff --check` only.

## Review focus

Unit scale / row-vector matrices, offsets and rest pose; byte weight rounding and 86-entry palettes; missing Skin and rigid binding; socket preservation; clothing alternatives; cancellation and directory publication; no loss of unsaved editor changes.
