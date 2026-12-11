# Survarium portable FBX exporter

User requested a separate exporter after Blender/3ds Max round trips lost textures.
Prior authorization to implement autonomously remains in force. Use writing-plans
and executing-plans workflows, with user-required static-only verification.

## Evidence and design

The installed Blender 3.6 FBX writer uses PrincipledBSDFWrapper, which only
recognizes direct Image Texture links (or Image -> Normal Map for normals).
The importer uses MixRGB/Math/normal reconstruction. Existing administrative_01.fbx
contains 28 materials but only 10 Texture/Video objects, all metallic DDS maps;
no albedo texture connections. References point to absolute original DDS paths.

Implement a separate Blender 3.6 addon `io_scene_survarium_fbx`. It evaluates
the supported importer node operations into PNG maps, creates temporary simple
Principled materials and static mesh copies, then delegates geometry/FBX syntax
to the bundled FBX writer. Store PNG in `<name>_textures` with relative references.
No dependency on importer registration; use NumPy bundled with Blender 3.6.
Do not modify importer/decal behavior or original scene data. Export from the
textured original scene; previously stripped FBX cannot supply missing textures.

## Files / tasks

- [x] `pixels.py`: bounded node expression evaluation, image sampling, explicit
  byte sRGB decoding/PNG encoding, normal reconstruction and scalar maps.
- [x] `materials.py`: temporary direct-link export materials, RGBA base/opacity,
  roughness/metallic/emission and normal PNG, explicit unsupported-node errors.
- [x] `exporter.py`: selected/visible static meshes, evaluated copies, temporary
  scene, bundled FBX writer, relative paths, atomic final FBX replacement, cleanup
  on both success and exceptions, JSON manifest.
- [x] `__init__.py`: separate File > Export entry, ExportHelper, selection,
  modifier and resolution options, detailed report.
- [x] README/verification, independent source review, Python3.10 AST analysis,
  source ZIP, install into `Z:/Bender/3.6/scripts/addons`, content/hash comparison.

## Review focus

Known scalar/Color/Alpha graph paths must produce direct image links. DXT5nm
must become conventional RGB normals. Apply tint and opacity once. Reject
unsupported nodes/mapping rather than silently lose textures. Temporary materials,
objects, meshes, images, scene and active window scene must be cleaned/restored.
Keep source mesh material slots, selection, transforms and image paths intact.
Keep external PNG alongside FBX for legacy 3ds Max; shader fidelity is bounded by
legacy FBX Phong mapping, not arbitrary Blender graphs or game lighting.

Tests, test applications, Blender/Max launches and project builds are prohibited.
All checks are source reading and static binary/syntax analysis. Do not overwrite
the user's existing Buildings FBX files during development.

## Completion record

- Four Python modules parsed using bundled Python3.10 AST without importing or executing them.
- Independent source review found material-slot clearing/evaluated-slot defects;
  fixed by replacing evaluated copied slots in place with OBJECT overrides.
- UV validation localized per material/mesh; implicit secondary render UVs and
  unsupported sampling modes rejected explicitly.
- Textured normal strength rejected instead of silently sampling one pixel.
- FBX material conversion keeps direct PNG links; RGB normal and RGBA albedo/opacity
  chains preserve supported source operations and tint once.
- Source/install/ZIP byte identity confirmed for six files. Exporter installed in
  `Z:/Bender/3.6/scripts/addons/io_scene_survarium_fbx`; ZIP and SHA256 manifest in
  `artifacts/BlenderSurvariumFbx`.
- Existing importer1.0.1 files still match their previous delivery manifest,
  confirming no importer/decal changes.
- No runtime result or Blender/Max compatibility roundtrip is claimed. User
  restrictions prohibited application execution, tests and builds.
