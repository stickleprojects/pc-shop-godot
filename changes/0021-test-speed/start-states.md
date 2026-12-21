# Start states and the suites that still play there (0021, AC6)

Tests start close to what they check. Helpers in `tests/Game/Support/StartAt.cs` set the core state, let the views catch up and return, with
no mouse and no hold. A test that checks the way to a state (the screw hold, the drag of the cover, the card swap by the mouse) plays there
with the mouse helpers; the four mouse tests (AC5) and the first-job test do, and nothing else should.

## Start-state helpers

| Helper | State it starts at | Replaces (played with the mouse) |
|---|---|---|
| `StartAt.CoverOff(runner)` | every cover screw out and in the tray, the cover set aside in the background | `UndoCoverScrewsByHand`, `DragCoverOff` |
| `StartAt.CardSwapped(runner)` | cover off; the dead card binned, a bought working card (money paid) fitted and screwed; machine off | `UndoBracketScrew`, `BinTheSlotCard`, `FitBoughtCard`, `DoUpBracketScrew`, `SwapCard` |
| `StartAt.BracketScrewOut(runner)` | `CoverOff`, and the card's bracket screw out and in the tray | `UndoBracketScrew` |
| `StartAt.DeadCardBinned(runner)` | `BracketScrewOut`, and the dead card dropped on the bin, the slot empty | `BinTheSlotCard` |
| `StartAt.DeadCardInBox(runner)`, `StartAt.SlotCardToBox(runner)` | `BracketScrewOut`, and the slot's card put in the parts box | `DragSlotCardToBoxAndPutDown` |
| `StartAt.CardScrewOut(runner, connector)` | `CoverOff` (if the cover is still on), and the bracket screw of the card on that connector out and in the tray (0036) | `UndoBracketScrew` for any card |
| `StartAt.DriveScrewsOut(runner, place)` | `CoverOff` (if the cover is still on), and the screws of the cage, a drive or the disk in the cage at that place out and in the tray (0036) | undoing them with the screwdriver |
| `StartAt.PartsInBox(runner, places)` | `CoverOff` (if the cover is still on), then each part at the places undone (screws held out) and put in the parts box, in the order given (0036) | dragging each out and into the box |
| `StartAt.ControllerInBox(runner)` | `CardScrewOut` for the drive controller card, and the card put in the parts box (0036) | dragging it out and into the box |
| `StartAt.BoughtCardFitted(runner)`, `StartAt.FitBought(runner)` | the dead card binned, a bought working card (money paid) seated in the slot, its bracket screw still out | `FitBoughtCard` |
| `StartAt.BracketScrewIn(runner)` | the bracket screw done up again | `DoUpBracketScrew` |
| `StartAt.PoweredOn(runner)` | machine switched on and its start-up delay passed, the checks run, with whichever card is fitted | a click on the power switch and the wait for the checks |

`StartAtTest` checks each helper against the state a played-through test reaches.

## Suites that play to the state (allowed)

`tools/tests/start_states_test.sh` fails when a suite not named here calls one of the mouse helpers that play to a state (`UndoCoverScrewsByHand`,
`DragCoverOff`, `UndoBracketScrew`, `FitBoughtCard`, `DoUpBracketScrew`, `CloseCaseByHand`, `SwapCard`, `BinTheSlotCard`, `DragSlotCardToBox`,
`DragSlotCardToBoxAndPutDown`), and when a suite named here no longer calls any (so the list only gets shorter). Each suite below plays there
today; M4 moves a suite off this list by starting its tests at their state, except the first group.

The mouse tests and the way-there checks (kept, they check the way):

- `CardFitTest`: the card by the mouse (lift, fit, screw), one of the four mouse tests (AC5)
- `FanSoundTest`: the fan sound follows the power signs after the cover is dragged off; M4 reviews it

Still played to a state in M4 (each has a test that checks the way there, or a drag it is about; the rest of the suite starts at its state):

- `CardRemovalTest`
- `HandBackTest`
- `HandViewTest`
- `InsidePartsTest`
- `PartsBoxTest`
- `PanelsFramesTest` (frame group; its picture needs the swap drawn)
