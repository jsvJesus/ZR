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

- [x] Add `Characters/Import/CharacterResourceWriter.cs`: packed metadata and primitive binary encoding matching `PackedSection`, `PrimitiveReader` and `BigWorldPrimitives`.
- [x] Inspect header offsets, alignment, boolean representation, signed normals, 3-influence byte weights, secondary UV and material references against readers.

### Task 2: FBX conversion

- [x] Add `CharacterFbxImporter` and focused skeleton/geometry partials under `Characters/Import`.
- [x] Public options: nullable rigid bone, additional texture folder. Result: model path and mesh/vertex/triangle counts; unsupported inputs fail explicitly rather than returning a partially converted model.
- [x] Preserve hierarchy/HP markers without PreTransformVertices; map clothing to avatar bones and inverse binds; support explicit rigid binding and template weapon skeleton.
- [x] Convert UV/materials/textures using existing DDS importer. Reject unsupported weights, ambiguous names, invalid geometry/transforms and missing weapon sockets before publication.
- [x] Validate staged resources using the production readers within the importer. Publish a unique revision directory only after validation. Remove only files created by a failed import.

### Task 3: Item Editor integration

- [x] Add `ItemEditorWindow.ModelImport.cs`: FBX picker, binding/material settings, cancellation and safe busy/close handling.
- [x] Fill ModelPath for weapons and ModelNames for clothing, optionally OnFlorModel; defer catalog mutation to Save Changes.
- [x] Clear old ModelNames entries; prevent AlternativeModelsList from overriding the newly assigned clothing model.
- [x] Add user workflow documentation and inspect the entire diff, package API usage and all consumer paths. Run `git diff --check` only.

## Review focus

Unit scale / row-vector matrices, offsets and rest pose; byte weight rounding and 86-entry palettes; missing Skin and rigid binding; socket preservation; clothing alternatives; cancellation and directory publication; no loss of unsaved editor changes.

## Verification record

Read both packed/primitive reader implementations and the character animation/attachment consumers; inspected installed AssimpNetter 6.0.5 and Avalonia 12.1.4 API documentation. Independent static review found a cancellation race before assigning fields, fixed with a post-await cancellation check. A subsequent source/matrix review identified FBX root unit scaling: coordinate units are now normalized consistently for positions, node locals and inverse binds before attaching equipment. Geometry is preserved algebraically (`p' O' B' = p O B`), while socket bases and extra garment joint translations use physical game units. Root uniformity and orthogonality are checked explicitly.

No tests, test applications, project builds or editor launches were created/run. `git diff --check` passed; new source files were also inspected for trailing whitespace. Runtime validation calls are part of the product import path and were not executed during development.
