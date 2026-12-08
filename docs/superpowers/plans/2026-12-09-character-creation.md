# Account character creation implementation plan

**Goal:** New accounts have no characters; require explicit name/faction/starter clothing/color creation from the main menu, with live 3D preview and authoritative persistence.

**Spec:** User's Wind/Order/Syndicate descriptions, two presets per faction, torso/legs/boots and clothing colors only. Shared base face remains unchanged. `Russian: Ветер` for Syndicate is a typo, use Синдикат. Type30100 is tourist torso; SDK has no tourist pants, so Wind uses Mabuta30105 in both presets (original SO does this too).

**Architecture:** Account registration remains account-only. Add encrypted character profile/create messages and an account-locked SQL transaction, unique normalized character names and a new appearance migration. The client displays an empty scene/central prompt until creation; preview drafts never create database characters. Persist approved faction, starter garment IDs and per-slot palette IDs and reload them on reconnect. Reuse SO model composition and material masks for colors, with a stock RGB fallback for unmasked clothing.

**Constraints:** No tests, test applications, builds, application launches or database migration execution. Preserve existing user edits. Static verification and independent source review only. Never trust client-selected account IDs or unrestricted garment IDs. First-character creation only; multi-character selection is deferred.

- [x] Research original SO creation and verify requested equipment against SDK.
- [x] Add server-authoritative profile/create transport, shared validation and MySQL persistence/migration.
- [x] Add per-slot starter clothing colors and live, cancellable 3D preview.
- [x] Add mandatory empty-account prompt and HTML creation flow for name/faction/presets/garments/colors.
- [x] Connect CEF commands and keyboard input, synchronize roster/pending/errors and reload saved appearance.
- [x] Statically review original registration behavior, wire contracts, SQL atomicity, disconnected/error flows, UI state/focus, asset references and preservation of unrelated changes.

## Original SO evidence

- `sdk/extendedGUI/MainMenuGUI/ui/screens/NewCharScreen2.as`: first-character flow, name validation and separate clothing/face controls; model changes send NEW_CHAR_VIEW and creation sends CREATE_CHAR.
- `sdk/extendedGUI/MainMenuGUI/communication/Character.as`: StartCharCreating asks for appearance configuration.
- `sdk/scripts/client/soGUI/LoginScreenFlash.pyc_dis`: character creation options come from charMakerCfg and DyeConstant palettes.
- `sdk/scripts/client/AvatarDummy.pyc_dis` and `StalkerModel.pyc_dis`: clothing color uses packed colorise materials and RGBA channels.
- `sdk/scripts/common/data/items_pyson/CLOTH.pyson`: requested garment identities confirmed; body117, legs119, boots123. Tourist30100 is a jacket, original creation pairs it with Mabuta30105.

## Verification and activation

Static parsing found balanced HTML, no duplicate IDs, no missing static DOM references/resources, matching RU/EN dictionaries (102 keys each), and valid preset references for all six outfits and twelve palette IDs. JS syntax checks and `git diff --check` pass. Existing migrations001–003 are unchanged. Independent backend and UI/appearance reviews found no remaining actionable issues after replacing native select popups with in-document clothing buttons.

No tests, builds, applications or database operations were run. Runtime rendering, typing and the actual database round trip remain unverified under AGENTS.md. Deployment requires rebuilding both Client and Server (protocolv5) and applying migration004 with the existing `Server --migrate` command before normal server startup. Existing incomplete legacy character rows are reported unavailable rather than silently replaced. User-authored level/environment edits observed during this task were not modified by this implementation.
