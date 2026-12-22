# 0038 cables: playtest plan (click to remove, click to add)

For Kieron, and for the developer before every hand-back. Every row says what to do, what you should see (including the message line's exact text, or that it is empty) and gives a scenario name; each row has a mouse test of the same name in `tests/InEngine/Cables/`. A row with no test says "not tested". Amended 21 Dec 2026: a cable is connected or removed, never held (Kieron: "we dont need a new intent, we keep the cables the only bit we drop is the user's ability to manipulate them").

## Before you start

1. Cables only show when the career's hint level is below the threshold (5, in `cable_settings.json`). In `src/Game/data/career_settings.json` set `"hintLevel": 1` (never commit it).
2. `make play JOB=src/Game/data/first_job.json` (exclusive; ask first). That job has a seeded dead graphics card: with it, a normal boot beeps a graphics fault.
3. Turn the power off, take the cover off.
4. Choose the Cable tool on the toolbar (plug cursor). The rows below use it unless they say otherwise.

## A. What the machine shows

| # | Do | You should see | Message line |
|---|---|---|---|
| A1 | Look inside the open case. | Five cables: P8, P9, the drive power lead, the floppy ribbon, the hard disk ribbon, each plugged in at every end, none through a part or the case. Ribbons off-white; P8 red, P9 black, the lead yellow. | empty |
| A2 | Hover each cable. | A label naming it; that cable alone lights up, in its own shape (no other cable, screw or part). | empty (the name is the hover label) |
| A3 | Look at each bend and each end of both ribbons from above and from the side. | Each bends only across its thickness, with no flat turn on its face and no purple. At every plug the ribbon leaves flat along the header before it twists or turns. The runs are straight, with no stair-steps (curves come later). (`CableToolScenarioTest`, A3, shows only that both ribbons are drawn from above and from the side and the line is empty; the bends and ends are for the eye and `RibbonEndTest`.) | empty |

## B. Remove a cable

| # | Do | You should see | Message line |
|---|---|---|---|
| B0 | With the hand, then the screwdriver, click a cable. | Nothing happens to the cable. | empty |
| B1 | With the Cable tool, click P8 (power off). | P8 vanishes whole, supply end too. Its board block is empty and shows a mark. | empty |
| B2 | Click P9. Click the drive lead. Click each ribbon. | Each vanishes whole. Nothing is left hanging or floating. | empty |
| B3 | Power on, click a cable with the Cable tool. | The click is refused; the cable stays. | the power-must-be-off reason |
| B4 | Cable tool on a part, a screw, the cover. | No cable changes; the part, screw and cover are not affected by the tool. | empty |

## C. Add a cable

| # | Do | You should see | Message line |
|---|---|---|---|
| C1 | Click the empty P8 block. | P8 appears plugged in at both ends, routed round the parts. | empty |
| C2 | Click the empty P9 block. | P9 appears, plugged in at both ends. | empty |
| C3 | Click the empty hard disk power connector (Molex). | The drive lead appears, plugged in at every end (the hard disk's and the floppy's). | empty |
| C4 | Remove the drive lead, then click the empty floppy power connector (Berg). | The same drive lead appears at every end. | empty |
| C5 | Click an empty ribbon connector on a drive, then on the card. | The ribbon of that drive appears whole. | empty |
| C6 | Click an empty connector no cable belongs to (the supply's spare drive outlet). | Nothing changes. | "no cable goes here" |
| C7 | Click the board (not a connector) or empty space. | Nothing changes. | empty |
| C8 | Power on, click an empty connector. | Refused; nothing appears. | the power-must-be-off reason |

## D. What a missing cable does

| # | Do | You should see | Message line |
|---|---|---|---|
| D1 | Remove P8, power on. | Black monitor, no POST text, no beeps; the supply's fan still spins. | empty |
| D2 | Add P8, remove P9, power on. | The same: black, no text, no beeps, fan on. | empty |
| D3 | Both in, power on, first job with its seeded dead card. | The graphics fault beeps (the card, not the cable). | empty |
| D4 | Remove the hard disk's ribbon, then the floppy's, power on (job with a working card). | "Fixed disk 0 ... not found" / "Floppy drive 0 ... not found", then the picture; the machine starts. | empty |
| D5 | Remove the drive lead, power on. | Both drives not found; the machine starts. | empty |
| D7 | A job that starts with a cable missing (`machine.unplugged`): look, add the cable with the Cable tool, power on. | The cable is not drawn and its connectors show marks; the tool brings it back plugged in at every end; the machine then boots as normal. | empty |
| D6 | Add everything back, power on. | Normal boot. | empty |

## E. The connectors and kinds

| # | Do | You should see |
|---|---|---|
| E1 | Remove the drive lead; hover the empty hard disk power connector, then the floppy's. Hover other empty connectors and the supply's unused outlet. | A label by the pointer: "Hard disk: power", "Floppy drive: power", "Board: P8", "Spare drive power" and so on. With the hand, no label. |
| E2 | Clicking either brings back the one drive lead, never a second cable. | One lead, whole. |

## G. A part with a cable in it

| # | Do | You should see | Message line |
|---|---|---|---|
| G1 | With cables on and the cover off, try to take the hard disk (or the floppy drive, the drive cage with a cabled drive in it, the supply, the board, a card) out, with its cables in. | Refused; the part stays. Remove its cable with the Cable tool, then it comes out as before (screws first). | "unplug its cables first" |

Tested in core (`PluggingTests`, G1) with the exact text; the drive cage with a cabled disk in it is also played by mouse (`CableToolScenarioTest`, G1), the other parts are not.

## F. Feel

| # | Question |
|---|---|
| F1 | Can you always tell at a glance which connectors are empty? |
| F2 | Does any cable pass through a part, hang in the air or sit beside a connector? |
| F3 | Anything that felt slow, odd or unfair. |

Also check once at `"hintLevel": 10` (the shipped value): no cables at all, a fitted part counts as connected, the first job plays as before.

## What to send back

The row number and what you saw for any difference, and your answer to F1.
