# 0038 cables: why the tests missed what Kieron found

Written 21 Dec 2026, for Kieron. It looks at the code Kieron played (PR #239 at `0e891aa`, before the fixes `da3ecb5`..`b1d2119`). I read the spec, plan, build notes, playtest plan, the tests as they were at `0e891aa`, the PR's reviews, and the 28 saved pictures. I ran no tests and changed no code.

## The short answer

- **The tests took the easy path.** The mouse tests dropped a plug either over empty space or on a spot the helper had already checked was far from any connector. Kieron dropped plugs where a player drops them: on the board next to the cage, near the supply, on the other drive. Those spots were never tried.
- **One plug out at a time.** Every test pulled one plug, put it back, then went on to the next. No test had both drive-lead plugs out at once, so F9 could not appear.
- **We checked the route, not what is drawn.** The router's line was checked against the parts and passed. The game then drew each cable as 7 or 12 straight boxes that cut across the corners. Nothing checked the boxes.
- **Some tests asserted that the wrong thing was right.** One test checks that a dropped plug stays within about 5 cm of its own connector. That is the plug floating in the air (F11), written down as the expected result.
- **The pictures had no "you should see".** 28 pictures were saved and looked at. We reported two "doubts" (pale colours, plug looks almost in). We did not report shapes, a missing message, or floating plugs, because no line said what each picture should show.
- **No reviewer played the game.** The Claude review and the PO checked the paperwork. The verifier has not run yet. Nobody but Kieron used the mouse in a real window.

## What the tests actually checked (the claims, checked)

**`CableLevelMouseTest` (9 tests, at `0e891aa`)**

- Message text: checked for "wrong kind", "end is fixed", "Holding ..." clearing, and the "put down at the nearest clear spot" line in one test (the drive lead on a bare part). The power-on test checks only that *some* text is shown. The "nothing to plug it in to" line and a successful plug's silence are not checked.
- Where a dropped plug rests: never checked against a surface. Two checks only: a plugged plug is within 5 mm of its connector; a refused plug is within `LooseLift` + 2 cm of its own connector. The second one passes when the plug floats.
- **No test plays "let go, then look at how high the plug is".**
- Drops: `PullOutAndPutBack` always lets go at `BenchPoints.EmptyBench`, a corner of the screen over the bench. The bare-part helper `PointOnBarePart` scans the screen and **skips any spot where a connector of the plug's kind could be meant**. So it avoids, on purpose, exactly the spots of F5, F7, F8 and F10.
- Plugs out at once: one at a time, except P8 and P9 together. Never both drive-lead plugs together.
- Putting back: `ClickConnector` clicks the connector's centre on screen, trying up to 8 camera views until one shows it. A player uses one view and aims at what they see.

**The playthrough frame test (`CableLevelPlaythroughFramesTest`)**

- It plays Kieron's earlier steps and saves 28 pictures (`reports/frames/cablesplay_01..28`).
- It checks: the plug is in or out after each step, the "wrong kind" text, the "end is fixed" text, and the number of "not found" lines on the monitor.
- It does not check the message after a drop on a part, any rest height, any colour, or any shape.
- Pictures 12 and 14 (drive-lead plug let go on a part) show **no message line at all**. That is F7, visible in our own pictures. I cannot tell whether the message had already timed out at the fast test clock, or was never shown. Nobody asked, because nothing said a message should be there.

**`CableRoutingTest` and `CableFramesTest`**

- Routing: runs `CableCheck` on the route lines of the real first job and the stress machine. Clean. It does not look at the drawn boxes.
- Frames: each cable must add a minimum number of pixels. No check of colour or shape.

## Finding by finding

For each: **(a)** the level that should catch it, **(b)** the nearest test and why it missed, **(c)** whether the spec or plan named the behaviour.

**F1. Ribbons pale grey-blue, not off-white.**
(a) Picture with a written expectation, plus a core test on the colour data (added in `95626c0`).
(b) `CableFramesTest` pictures and playthrough pictures. Looked at; we even noted "P8 and the ribbons are pale grey-blue" (PR body, playtest plan A3). We filed it as a question about looks, not as a fault, because no expected colour was written anywhere.
(c) No. The spec says "readable at 640×480", nothing about colour.

**F2. Ribbons make impossible shapes at right-angle turns.**
(a) Core test of the drawn pieces against the route (now `CablePiecesTests`, `e545baf`).
(b) `CableCheck` tests and `CableRoutingTest` passed: they judge the route line, which was fine. The game drew a lead as 7 boxes and a ribbon as 12, evenly spaced, ignoring corners, and turned ribbons on their face. Nothing tested the drawing.
(c) Partly. AC7 says "every route free of sharp corners". It names the route, not what is drawn.

**F3. Ribbon slightly purple near the HDD bend.**
(a) Picture with a written expectation (close view).
(b) Nothing came near. The pictures are wide views at 640×480; the bend is a few pixels. Probably lighting on a box turned the wrong way (same cause as F2), but I have not confirmed it.
(c) No.

**F4. Floppy power lead goes through the HDD and the case.**
(a) Core test of the drawn pieces against the real parts' boxes.
(b) Same as F2: the route was clean, the drawn boxes cut the corner through the drive. `e545baf` says so.
(c) Yes for the route (R8, AC8: "no cable passes through a part"), but only tested on the route.

**F5. A held P9 dropped on the board by the HDD cage plugs into the top of the PSU, with no message.**
(a) In-engine mouse test that drops on that spot; core test of the connector pick with a surface in front (now `ConnectorPickTests`, `10f8032`).
(b) `PointOnBarePart` skips every spot where a connector could be meant, so it never dropped here. The pick searched 22 mm around the click's ray, *behind* the board as well. `b1d2119` fixes that. I could not confirm which outlet took the plug: a P9 should find the supply's P9 outlet already taken. It may have been a drive-lead plug (see F10).
(c) Partly. AC3 lists "a plug dropped on a part that is not a connector ... refused with a reason". Tested in core, but in engine only on spots chosen to be safe.

**F6 / F12. With P8 or P9 out the game beeps a graphics-card fault; another try with P9 out was fine.**
(a) Core (one lead out, card still fed) and a human playtest that says which card is fitted.
(b) `5723a25` adds a core test: one lead out, the card is still fed and shows a picture. It passes. But that test removes the first job's `dead-card` fault first (`CableTestData.Open`). The first job's own card is dead. **Most likely explanation:** in the beeping try the original dead card was still in; in the fine try the card had been swapped. I have not confirmed this; I did not run the game. If Kieron is sure the card was swapped both times, this is an open bug with an unknown cause.
(c) Yes for the rule (R5, AC5). No for "a lead out, with the job's own fault still there". The playtest plan did not mention the dead card at all.

**F7. A drive-lead plug dropped on a bare part gets no "put down" message and floats near the floppy connector.**
(a) In-engine mouse test that drops on spots a player picks, and checks the message and the rest height.
(b) `The_drive_lead_s_plugs_..._let_go_of_on_a_part_...` checks the "put down" text, and it passed. But it drops on the first spot the helper finds, chosen to be far from any connector. The code shows the message only when the plug was moved more than one grid cell (5 mm) from the click, or when no spot was found. In the second case the plug goes back beside its own connector, floating, while the message says "put down". Pictures 12 and 14 show no message.
(c) Not really. The spec does not say what happens when a plug is let go of. It came from Kieron's words in the session (build.md M3 notes).

**F8. The floppy plug could go into the HDD connector.**
(a) Core: which kinds fit (now `PluggingTests`, `80e04e2`).
(b) It was by design: both drive connectors and the supply outlets were all `drive-power`. No test was wrong. But the playtest plan row C4 said "drop it on the other drive's connector: refused (wrong kind)". **The playtest plan promised something the code did not do.** It was written without checking.
(c) The spec says "each plug fits only a connector of its own kind" and lists one `drive-power` kind. Kieron has now split them.

**F9. After pulling both drive plugs, only one goes back (HDD first loses the end plug).**
(a) In-engine mouse test: both plugs out, put back in each order.
(b) None. Every test had one drive plug out at a time. `80e04e2` says "both orders of putting the two drive plugs back pass already" in core, so the fault is in the game layer: which plug a click picks, where the loose plug was put, or F8 letting the wrong plug into the HDD. **Cause not established.**
(c) No. Spec and plan never name two plugs of one cable out at once. The playtest plan C5 does ("put the plugs back in either order"), with no test behind it.

**F10. A drive-lead plug could go into the supply's free outlet.**
(a) Core: a far end refused at an outlet that feeds a cable (now `PluggingTests`, `d9b6473` / `9e53f36`).
(b) None. No test dropped a plug on the supply. The bare-part helper skips spots near a matching connector, and the supply's spare outlet is one.
(c) No. Nobody thought of it.

**F11. Every let-go cable end floats in the air, not resting on a surface.**
(a) Spec first (what "let go" means), then core and in-engine checks of rest height.
(b) The P8/P9 test asserts the plug stays within `LooseLift` + 2 cm of its own connector. That is the floating, asserted as correct. The playtest plan B3 even flagged "it rests close to its block and may look almost plugged in". So we saw it, and asked about the look instead of the physics.
(c) No. Kieron said "let it drop somewhere safe". The engineer chose "hang 3 cm straight out of the connector". That choice was never listed as an assumption (review rule 10 asks for it) and never confirmed.

## Table

| Finding | Should have been caught by | Why missed | Category |
|---|---|---|---|
| F1 pale ribbons | picture with stated colour; core data test | seen, filed as a "look" doubt; no colour stated | picture without expectation |
| F2 impossible shapes | core test of drawn pieces | checked the route, not the drawing | model vs what is drawn |
| F3 purple bend | close-up picture with expectation | wide pictures, tiny area; nothing stated | picture without expectation |
| F4 lead through HDD | core test of drawn pieces on real boxes | checked the route, not the drawing | model vs what is drawn |
| F5 P9 into PSU top | mouse drop on board by cage; core pick test | helper skipped risky spots; pick looked behind surfaces | easy path in tests |
| F6/F12 beep with lead out | core (passes) + playtest naming the card | core test removes the job's dead card; likely not a bug; unconfirmed | scenario not in plan |
| F7 no message, floats | mouse drop on player spots, message + height | helper picked a safe spot; height never checked | easy path; nothing asserted |
| F8 floppy plug into HDD | core kind test | by design; playtest plan wrongly promised a refusal | unchecked claim |
| F9 one plug won't go back | mouse test with both plugs out | one plug out at a time; cause unknown | scenario never tested |
| F10 plug into PSU outlet | core refusal test | nobody imagined it; helper avoided it | scenario never thought of |
| F11 ends float | spec, then height checks | test asserted floating as correct; design choice not listed | wrong thing asserted |

## Root causes

A finding can sit under more than one.

1. **Tests chose safe spots and simple orders (5: F5, F7, F8, F9, F10).** `EmptyBench`, `PointOnBarePart` skipping connectors, one plug out at a time, 8 camera views to find a pixel that works. The tests proved the code can work, not that it works where a player clicks.
2. **We tested the data, not the picture the player sees (3: F2, F3, F4).** The route was right; the drawing was not. The drawing was in the Godot layer, which has no line coverage and was tested only for "has enough pixels".
3. **Pictures without expectations (4: F1, F3, F7, F11).** We saved 28 pictures and saw two problems, then wrote them up as questions. Nothing said what each picture must show, so a missing message (pictures 12, 14) and floating plugs passed.
4. **Unwritten decisions became tests (2: F8, F11).** "Same kind for both drives" and "hang beside the connector" were never confirmed by Kieron. The tests then guarded them. Review rule 10 asks for these under `## Assumptions` in the PR; the PR had no such section, and the review did not flag it.
5. **Scenarios missing from spec, plan and playtest plan (4: F6/F12, F9, F10, and C4's wrong promise in F8).** The playtest plan described what should happen but had no test behind most rows, and one row was wrong.
6. **No one played before hand-back (all 11).** "Dev tries and proves what they build" was agreed the same day. The playtest plan itself says "I have not played these in a real window".

## The reviews and the verifier

- **sdlc-verifier:** not run. The build is at M3; the verifier runs at the end of M5. Even if it had run, it checks the acceptance criteria, and the criteria named only F4 (as a route) and parts of F5. It would have caught little.
- **Claude review (re-review on `0e891aa`):** 4 findings, all paperwork (missing descopes, missing "To check by hand"). It says: "I did not run the tests or read all the code line by line." It did not ask for `## Assumptions`, which would have surfaced F8 and F11.
- **PO review (`19447c3`):** "reject: fixes needed", all on process (title, auto-merge, unfinished build). It says: "Not checked: the 8.8k-line code diff itself". No PO reviewed the test list for this round.
- **Per-fix check:** the PR body says "each fix was reverted in turn and its test failed". That is good, but it proves each test can fail on its own bug. It says nothing about the scenarios no test plays.

## Our own earlier claims

- "28 pictures" was true. "Nothing wrong" was not: we noted two doubts and missed the rest. At least one fault (F7, no message in pictures 12 and 14) and one design problem (F11) were visible in our own pictures.
- "Every plug of every cable pulled out and put back" (the test's name) was true, but only one plug at a time and only over empty space.
- The PR body said "a drive lead's plugs let go of anywhere go back in any order". The tests had let go only on chosen safe spots, one plug at a time. "Anywhere" and "any order" were not tested in engine.
- Playtest plan C4 promised a wrong-kind refusal the code did not have.

## Proposal

| # | Change | Cost | Would have caught |
|---|---|---|---|
| 1 | **Scenario matrix from the playtest plan.** Every row in the playtest plan gets a mouse test with literal steps: one camera view, click where the thing is drawn, drop on named spots (board by the cage, top of the supply, the other drive, a plug of the same lead), and several plugs out at once in every order. A row with no test is marked "not tested" in the plan. | 1–2 h per change to write; about 20–40 s more in-engine time, so a `tests/time_limits.json` entry; review rule 9 must allow it (these are mouse tests, not repeats of core rules) | F5, F7, F8, F9, F10 |
| 2 | **Assert what the player sees.** Every step checks the message line's exact text (or that it is empty), and every let-go plug is checked to rest on a surface: its lowest point within a few mm of the part or bench below it, and no cable piece inside a part. | about 1 h for two helpers | F7, F11 (once the spec says "rests"), F4 |
| 3 | **Mutation check per scenario, not only per fix.** For each scenario, break the rule it guards (let any kind fit, drop the surface limit, skip the second plug) and see the test fail. A scenario no break can fail is not a test. | 5–10 min per scenario, by hand or a small script | the safe-spot helper (root cause 1): removing the kind check would have failed no bare-part test |
| 4 | **Pictures only against written expectations.** Each saved picture has a one-line "you should see" beside it, plus close views of plugs and bends. A reviewer (an agent that reads images) marks each line pass or fail, and the PR lists the result. | about 30 min per change; light CPU | F1, F3, F7, F11, likely F2 and F4 in close views |
| 5 | **Real-game geometry fixture for the drawing.** Use the existing `first_job_layout.json` (real part boxes, since `0049e53`) to check the drawn pieces (`CablePieces`, now in core) against the parts and the case, not just the route. | about 1 h; core speed | F2, F4 |
| 6 | **"Play it yourself" before hand-back, with proof.** The developer session plays the playtest plan in a real window (`make play`, Kieron's OK, exclusive CPU), one screenshot per row, and writes pass/fail per row. Hand-back only with that table. | 15–30 min of exclusive CPU and a window each time; needs Kieron's OK | most of F1–F11; it is how Kieron found them |
| 7 | **Assumptions confirmed before tests guard them.** Anything the spec does not say (how a plug rests, which kinds match) goes in the PR's `## Assumptions` (rule 10) and to Kieron before tests are written for it. The Claude review flags a missing section. | 10 min per change | F8, F11 |

If only three are affordable: 1, 2 and 6. They cover every finding but F6/F12, which needs a playtest plan that says which card is fitted.

## What I could not establish

- **F6/F12:** the dead first-job card is the likely cause, not proven. The core test removes that fault, so it cannot tell us.
- **F9:** core says both orders work; the in-game cause is unknown.
- **F5:** which plug went into which supply outlet; P9's own outlet should have been taken.
- **F3:** whether the purple tint is lighting on a mis-turned box or something else.
- **F7 in pictures 12 and 14:** whether the message never showed or had timed out before the picture.
- Whether `CableLevelMouseTest` and the frame test were run on `0e891aa` itself: the PR body says they passed, but the pictures are from 16:46, before the last test commit (16:48).

## Questions for Kieron

1. When a plug is let go of, should it fall and rest on whatever is below it (the board, a drive, the case floor)? Then F11 can go into the spec and be tested.
2. In the tries where the game beeped with P8 or P9 out, had you already swapped the graphics card?
3. Do you accept the extra in-engine test time (about 20–40 s) and a real-window play by the developer before each hand-back (proposals 1 and 6)?
