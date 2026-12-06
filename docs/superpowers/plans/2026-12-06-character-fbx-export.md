# Character FBX 2012 Export Implementation Plan

> **For agentic workers:** Use superpowers:executing-plans to implement this plan in place. User requested code directly; no further design approval is needed.

**Goal:** Export a selected equipment item, an assembled character, or a source `.model` as editable FBX for the user's installed 3ds Max 2012.

**Architecture:** Load source geometry without animation playback. Convert the game's palette/BlendBone skinning into ordinary joints and normalized weights in a shared avatar reference pose. Write binary FBX 7.2 (7200) directly, with materials and two UV channels, avoiding an exporter that silently writes a newer FBX version.

**Tech Stack:** C#, System.Numerics, existing BigWorld readers, Avalonia, binary FBX 2012. No new runtime dependencies.

**Spec:** User requests in this conversation: embedded editor exporter, mesh with optional skeleton and optional weights, equipment authoring, target 3ds Max 2012. Weights require a skeleton. Default includes both. Mesh-only and skeleton-without-weights use the same reference geometry.

## Global Constraints

- Do not create or run tests, test applications, or project builds (AGENTS.md).
- Verify by source/resource inspection, static C# parsing, and `git diff --check`.
- Work in the requested workspace; preserve unrelated files and changes.
- Export bind/reference pose, independent of the live animation or terrain position.
- Declare meter units and Y-up, convert handedness and UV origin consistently.
- Source packs are read-only; stage the output and publish the FBX after successful completion.

## Review Focus

- Garments with different inverse binds: BlendBone transforms must become skin bind transforms, not visible duplicate deforming joints.
- Material groups sharing a vertex buffer: export only referenced vertices and remap weights/UVs consistently.
- Weights without skeleton: disabled in UI and rejected by exporter API.
- Attached weapons/modules: preserve reference placement and keep their independent bone names distinct from avatar joints.
- Cancellation/failure/overwrite: preserve the previous FBX and do not modify source textures or models.

### Task 1: Reference data preparation

- [ ] Add animation-free export loading and source mesh/material names.
- [ ] Add export options and prepare compact meshes, reference skeleton, palette influences, bind vertices and normals.
- [ ] Inspect the actual avatar, jacket, hands and attachment source formats and map them against the preparation algorithm.

### Task 2: FBX 7200 serialization

- [ ] Add a binary writer using 32-bit node records and FBX 7200 footer.
- [ ] Write global settings, definitions, models, geometry, UV1/UV2, normals, diffuse materials/textures, skeleton attributes, skin clusters and bind pose.
- [ ] Stage output with cancellation and safe overwrite; copy textures into a unique companion folder when requested.
- [ ] Compare the schema against the existing SDK-2012 `mask_gp7.FBX` source asset and documented version 7200.

### Task 3: Editor integration and documentation

- [ ] Add export controls to Character Editor, with skeleton/weights dependency and asynchronous cancellation through its existing session.
- [ ] Support selected item, whole outfit, and a local source `.model` under characters2; no opened level is necessary for export.
- [ ] Document Max 2012 import settings and shader/animation scope.
- [ ] Perform static syntax parsing, whitespace checks and independent source review; record limitations without claiming runtime validation.

## Execution record

- Confirmed installed Autodesk 3ds Max 2012 and FBX Plug-in 2012.0 in Windows uninstall metadata.
- Read the shipped mask_gp7.FBX as data: binary version 7200, node record format, materials, UV layer/texture connections and footer.
- Source-data inspection confirms per-garment BlendBone inverse binds and three palette-based vertex influences.
