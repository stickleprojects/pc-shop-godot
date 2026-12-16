# Intent: Pick up a part and look at it closely

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M3
Adjustment: 0014-agree-m3-scope

## Problem

The player can't look closely at a part. The graphics card can be dragged between its slot, the bench, the parts box and the bin, but never turned over or brought near. Its chips, gold contacts and burnt patch are modelled, yet they are seen only at bench distance and from whichever side happens to face the eye.

The rest of M3 (Inside the machine) depends on this. Fixings, connectors and chips on the underside of a part can't be used until the player can turn the part to face them.

## Proposed outcome

1. **A loose card can be picked up for a close look.** With the hand, a click on a card on the bench or in the parts box brings it to the middle of the picture, large, in front of a softly blurred view of the bench.
2. **The player can turn it any way round,** on X, Y and Z, and see every side: chips, contacts, bracket and back.
3. **The player can bring it nearer or further,** near enough to see the burnt patch on the dead card clearly.
4. **What is under the pointer is named,** as it is on the bench.
5. **Putting it down returns it to where it was.** Nothing about the part or the machine changes because it was looked at.
6. **The bench waits while a part is held.** Turning the part doesn't turn the case, and nothing behind it can be clicked. The machine's power, sounds and start-up carry on.
7. **Dragging works as it does now.** A press that moves still carries the card between its places; only a click without a drag picks it up for a look.
8. **It works for any part, not just the card.** Later changes in M3 can make another part viewable without changing the hand view itself.

## Affected users and systems

- **Players:** a new way to examine a part, and a click on a loose card now does something.
- **Core (`src/Core`):** how the held part turns and zooms, its limits, and when a part can be picked up or put down. Tested in xUnit.
- **Godot layer (`src/Game`):** the close view, the blurred background, the controls and the names on hover. Tested in engine.
- **Models:** the card may need more detail, or names for its chips and contacts, now that it is seen close up.
- **Documents:** the README's *Hands-on 3D* and *Controls on the bench*, and `docs/model-data.md` if the model gains names.

## Constraints

- **The retro look holds:** the held part is drawn at 640×480, with the same palette and outlines. The blur applies only to the background.
- **60 fps or better on the laptop's GPU** with a part held, measured with `make fps`. The blur is the main cost.
- **The first job plays as it does now.** A player who never uses the close look can still finish, in under 5 minutes.
- **The look gives no written answer.** The burnt patch can be seen, but no label says "burnt" or "dead".
- **Left out, for later changes in M3:** using tools on a held part, picking up parts other than the card, and taking out or refitting anything new.
- **Coding standards (0005):** decisions in Core, no magic numbers, shared test helpers.

## Open questions

Each has a suggested answer, for Kieron to confirm or change.

1. **How does the player turn the part on three axes with a mouse?** Suggested: left-drag turns it left, right, up and down; `Q` and `E` roll it. The wheel, `+`/`-` and right-drag bring it nearer or further, as they zoom the bench now.
2. **How is it put down?** Suggested: a click on the blurred background, or Esc, which then doesn't open the menu.
3. **Can a card still in its slot be picked up this way?** Suggested: no. A click on it shows a message that it has to come out first.
