# Selective X-Ray level import for Blender 3.6

Approved in conversation: extend the installed io_scene_xray addon for
Z:/XraySDK/editors/rawdata/levels/pripyat_full. Work directly in that addon.

Select level, level.geom, or level.geomx. Resolve the companion level file for
visual descriptions and materials. Keep full-level import and add geometry-only,
LOD-only, trees-only, and FastPath modes. Never treat geomx as LOD data. Preserve
visual IDs when filtering; attach only surviving hierarchy nodes.

Read geometry buffers on demand for versions 13/14 to avoid decoding 50 million
vertices when a subset is requested. LOD-only import must not need level.geom.
Support optional spatial bounds and an object limit for very large levels.

Extend the existing details importer with an optional distribution preview using
shared meshes, deterministic density sampling, scale ranges, spatial bounds and
a hard instance limit. Distribution is reconstructed from density slots: original
individual grass transforms are not stored. Keep original models/slots import.

Approaches: extending the existing addon reuses materials, transforms and format
readers. A separate addon would duplicate these; raw buffer import would lose
model boundaries and materials. The first approach was proposed and approved.

Do not create or run tests, test applications, Blender, or builds. Validate by
source inspection and Python AST parsing only. Keep a backup of the installed
addon and provide usage instructions.
