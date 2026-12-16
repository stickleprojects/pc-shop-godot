# Spec: Pick up a part and look at it closely

Intent: ./intent.md

## Summary

With the hand tool, a click (a press that doesn't move) on a loose graphics card on the bench or in the
parts box lifts it into a close view at once, and so does pulling a card out of its slot into the parts box: the card is drawn large in the middle of the 640×480 picture,
in front of a softly blurred bench. The player turns it on all three axes, brings it nearer or
further, and reads the names of what is under the pointer. Putting it down (a click on the blurred
background, or Esc) returns the card to where it was, with nothing about the part or machine changed.
While the part is held the bench waits, but power, sounds and start-up carry on. A press that moves
still drags the card as today; only a pull from the slot that ends in the parts box opens the view. A card still in its slot can't be picked up; a message says it has to
come out first. The hand view works for any part that is made viewable, not only the card. The rules
(turn, zoom, limits, when a part can be picked up or put down) live in `src/Core`; the view, blur,
controls and hover names live in `src/Game`.

## Requirements

- R1. With the hand tool, a click (a press without a drag) on a loose card on the bench or in the parts box picks it up: the card is shown in the middle of the picture, large, in front of a softly blurred view of the bench. It opens at once, with no lifting animation.
- R2. While a part is held, left-drag turns it left, right, up and down, and `Q` and `E` or a right-drag to the side roll it, so that every side can be seen (chips, contacts, bracket and back).
- R3. While a part is held, the wheel, `+`/`-` and right-drag bring it nearer or further, within limits set in Core, near enough to see the burnt patch on the dead card clearly. `Z` brings the part back to how it came up, its turn and its distance.
- R4. While a part is held, the name of what is under the pointer is shown, as it is on the bench.
- R5. Putting the part down, by a click on the blurred background or by Esc, returns it to where it was (its place, position and orientation), and nothing about the part or the machine changes because it was looked at. Esc then doesn't open the menu.
- R6. While a part is held, the bench waits: turning the part doesn't turn the case, and nothing behind the part can be clicked. The machine's power, sounds and start-up carry on.
- R7. A press that moves still carries the card between its places as it does now. When a card pulled out of its slot lands in the parts box, it is picked up for a look at once, and putting it down leaves it in the parts box. No other drag picks a card up: not one to the bin, one let go back over the slot, or one that starts from the bench or the parts box.
- R8. A card still in its slot can't be picked up for a close look: a click on it shows a message that it has to come out first.
- R9. The hand view works for any part that is marked viewable, with no change to the hand view itself; the card is the only part marked viewable in this change.
- R10. The held part is drawn at 640×480 with the same palette and outlines as the bench, the blur applies only to the background, and no written label says "burnt" or "dead".
- R11. With a part held, the game runs at 60 fps or better on the laptop's GPU, and the first job can still be finished in under 5 minutes, closing at once the close look that opens when the card is pulled out.

## Acceptance criteria

- AC1 (R1): In an xUnit test, the Core pick-up rule accepts a loose viewable part on the bench and one in the parts box, and a press released without moving beyond the drag threshold counts as a click.
- AC2 (R1): In engine, a click with the hand on the card on the bench puts it in the held state: it is centred in the picture, scaled up beyond its bench size, and the background is rendered blurred.
- AC3 (R1): In engine, the same click on a card in the parts box picks it up in the same way.
- AC4 (R2): In an xUnit test, a drag delta turns the held orientation by the matching amount left, right, up and down, and `Q` and `E` and a right-drag left and right roll it on Z, with no limit that hides any side.
- AC5 (R2): In engine, simulated left-drag and `Q`/`E` input rotate the held card, and each of its sides (chip side, contact edge, bracket, back) can be brought to face the camera.
- AC6 (R3): In an xUnit test, zoom steps from wheel, `+`/`-` and right-drag move the held distance nearer and further and are clamped at the nearest and furthest limits; the nearest limit puts the burnt patch larger than a set size on screen.
- AC7 (R3): In engine, the wheel, `+`/`-` and right-drag each change how near the held card is, and the nearest distance shows the burnt patch of the dead card in a frame test.
- AC8 (R4): In engine, hovering a named part of the held card (a chip, the contacts) shows its name in the hover label, using the same label as the bench.
- AC9 (R5): In an xUnit test, putting down restores the recorded place, position and orientation exactly, and the part's and machine's state is equal before and after.
- AC10 (R5): In engine, a click on the blurred background and Esc each put the card back where it was, and Esc does not open the menu.
- AC11 (R6): In engine, while a card is held, a left-drag does not turn the case, a click on a part behind the held card does nothing, and the machine's power state, sounds and start-up sequence continue.
- AC12 (R7): In engine, a press that moves beyond the drag threshold still carries the card between the bench, slot, parts box and bin as before. A card pulled from the slot into the parts box is then held at once, and putting it down leaves it in the parts box; no other drag picks it up.
- AC13 (R8): In an xUnit test, the Core pick-up rule refuses a part that is fitted in its slot and returns a reason that it has to come out first.
- AC14 (R8): In engine, a click on a card in its slot does not pick it up, and shows a message that it has to come out first.
- AC15 (R9): In an xUnit test, the pick-up rule accepts any part marked viewable and refuses one not marked, using a test part other than the card.
- AC16 (R9): In engine, a second test part marked viewable is held through the same hand view without any change to the hand view's code, and no part other than the card is marked viewable in the game's data.
- AC17 (R10): In a frame test, the held part is drawn at 640×480 with the palette and outlines of the bench, and only the background pixels are blurred.
- AC18 (R10): In engine, no text node in the hand view or in the card's hover names contains "burnt" or "dead".
- AC19 (R11): `make fps` with a card held reports 60 fps or better.
- AC20 (R11): An in-engine test plays the first job to completion, putting the card down as soon as the close view opens on pulling it out and not entering it otherwise, and it finishes inside the 5-minute limit.
- AC21 (R1, R2, R3, R4, R5, R6, R7, R8, R9, R10, R11): `make check` exits 0.
- AC22 (R1, R7): In engine, from the first frame after the click, or after the card pulled out of its slot lands in the parts box, the held card is at its full held size and place, and stays there: no lift is drawn.
- AC23 (R2, R3): In engine, with a card held, a right-drag to the side rolls it without zooming, and `Z` after turning, rolling and zooming brings back the turn and the distance it came up with.
- AC24 (R7, R10): In engine, while a card is dragged only that card is highlighted, whatever the pointer passes over, and a card picked up by a real click or pull has none of the bench's yellow tint.

## Policy concerns

None. `sdlc-security-policy` is a placeholder and this change handles no user data, credentials, network access or external dependencies.

## Out of scope

- Using tools on a held part.
- Picking up parts other than the card.
- Taking out or refitting anything new.
- Any written answer from the look (such as a "burnt" label).
- Open questions: none; Kieron settled them on 16 Dec 2026 (see the intent).
