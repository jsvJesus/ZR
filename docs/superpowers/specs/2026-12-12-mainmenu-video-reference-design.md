# Main menu video reference revision

The user's 16-point request uses https://www.youtube.com/watch?v=bjcsExCq3kA
(Survarium 0.41 UI, 208 seconds) as a visual reference. The supplied source video
was inspected: profile/wallet/header at 0:00; friends at 0:03–0:07; chat at 0:11;
notifications at 0:23; Play at 0:35; VIP at 3:08. It has no audio track.

## Requested result

- Compact player card with a large level, name and experience, no Appearance
  button or menu icon grid. Text-only Home and six existing section tabs.
- Parts, Silver and Gold as separate horizontal wallet entries; use existing
  currency/credits.png and currency/gold.png. Remove the generic top-up button
  and Workshop gear/balance. Gold alone has a plus; Silver has an exchange action.
- Faction card below the header: emblem, name and progress; profile and faction
  open their dedicated screens. Keep authoritative values or unknown markers.
- Crown/VIP entry opens a reference-shaped gold/orange panel with duration
  choices and current entitlement status. No invented prices, perks or purchases.
- Play uses the reference's lower-left red action strip and mode/settings entry;
  its dedicated screen includes existing modes and no region selector.
- Shared bottom chat presentation with System and Global tabs. User clarified:
  System is for announcements/events, Global for player chat and future
  moderation, Clan only for members. Show the Clan tab only with clan membership;
  no fake clan transport. Wire Global to the existing network chat.
- Friends and Notifications use reference-shaped right-hand flyouts with lists,
  search/status and output; no fabricated players or messages.
- Every menu destination gets its own mounted screen, hiding/stopping the native
  scene while open. Social/VIP flyouts are the explicit reference-card exceptions.
  Home and character creation keep the native scene visible.
- Gold top-up and Gold-to-Silver exchange are UI only: user explicitly said
  "Пока без операций". Do not choose a conversion rate or mutate balances.

## Constraints and implementation

Use existing HTML/CSS/JS and CEF/native bridge, selected original source crops,
and the existing client network chat. Preserve account access/role display,
character creation, error handling and localization. Project name only in title.
No test code, test applications, builds, browser app previews or package additions
to the project; verification uses static source analysis only. Do not commit.

The earlier attempt at generic metal buttons and its static-only aesthetic
claims were rejected. This revision is based on inspected reference frames,
while retaining this project's data and destinations.
