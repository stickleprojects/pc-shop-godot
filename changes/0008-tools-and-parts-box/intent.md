# Intent: Tools and the parts box: clearer tool handling and a box for removed parts

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M2
Adjustment: 0007-tools-and-parts-box

## Problem

Kieron's playtest of the first customer (0006) on 15 Dec 2026 found the loop playable in a few minutes, but four things made it harder than it should be:

1. **Putting the screwdriver down** means moving to the tool bar and clicking the Hand button, every time.
2. **Hover highlighting ignores the tool.** With the screwdriver selected, every part still lights up on hover: the card, the cover and the power switch. That suggests the screwdriver can do something to each of them, when it can't.
3. **The power switch does nothing with the screwdriver selected.** After screwing everything back together, Kieron clicked the switch with the screwdriver still selected. Nothing happened and no message said why, while the switch still lit up on hover. The switch acts only with the hand (`src/Game/PowerSwitch.cs` returns early when any tool is selected).
4. **Two cards on the bench are hard to tell apart.** The card taken out of the machine waits on the bench until it's binned or refitted. With the new card from stock beside it, the player can't easily see which is the new one.

## Proposed outcome

1. **Right-click puts the tool down.** With any tool selected, a right-click anywhere in the scene goes back to the hand, as the Hand button does. Esc stays the pause menu.
2. **Hover follows the tool.**
   - With the screwdriver selected, only what the screwdriver works on highlights and shows its label: the screws, and a screw hole a screw can go back into.
   - With the hand selected, only what the hand works on highlights: the cover, the cards, the power switch, the bin and the parts box. Screws don't, because they belong to the screwdriver.
   - Nothing lights up that the selected tool can't use.
3. **The power switch works with any tool.** Clicking it switches the machine on or off whether the hand or the screwdriver is selected. A technician presses a switch with a screwdriver in their hand. No click on the switch is ever ignored silently.
4. **A parts box.** An open box sits on the bench beside the screw tray, with the hover label "Parts box".
   - A part taken out of the machine can be dropped into it. It lies inside the box, where it can be seen, and can be dragged out again to refit it or to the bin.
   - It holds any number of parts. This change has only cards, but the box isn't tied to them.
   - It replaces the bench's second loose-card place, added during 0006's playtest. The bench keeps its one rest place, where a card bought from stock arrives. A removed part goes to the box, so the new card stands alone and is easy to see.
5. **What the player could do before still works.** The whole loop from 0006 still plays from Accept to being paid, with the mouse alone. Every guard still holds with its message: power, cover, screws, money and hand back.

## Affected users and systems

- **Players:** fewer clicks, hover that says what the tool can do, a switch that always answers, and a tidier bench.
- **Core (`src/Core`):** which parts each tool can act on (hover and actions follow one rule), the power switch's tool rule, and the parts box's contents. All tested in xUnit.
- **Godot layer (`src/Game`):** right-click handling, the hover filter in the outline and label code, the power switch, and the parts box node with drag in and out. Tested in engine with injected mouse events.
- **Assets:** a parts box model in `assets/models/models.blend`, exported to `.glb`, with a named attachment point for its place on the bench. The second loose-card place is removed.
- **Tests:** 0006's in-engine suites that use the second loose-card place change to use the box.

## Constraints

- **Mouse only:** every action stays playable with the mouse alone, and the right-click joins the left-click and drag. No keyboard shortcuts are needed.
- **0006's guards and data stay as they are:** the same money, prices, beep codes and messages, from `data/first_job.json`.
- **Coding standards (0005):** decisions in Core, lookups through the test helpers, `Wait.Until`, no magic numbers.
- **The retro look stays:** 640×480, the outline shader and hover labels. The box matches the bench's style and is our own model.
- **It comes before 0007-early-export,** so the playtest build has these fixes in it.

## Open questions

- **The box's exact place** beside the screw tray, and its size: big enough to show a card lying in it at a glance. The plan can propose them.
- **Hover on the box with the screwdriver:** nothing lights up, as for the other parts the screwdriver can't use. The spec can confirm that.
