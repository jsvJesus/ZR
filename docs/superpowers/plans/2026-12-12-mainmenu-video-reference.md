# Main menu video reference implementation plan

> **For agentic workers:** Implement inline; independent native bridge and source-asset tasks may use focused agents. AGENTS.md prohibits tests and builds.

**Goal:** Implement the user's 16 menu changes from the inspected video.

**Architecture:** Compact shell with player/wallet/header navigation, home faction
and Play controls, shared social flyouts and individually mounted section screens.
Native bridge publishes real Global messages and pauses the 3D scene outside Home.

**Tech Stack:** HTML/CSS/JS, CEF, existing C# client networking, offline DDS crops.

**Spec:** `docs/superpowers/specs/2026-12-12-mainmenu-video-reference-design.md`

## Global constraints

- No tests, test applications, builds or browser app previews. Static inspection only.
- Title-only project name; preserve existing Gold/Silver icon files.
- No currency operations/rates or fabricated backend data.
- Preserve character creation, role/VIP state and native connection handling.

## Review focus

- Home/screen transitions, native scene visibility and startup/resize readiness.
- Role/VIP updates, missing character and reconnect/disconnect state.
- Global message validity, send acknowledgements, text escaping and focus.
- Social panel focus/escape/outside click and conditional clan membership.
- Wallet actions, long labels, responsive header and local asset provenance.

## Latest eight corrections (supersede the original layout details)

- Remove Back to Home and System entirely.
- Global uses a narrow collapsed entry, three real received previews, small
  expanded channel tabs and bottom input; no large heading or visible Send.
- Play is a Home selection card, not a dedicated screen. User confirmed only
  the card/mode selection for now, with no server queue. The gear toggles it;
  Play opens/applies/closes it; checkboxes preserve chosen modes, without regions.
- Hide every role/BetaTester label from the profile/header and detail screen.
- VIP is a grey crown tile while inactive, gold with an active caption while
  entitled. Remaining time is in its accessible tooltip and the popup.
- Keep six text tabs in one row with profile and wallet; move Workshop and
  Appearance to utility icons beside Settings and Exit. Camera top inset is
  3.8rem at both breakpoints, matching the single header row.
- Latest verification results below supersede the original counts.

Latest source inspection: eight JavaScript files parse; 98 HTML IDs and all 64
constant JavaScript ID references resolve; all 55 local resource paths exist;
75 static labels are translated in EN/RU. Source image hashes/pixels match and
the original currency image bytes remain unchanged. The 80rem compact header
leaves 34.75rem for six text tabs after profile/wallet/utilities/padding/gaps.
Fresh read-only review found no important issues; its minor current-channel
accessible-label issue was corrected. No tests, builds or app launches.

## Tasks

- [x] Native bridge: chat state/send command and native scene visibility control.
- [x] Source assets: select reference-appropriate panel/VIP/header crops.
- [x] Shell: profile, three currencies, text-only navigation/Home, faction, VIP.
- [x] Mounted screens: section routing, Play without regions, UI-only currency actions.
- [x] Social UI: shared chats, notifications output, friends/search and entitlement card.
- [x] Static verification, source review and documentation.

## Verification and integration record

- Inspected the supplied 208-second video with Video Understanding, including
  Friends at 0:03/0:07, chat at 0:11, Notifications at 0:23, Play at 0:35,
  and VIP at 3:08. Selected original panel/tab/VIP crops and copied the exact
  original Play illustration from textures/ui_backgrounds/pvp_search.png.
- User clarified System/news, Global/player chat and membership-only Clan;
  currency conversion remains UI-only, with no transactions or chosen rate.
- Native chat and asset selection were implemented independently; parent
  integrated/reviewed the contracts and exact local resource paths.
- JavaScript syntax parsing, HTML structure/ID references, both localization
  dictionaries, CSS lexical structure and PNG source/output provenance checked.
- Independent read-only source review found two minor issues: heartbeat-only
  account role changes left profile details stale, and footer channel switches
  retained System text in Global. Both were fixed and spot-reviewed.
- Friends, Clan transport, news publishing, purchases and server lists retain
  honest unavailable states where the project has no corresponding service.
- No tests, builds, test apps, browser UI previews or client launches. Running
  appearance, input handling and network interaction remain unverified.
- Final static results: all seven JavaScript files parse; 97 HTML IDs and 62
  constant JavaScript ID references resolve; all 45 local resource paths exist;
  76 static UI labels and 13 destinations have EN/RU translations. All nine
  retained imports match source hashes/dimensions/pixels, and the original
  Gold/Silver image bytes are unchanged. `git diff --check` found no whitespace
  errors. Follow-up review confirmed both reported minor fixes.
