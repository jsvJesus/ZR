# Main menu 3D scene implementation plan

**Goal:** Display the authored lvl_00_mainmenu environment and an animated character at Player3DScene behind the existing HTML main menu.

**Spec:** User's saved level, Player3DScene actor, screenshot and instruction to keep the camera close to the character.

**Architecture:** Load the level and its environment with MenuResources. Reuse Dx11Renderer in an offscreen mode and compose its BGRA output beneath the transparent CefSharp UI in Avalonia. Preserve gameplay/editor swap chain rendering. Use the exact authored spawn position/yaw and saved camera orientation, fitting the character into the area between the menu bars on resize; no gameplay locomotion or input.

**Constraints:** No tests, test applications, builds or application launches. Preserve authored scene files and existing unrelated edits. No new raster artwork or UI branding.

- [x] Load and validate the main menu scene/spawn/environment during the loading screen.
- [x] Add offscreen output/readback and idle character presentation to the existing renderer.
- [x] Add menu scene framing/animation and composite its image below the HTML interface.
- [x] Remove HTML scene artwork and make the overlay transparent.
- [x] Statically review lifecycle, resize, pixel format/alpha, camera geometry, UI input and editor/gameplay compatibility.

**Verification:** Parsed authored level/actors/objects JSON: one enabled named player spawn and an existing room model. HTML structure is balanced and no scene artwork remains; JS syntax and `git diff --check` pass. New SharpDX/Avalonia APIs and copy argument order were checked against the installed package XML documentation. Independent source review found no actionable issues. Authored scene files were not modified. No tests, builds, imports or applications were run; actual rendering and performance remain unverified.
