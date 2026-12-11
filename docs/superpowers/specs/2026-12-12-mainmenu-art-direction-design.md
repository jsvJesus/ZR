# ZoneReborn main menu art direction

The user wants a polished game menu using existing Flash textures, adapted to
ZoneReborn's functionality and inventory styling. They explicitly reject a copy
of the Survarium menu and leave the visual composition to the implementer.

The first treatment was rejected after the user reviewed it in the client: its
raised, scratched metal buttons looked old, the added wordmark was unwanted, and
the currency icons should have been preserved. The project name may appear only
in the document/window title, never as menu branding.

Use a compact account/faction header with horizontal navigation, a restrained
right task panel, a compact lower-left battle-pass panel and a lower-right play
control. Use flat login controls, matte graphite material and an original red
paint strip for the main action. No tiled scratched-metal button plates, raised
frames, added wordmark or replacement currency icons. Preserve the existing
currency/credits.png and currency/gold.png resources and all menu functionality.
Leave the native 3D scene visible without the previous heavy side shading.

Approaches considered: reusing the rejected metal plates repeats the user's
complaint; reproducing the original Flash layout contradicts their direction.
The revision uses quieter materials selected from login_menu, league_general
and panel_league, with a layout adapted to this project's existing interactions.

Preserve existing element IDs, navigation destinations, localization, state-driven
availability, account/VIP information, character creation and native bridge calls.
Apply the same materials to secondary screens and dialogs. On smaller clients,
move navigation below the account row and keep character creation usable.

Extract only selected images from the supplied DDS atlases into local PNG files.
Record source paths, GFX image IDs, crop rectangles and hashes in a manifest. No
runtime dependency on Z:/Z/SRV/flash and no new packages or generated artwork.

Verification is source review and static analysis only: AGENTS.md forbids tests,
test applications and project builds. Visual appearance in the running client
will remain unverified. Work in the requested checkout and preserve unrelated
existing changes. Do not commit or publish.
