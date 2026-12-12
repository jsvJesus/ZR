# Main menu video reference revision

The user's 16-point request uses https://www.youtube.com/watch?v=bjcsExCq3kA
(Survarium 0.41 UI, 208 seconds) as a visual reference. The supplied source video
was inspected: profile/wallet/header at 0:00; friends at 0:03–0:07; chat at 0:11;
notifications at 0:23; Play at 0:35; VIP at 3:08. It has no audio track.

## Requested result

- Compact player card with a large level, name and experience. Hide all role and
  BetaTester labels in both the header and profile details. Use six text tabs:
  Home, Skills, Equipment, Shop, Clan, Achievements. Workshop and Appearance are
  separate utility icons beside Settings and Exit; the whole header fits one row.
- Parts, Silver and Gold as separate horizontal wallet entries; use existing
  currency/credits.png and currency/gold.png. Remove the generic top-up button
  and Workshop gear/balance. Gold alone has a plus; Silver has an exchange action.
- Faction card below the header: emblem, name and progress; profile and faction
  open their dedicated screens. Keep authoritative values or unknown markers.
- Crown/VIP entry is a wide dark right-edge tile with a grey inactive crown,
  matching the supplied crop. Active VIP turns gold and displays its actual
  active status on Home; the tooltip contains remaining time. The entitlement
  popup remains gold/orange, with no invented prices, perks or purchases.
- Play uses a lower-left red action strip and opens its selection card on Home,
  keeping the live scene visible. It has the original poster, mode checkboxes,
  level and no region selector. The user explicitly chose "Пока карточку и выбор
  режимов": no server queue, fake timer or Leave state. Choices persist, the gear
  toggles the card, and Play opens/applies/closes the selection card.
- Remove System entirely. Closed Global chat is a narrow entry line with the
  latest three received messages above it. Enter opens an expanded panel with
  small channel tabs and bottom input, without a large Chat heading or Send
  button. Show Clan only with membership; no fake clan transport. Preserve the
  existing real Global connection, send acknowledgements and escaped text.
- Friends and Notifications use reference-shaped right-hand flyouts with lists,
  search/status and output; no fabricated players or messages.
- Every menu destination gets its own mounted screen, hiding/stopping the native
  scene while open. Remove Back to Home, since Home is always in the navigation.
  Social/VIP/Play cards are the explicit reference-card exceptions.
  Home and character creation keep the native scene visible.
- Gold top-up and Gold-to-Silver exchange are UI only: user explicitly said
  "Пока без операций". Do not choose a conversion rate or mutate balances.

## Constraints and implementation

Use existing HTML/CSS/JS and CEF/native bridge, selected original source crops,
and the existing client network chat. Preserve account access/security while hiding role display,
character creation, error handling and localization. Project name only in title.
No test code, test applications, builds, browser app previews or package additions
to the project; verification uses static source analysis only. Do not commit.

The earlier attempt at generic metal buttons and its static-only aesthetic
claims were rejected. This revision is based on inspected reference frames,
while retaining this project's data and destinations.
