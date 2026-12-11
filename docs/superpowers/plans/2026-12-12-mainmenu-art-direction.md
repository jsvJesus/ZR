# Main menu art direction implementation plan

> **For agentic workers:** Use superpowers:executing-plans to implement this plan task-by-task. Project instructions override test and build steps.

**Goal:** Give the existing ZoneReborn menu a coherent game presentation using original Flash materials.

**Architecture:** Preserve the HTML/JavaScript interaction contract and native scene. Update layout and styling in the existing CSS modules; import selected DDS subimages as PNG resources with provenance.

**Tech Stack:** HTML, CSS, JavaScript, existing CEF host; Python/Pillow for offline texture extraction.

**Spec:** `docs/superpowers/specs/2026-12-12-mainmenu-art-direction-design.md`

## Global constraints

- No tests, test applications or project builds; static analysis and source inspection only.
- Preserve native bridge calls, localized text, state-driven controls and existing element IDs.
- Keep the centre transparent for the native 3D scene and character preview.
- Work in the requested checkout; leave unrelated changes untouched; do not commit.

## Review focus

- Small and non-16:9 clients: navigation, side panels and play control must not overlap.
- Missing player and character creation: preserved visibility rules and preview space.
- Disabled and active controls: distinct states, including keyboard focus.
- Long localized labels: allow wrapping or ellipsis without hiding controls.
- New resources: resolve every CSS/image path locally and retain source provenance.

### Task 1: Import original texture materials

- [ ] Inspect GFX subimage rectangles and corresponding DDS crops.
- [ ] Export selected surface, button, progress and currency images to `bin/packs/ui/mainmenu/flash/`.
- [ ] Record source hashes and exact crop rectangles in `flash/manifest.json`.

### Task 2: Compose the menu and shared controls

- [ ] Update `mainmenu.css` and minimally adjust `index.html` for the brand and layout.
- [ ] Adapt `character-creation.css` and `account-access.css` to the shared materials.
- [ ] Preserve JavaScript handlers, native state updates and localization.

### Task 3: Static review and resource documentation

- [ ] Inspect CSS syntax, HTML structure, resource paths and preserved IDs/data attributes.
- [ ] Review responsive geometry and state-dependent rules from source.
- [ ] Update the menu resource README and record completed plan steps.
- [ ] Inspect the final diff and report that runtime visual verification was not performed.
