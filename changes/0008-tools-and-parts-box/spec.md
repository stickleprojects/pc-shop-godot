# Spec: Tools and the parts box

Intent: ./intent.md

## Summary

Four playtest fixes from 0006. A right-click puts the selected tool down and returns to the hand. Hover highlighting and labels follow the selected tool, by one rule in Core that hover and actions share, so nothing lights up that the tool cannot use. The power switch answers a click with any tool selected. A parts box on the bench takes any number of removed parts, shows them lying inside, and lets them be dragged out again. It replaces the bench's second loose-card place. The whole 0006 loop, its guards and its data stay as they were, mouse only.

## Requirements

- R1. With any tool selected, a right-click anywhere in the scene selects the hand, as the Hand button does. With the hand already selected, a right-click changes nothing. Esc still opens the pause menu and is not changed by this.
- R2. Which things each tool works on is decided by one rule in Core, and hover (outline and label) and actions both follow it. The screwdriver does not move the cover: a screwdriver press on the cover is refused with the message "pick the hand to move the cover", and is never ignored silently.
- R3. With the screwdriver selected, only what the screwdriver works on highlights and shows its label: the screws, a screw hole a screw can go back into, and the power switch, which every tool works on. Nothing else lights up: not the cover, the cards, the bin, the parts box or the case's other labelled parts (the dressing).
- R4. With the hand selected, what the hand works on highlights and shows its label: the cover, the cards, the power switch, the bin and the parts box. The case's other labelled parts (the dressing: drive bays, vents, buttons, badge, ISA slot, monitor) also still highlight and are named, as in 0001. Screws do not.
- R5. Clicking the power switch switches the machine on or off with any tool selected, and the switch highlights and shows its label with any tool. A click on the switch always acts, whichever tool is selected: it is never ignored.
- R6. An open parts box sits on the bench beside the screw tray, with the hover label "Parts box".
- R7. A part taken out of the machine can be dropped into the parts box. It then lies inside the box where it can be seen, and can be dragged out again to refit it or to put it in the bin.
- R8. The parts box holds any number of parts and is not tied to cards.
- R9. The parts box replaces the bench's second loose-card place, which is removed. The bench keeps its one rest place, where a card bought from stock arrives, and a removed part goes to the box, so the new card stands alone.
- R10. The parts box is our own model in `assets/models/models.blend`, exported to `.glb` by `tools/export_gltf.py`, with a named attachment point for its place on the bench, in the bench's style.
- R11. Everything the player could do in 0006 still works: the loop plays from Accept to being paid with the mouse alone, and every guard still holds with its message: power, cover, screws, money and hand back. The guard messages come from Core's refusal messages (`Refusals` in `src/Core`), not from `data/first_job.json`. Money, prices and beep codes still come from `data/first_job.json`.

## Acceptance criteria

