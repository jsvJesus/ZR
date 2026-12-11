# ZoneReborn main menu art direction

The user wants a polished game menu using existing Flash textures, adapted to
ZoneReborn's functionality and inventory styling. They explicitly reject a copy
of the Survarium menu and leave the visual composition to the implementer.

Use a compact profile and faction header, a left navigation rail, a right task
panel and a prominent lower-right play control. Leave the native 3D scene visible
through the centre. Use worn dark surfaces, warm neutral text and restrained amber
highlights. Avoid turning every piece of information into a separate boxed card.

Approaches considered: replacing textures alone preserves the crowded header;
reproducing the original Flash layout contradicts the user's direction. The chosen
approach reuses original material textures within a ZoneReborn composition.

Preserve existing element IDs, navigation destinations, localization, state-driven
availability, account/VIP information, character creation and native bridge calls.
Apply the same materials to secondary screens and dialogs. On smaller clients,
move the navigation into a horizontal row and keep character creation usable.

Extract only selected images from the supplied DDS atlases into local PNG files.
Record source paths, GFX image IDs, crop rectangles and hashes in a manifest. No
runtime dependency on Z:/Z/SRV/flash and no new packages or generated artwork.

Verification is source review and static analysis only: AGENTS.md forbids tests,
test applications and project builds. Visual appearance in the running client
will remain unverified. Work in the requested checkout and preserve unrelated
existing changes. Do not commit or publish.
