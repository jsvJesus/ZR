# Main menu art direction implementation plan

> **For agentic workers:** Use superpowers:executing-plans to implement this plan task-by-task. Project instructions override test and build steps.

**Goal:** Give the existing ZoneReborn menu a coherent game presentation using original Flash materials.

**Architecture:** Preserve the HTML/JavaScript interaction contract and native scene. Load a dedicated material/composition theme after the existing CSS modules; import selected DDS subimages as PNG resources with provenance.

**Tech Stack:** HTML, CSS, JavaScript, existing CEF host; Python/Pillow for offline texture extraction.

**Spec:** `docs/superpowers/specs/2026-12-12-mainmenu-art-direction-design.md`

## Global constraints

- No tests, test applications or project builds; static analysis and source inspection only.
- Preserve native bridge calls, localized text, state-driven controls and existing element IDs.
- Keep the centre transparent for the native 3D scene and character preview.
- Project branding appears only in the document/window title.
- Retain currency/credits.png and currency/gold.png. Avoid the rejected scratched metal button treatment.
- Work in the requested checkout; leave unrelated changes untouched; do not commit.

## Review focus

- Small and non-16:9 clients: navigation, side panels and play control must not overlap.
- Missing player and character creation: preserved visibility rules and preview space.
- Disabled and active controls: distinct states, including keyboard focus.
- Long localized labels: allow wrapping or ellipsis without hiding controls.
- New resources: resolve every CSS/image path locally and retain source provenance.

### Task 1: Import original texture materials

- [x] Inspect GFX subimage rectangles and corresponding DDS crops.
- [x] Export selected matte surface, flat control, paint, progress and decorative images to `bin/packs/ui/mainmenu/flash/`.
- [x] Record source hashes and exact crop rectangles in `flash/manifest.json`.

### Task 2: Compose the menu and shared controls

- [x] Add `mainmenu-theme.css`, loaded last, and minimally adjust `index.html` for layout while retaining the original currency icons and title-only branding.
- [x] Apply shared materials to character creation and account/VIP controls through the theme.
- [x] Preserve JavaScript handlers, native state updates and localization.

### Task 3: Static review and resource documentation

- [x] Inspect CSS syntax, HTML structure, resource paths and preserved IDs/data attributes.
- [x] Review responsive geometry and state-dependent rules from source.
- [x] Update the menu resource README and record completed plan steps.
- [x] Inspect the final diff and report that runtime visual verification was not performed.

## Implementation decisions

- Use one explicit theme layer, following the existing inventory-theme.css
  pattern, so the shared interaction styles remain intact. The theme also owns
  the placement of account/VIP and creation controls.
- Execute in the user's requested checkout and preserve unrelated work.
- Source inspection and static resource analysis replace all test/build steps
  because the user's project instructions expressly prohibit those steps.

## Verification results

- HTML inspection: all 72 existing element IDs and all 34 button attribute sets
  are preserved; no duplicate IDs or mismatched HTML closing tags.
- Revised resource inspection: all 32 HTML/CSS file references resolve locally.
- All 10 remaining imports are used; dimensions, DDS/PNG hashes, crop bounds
  and decoded RGBA pixels match the source crops. The original two currency
  icon paths are restored, and no branding appears outside the document title.
- CSS lexical inspection: balanced blocks, functions and strings across the four
  stylesheets. `git diff --check` reported no whitespace errors.
- Independent read-only source review of the revision found no concrete Critical,
  Important or Minor regression. It reviewed CSS precedence, header/grid and
  responsive geometry, native transparency, state visibility and title-only branding.
- No tests, project builds, client launches or browser previews were performed.
  Rendered font metrics and appearance in the running game remain unverified.

## User feedback revision

- Removed the menu wordmark entirely and restored the original currency icons.
- Replaced the vertical metal-button rail with unframed header navigation.
- Selected flat login controls, graphite surface and a paint action strip from
  additional Flash libraries; removed the unused imported metal/coin textures.
- Reduced VIP to account information, compacted battle-pass content, removed
  panel indices and heavy side shading. The data, actions and labels remain.
- Static analysis can establish structural correctness, not subjective visual
  quality. Do not present a clean source review as evidence of visual approval.
