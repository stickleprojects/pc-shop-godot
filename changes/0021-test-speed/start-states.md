# Start states and the suites that still play there (0021, AC6)

Tests start close to what they check. Helpers in `tests/Game/Support/StartAt.cs` set the core state, let the views catch up and return, with
no mouse and no hold. A test that checks the way to a state (the screw hold, the drag of the cover, the card swap by the mouse) plays there
with the mouse helpers; the four mouse tests (AC5) and the first-job test do, and nothing else should.

## Start-state helpers

| Helper | State it starts at | Replaces (played with the mouse) |
|---|---|---|
| `StartAt.CoverOff(runner)` | every cover screw out and in the tray, the cover set aside in the background | `UndoCoverScrewsByHand`, `DragCoverOff` |
| `StartAt.CardSwapped(runner)` | cover off; the dead card binned, a bought working card (money paid) fitted and screwed; machine off | `UndoBracketScrew`, `BinTheSlotCard`, `FitBoughtCard`, `DoUpBracketScrew`, `SwapCard` |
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

Played to a state today, to be converted in M4 where the test does not check the way there:

- `CardRemovalTest`
- `DataFixtureTest`
- `GuardsTest`
- `HandBackTest`
- `HandViewTest`
- `InsidePartsTest`
- `PartsBoxTest`
- `PowerLightsTest`
- `StockTest`
- `ToolHoverTest`
- `PanelsFramesTest` (frame group; its picture needs the swap drawn)