- AC1 (R1): In engine, with the screwdriver selected, an injected right-click in the scene makes the hand the selected tool and the tool bar shows the hand selected.
- AC2 (R1): In engine, an injected right-click with the hand already selected leaves the hand selected and changes nothing else in the scene.
- AC3 (R1): In engine, with each tool in turn selected, a right-click over a part, over empty bench and over the machine returns to the hand each time.
- AC4 (R1): In engine, the Esc key still opens the pause menu, and does not change the selected tool.
- AC5 (R2): An xUnit test of the Core rule gives, for each tool (hand, screwdriver) and each kind of thing (screw, screw hole, cover, card, power switch, bin, parts box, dressing), whether the tool works on it, and the actions' own check uses the same rule (tested in Core by calling the action check and the hover check for every pair and asserting they agree).
- AC6 (R3): In engine, with the screwdriver selected and the pointer over a screw, and over an empty screw hole a screw can go back into, the thing outlines and shows its label.
- AC7 (R3): In engine, with the screwdriver selected and the pointer over the cover, a card, the bin, the parts box and each dressing part (every labelled case part: drive bays, vents, buttons, badge, ISA slot, monitor) in turn, none outlines and none shows a label.
- AC7b (R2): In engine, with the screwdriver selected, an injected press and drag on the cover leaves the cover in place and shows the message "pick the hand to move the cover".
- AC7c (R3, R5): In engine, with the screwdriver selected and the pointer over the power switch, it outlines and shows its label.
- AC8 (R4): In engine, with the hand selected and the pointer over the cover, a card, the power switch, the bin, the parts box and each dressing part (every labelled case part: drive bays, vents, buttons, badge, ISA slot, monitor) in turn, each outlines and shows its label.
- AC9 (R4): In engine, with the hand selected and the pointer over a screw, nothing outlines and no label shows.
- AC10 (R5): In engine, with the screwdriver selected, an injected click on the power switch switches the machine on, and a second click switches it off.
- AC11 (R5): In engine, with the hand selected, an injected click on the power switch switches the machine on and off as before.
- AC12 (R5): An xUnit test of the Core power switch rule shows that for every tool, with the machine on and off, a click changes the power state.
- AC13 (R6): In engine, the parts box is in the bench scene beside the screw tray, open, and the pointer over it with the hand selected shows the label "Parts box".
- AC14 (R7): In engine, with a card taken out of the machine, an injected drag drops it in the parts box, and it then lies inside the box, within the box's bounds, and is no longer held.
- AC15 (R7): In engine, a part in the parts box can be dragged out with the mouse and refitted into its slot in the machine.
- AC16 (R7): In engine, a part in the parts box can be dragged out and dropped in the bin.
- AC17 (R8): An xUnit test of the Core parts box contents adds more than one part, of different kinds, and all are held, with each one removable independently.
- AC18 (R8): In engine, two removed parts dropped in the parts box both lie inside it and both can be dragged out.
- AC19 (R9): In engine, the bench scene has exactly one loose-card rest place, and no second one remains, found by its attachment point name.
- AC20 (R9): In engine, buying a card from stock puts it in the rest place, taking a card out of the machine and dropping it in the parts box leaves the new card alone in the rest place, and the two cards are not in the same place.
- AC21 (R10): `tools/export_gltf.py` exports the parts box to a `.glb` that is committed, the file loads in engine, and it holds the named attachment point for the box's place on the bench, found by the test helpers.
- AC21b (R10): The parts box object exists in `assets/models/models.blend`: running `tools/export_gltf.py` headless exports it, and the committed `.glb` matches that export.
- AC22 (R11): The in-engine full-loop suite plays from Accept to being paid with mouse events only, with no keyboard events, and the final payment equals the value in `data/first_job.json`.
- AC23 (R11): In engine, each guard still shows its message from Core's refusal messages (`Refusals` in `src/Core`): power (working with the machine on), cover, screws, money (not enough to buy), hand back (the machine does not boot), tool held (a tool in hand when moving a card), and part held.
- AC23b (R11): In engine, the beep code the machine gives for the first job and the price of a card bought from stock equal the values in `data/first_job.json`.
- AC24 (R11): 0006's in-engine suites that used the second loose-card place now use the parts box and pass.
- AC25 (R11): `make check` exits 0.
- Untestable (R10): "in the bench's style", because style is a visual judgement; the product owner checks it by eye on the build PR.

## Policy concerns

None. The `sdlc-security-policy` skill was checked: the change handles no user data, credentials, network access or external dependencies. The model is made by us, so no sourced-asset record is needed.

## Out of scope

- Keyboard shortcuts: none are added (Esc stays the pause menu).
- Parts other than cards: the box is not tied to cards, but this change has only cards to put in it.
- Changes to money, prices, beep codes, the guard messages or `data/first_job.json`.
- The playtest export, which is 0007-early-export.

Decided by the product owner on 15 Dec 2026, while planning:

- The box's place and size are the plan's: beside and behind the rest card, in the screw tray's corner of the frame at the whole-bench view.
- No hover on the parts box with the screwdriver (R3, AC7) is confirmed.
