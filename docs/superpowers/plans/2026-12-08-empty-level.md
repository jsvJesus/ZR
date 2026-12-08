# Empty level implementation plan

**Goal:** Create a persistent level with an empty scene, then place models at exact coordinates for authoring the main menu environment.

**Spec:** User request in the current conversation. Main menu scene rendering is the intended consumer; connecting the level to Client is a separate integration.

**Architecture:** Add an explicit `HasTerrain` manifest flag defaulting to true for compatibility. A new level without terrain has an empty objects document, no source import, terrain tiles or terrain renderer. Reuse object transforms, scene persistence and camera persistence. Add coordinate insertion beside the model catalogue because mouse placement requires a surface.

**Constraints:** No tests, test applications or builds (AGENTS.md). Existing levels stay compatible; existing directories are never overwritten. Verify by source reading and static analysis.

- [x] Implement atomic empty level creation and terrain-free loading/rendering.
- [x] Add editor File/toolbar creation command and a level name dialog; open the new level in object placement mode.
- [x] Add XYZ insertion of a loaded model, with its model origin at the entered position and normal undo/save support.
- [x] Review creation/open/save, absent terrain, coordinate validation, UI bindings and existing-level paths statically.

**Verification:** AXAML parsed as XML; no duplicate control names or missing click handlers. Existing level manifest inventory uses the compatible terrain-enabled default. Reviewed exact-origin insertion through SceneObjectTransform/SceneData and persistence through SceneEditStorage/LevelWorkspace; no terrain resources are required on the new load path. Independent static review reported no actionable findings. `git diff --check` found no whitespace errors. No tests, test applications, editor runs or builds were performed; runtime behavior is unverified.
