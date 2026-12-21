# 0038 cables: playtest plan

For Kieron. Every step says what to do and what you should see. If what you see differs, note the step number and what happened. I have not played these in a real window: the tests and pictures were made by software rendering and scripts.

## Before you start

1. Cables only show when the hint level is below the threshold (5). The shipped level is 10, which means no cables. In `src/Game/data/cable_settings.json` set `"hintLevel": 1`. The working copy already has this edit, uncommitted, and the PR does not include it. Put it back to 10 afterwards.
2. Start the game: `make play JOB=src/Game/data/first_job.json` (needs the CPU lock; the session starts it for you when you say so).
3. Open the case (undo the screws, take the cover off) so you can see the board, drives and cables.

## A. What the machine shows at the start

| # | Do | You should see |
|---|---|---|
| A1 | Look inside the open case. | Five thin cables: the board's two power plugs (P8, P9), the drive power lead, and two ribbons (hard disk, floppy). |
| A2 | Hover each cable and each plug. | A hover label naming it. The cable tints orange. |
| A3 | Judge the colours. | Known doubt: P8 and the ribbons are pale grey-blue, close to the cage colour. Is each cable easy to tell from the case and from each other? |

## B. Power plugs P8 and P9

| # | Do | You should see |
|---|---|---|
| B1 | Click P9's plug (power off). | It comes out and is held. The message line says "Holding P9: click a connector...". |
| B2 | Click empty space or a part that is not a connector. | The plug is put down. "there is nothing to plug it in to" (empty) or "put down at the nearest clear spot" (on a part). The "Holding" line goes at once. |
| B3 | Look at the put-down plug. | Known doubt: it rests close to its block and may look almost plugged in. Can you tell it is out? |
| B4 | Pick P9 up again and click its own block. | It plugs in. The line clears. |
| B5 | Pull both P8 and P9 out, drop them. Then plug P8 into P9's block, and P9 into P8's block. | Each is refused with "that plug does not fit this connector", and the plug rests beside its own block, not beside the other. |
| B6 | Plug each into its own block, P8 first then P9, then the other way round. | Both go in in either order. Nothing crosses. No stale "Holding" line. |
| B7 | Pull a plug, then power the PC on. | With the power on a plug is not pulled (refused with a reason). |

## C. Drive power lead

| # | Do | You should see |
|---|---|---|
| C1 | Click the plug at the supply end of the lead. | It does not come out: "that end is fixed to the supply and does not come out". Same for P8 and P9's supply ends. |
| C2 | Pull the hard disk plug and the floppy plug of the lead. | Each comes out. The lead stays drawn from the supply. |
| C3 | Drop one on a bare part inside the case (for example the board). | "put down at the nearest clear spot". The plug rests inside the case, not on the monitor or through a part. |
| C4 | Drop it on the other drive's connector. | Refused with its reason (wrong kind). |
| C5 | Put the plugs back in either order. | Both go in. The lead is drawn without crossing a part. |
| C6 | Look at the motherboard hover tint when a plug is put down on it. | Known doubt: the tint can hide the put-down plug. Is the plug still findable? |

## D. Ribbons

| # | Do | You should see |
|---|---|---|
| D1 | Pull each end of each ribbon out and drop it. | The ribbon hangs from its other end. It is not drawn through a part. |
| D2 | Plug each end back. | It goes in. The ribbon is drawn again. |
| D3 | Pull both ribbons, power on, look at the monitor. | "Fixed disk 0 ... not found", "Floppy drive 0 ... not found", then "Video ... VGA found" and the prompt. |
| D4 | Plug both ribbons back and power on. | The drives are found and the machine boots as before. |

## E. Feel and anything else

| # | Question |
|---|---|
| E1 | Does the message line ever stay on after the plug is in or let go of? (It should clear at once.) |
| E2 | Can you always tell, at a glance, which plugs are in and which are out? |
| E3 | Does any cable pass through a part, hang in the air, vanish, or leave a plug beside its connector? |
| E4 | Is it easy to pick up the plug you mean (no mis-clicks on a neighbour)? |
| E5 | Anything that felt slow, odd or unfair. |

## Also check once, hint level 10

Set `"hintLevel": 10` and start the game. There should be no cables at all, a fitted part counts as connected, and the first job plays as before.

## What to send back

The step number and what you saw for anything that differs, and your answer to A3, B3, C6 and E2, which are looks rather than faults.
