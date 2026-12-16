# Plan: Each job lists what counts as done, and hand back checks the list

Spec: ./spec.md (checked against ecfea40)

**Read first: descopes and risks**

- Descopes: none. No check by hand either.
- The ticket gets four lines taller. Its lines move closer together, so that it stays off the monitor's glass and the Hand back button stays off most of the case.
- `make test` is already over ADR 0001's 2-minute mark (about 5 minutes in game), and this adds roughly half a minute. Kieron, 16 Dec 2026: keep going.

## Amended during the build

Kieron played the first build on 16 Dec 2026, before the in-engine tests were written, and changed three things. Where the rest of this plan differs, this section and the amended spec are right: that covers the four-entry list, the `[x]` marks, the `not done yet:` message and `HandBackResult`'s first unmet criterion in the Approach, and the rows for AC3, AC11 to AC13 and AC16.

- **Crosses as well as ticks.** Each line has a drawn mark (`CriterionMarkView`): an empty box before any press, then a green tick or a red cross. One press with nothing right shows that every check works. The marks replace `[x]` and `[ ]`, because `[x]` read as a cross.
- **The customer replies.** The message line no longer names the first criterion not met, because the crosses show what is missing. It shows a random reply from `notDoneReplies` in the data, which has two groups: `notWorking` and `leftUndone`. Each check has its kind (`HandBackProblem`), and "still doesn't work" wins when both apply. `ReplyPicker` never gives the same one twice running.
- **"Card secure"** is a fifth criterion (`card-secure`). In the playtest the card's bracket screw was forgotten, and nothing pointed at it.

Their tests are AC25 to AC29, and the changed AC3, AC11 to AC16, in the spec. They are in `JobTests`, `ShopDataTests`, `ReplyPickerTests`, `HandBackTest`, `FullLoopTest` and `PanelsFramesTest`.

**Game logic is tested in Core only** (Kieron, 16 Dec 2026): Godot tests cover what is shown and the mouse, unless an exception is named. So AC16 and AC26 are tested in `JobTests`, not in the engine, and so is the check that a refused press doesn't raise `Job.Changed`. In the engine, `HandBackTest` keeps the button, the reply, the marks and what the bench tells Core, and `FullLoopTest` plays the whole job with the mouse, including the screws line going from a cross to a tick (AC27). `PanelsFramesTest` checks that the ticks and crosses are really drawn.

Left for a change of its own: packing the PC in a box and sending it off for a report (Kieron's idea, the same day).

## Context

Today `Job.TryHandBack` asks one fixed question: has the machine booted since its last change? So the customer pays with the cover off and the screws in the tray, and a job can't ask for anything else. Kieron wants each job to list its own criteria, so that later jobs can ask for other things (replace a fan, install an operating system).

## Approach

**The criteria are data.** `data/first_job.json` gets a list. Each entry is an object, so a later change can add fields for optional criteria and points without touching the jobs already written (R9):

```json
"criteria": [
  { "check": "shows-picture", "words": "Shows a picture" },
  { "check": "boots-without-fault", "words": "Boots, no faults" },
  { "check": "cover-on", "words": "Cover back on" },
  { "check": "cover-screws-in", "words": "5 cover screws in" }
]
```

The words are Kieron's choice (16 Dec 2026). The data is refused when the list is missing or empty, or when an entry has an unknown check, a repeated check, blank words or an unknown field.

**Core decides.** Four new types in `src/Core`:

- `CriterionCheck`: the checks the game knows, with the id each has in the data.
- `SuccessCriterion`: a check and its words.
- `HandBackFacts`: what hand back looks at: picture seen, checks passed, cover closed, screws in, and how many screws the case has. It is built from the `Machine` and a small `CaseClosure` value (cover closed, screws in, screw count).
- `HandBackResult`: paid, no open job, or the first criterion not met.

`Job` takes its list of criteria. `TryHandBack(facts, wallet)` judges every criterion afresh on each press, stores which were met (`MetAtLastCheck`), and pays only when all were. Nothing from an earlier press is used (R8). A new `HandBackChecked` event tells the ticket to redraw. `Job.Changed` isn't used for that, because the bench prepares the picker again on it, which a refused press doesn't need.

**Picture and boot are separate.** `PostResult` gets `ShowsPicture` beside `Boots`, and `Machine` gets `ShowedPictureSinceChange` beside `BootedSinceChange`. Both are set only by the power-on checks, cleared when the card or its screw changes, and kept when the power goes off (R4).

**The Godot layer shows and reports.** `TicketPanel` draws one label per criterion, `[ ] words` or `[x] words`, from `ShopText`. `Bench` gives it a function returning the `CaseClosure` now, from `CoverState.IsClosed` and the same count of screws that locks the cover. A refused hand back says `not done yet: <words>`, so the message always matches a line on the ticket. `Refusal.DoesNotBoot` goes, as nothing uses it any more.

**The ticket's layout.** A line holds `[x] ` and at most 18 characters before the ticket reaches the monitor's glass at the start view. The gap between the ticket's lines goes from 4 px to 0, so the ticket ends at about y = 190 instead of 225. The list sits between the state and the Hand back button.

**Build or adopt:** nothing here replaces a library. A general rules engine would be far more than four yes-or-no checks need.

## Steps

1. **Picture and boot apart, in Core.** `src/Core/PostResult.cs`, `Machine.cs`, `tests/Core/MachineTests.cs`.
2. **The criteria in the data.** New `src/Core/CriterionCheck.cs` and `SuccessCriterion.cs`; `ShopData.cs`; `ShopJson.cs` (a reader for a list of objects, with paths such as `criteria[1].check`); `data/first_job.json`; `docs/shop-data.md`. Add a valid list to every existing fixture in `tests/Core/Fixtures/shop/` and `tests/Game/Fixtures/`, so each invalid one still has a single fault. `valid_alt.json` and `alt_shop.json` get a different list (picture and boot only). New invalid fixtures, one for each refusal above.
3. **Hand back in Core.** New `HandBackFacts.cs`, `CaseClosure.cs` and `HandBackResult.cs`; `Job.cs`, `Shop.cs`, `ShopText.cs` (criterion line, refusal line), `Refusal.cs`; `tests/Core/JobTests.cs`, `RefusalTests.cs`, `ShopTextTests.cs`, new `HandBackFactsTests.cs`.
4. **The ticket and the bench.** `src/Game/TicketPanel.cs`, `Hud.cs`, `Bench.cs`, `MessageLine.cs`, `scenes/hud.tscn`.
5. **The in-engine tests.** New helpers in `tests/Game/Support/`: `CloseCase`, which puts the cover and screws back through state, as `TakeCoverOff` takes them off, and `CloseCaseByHand`, through the mouse, built from what `CoverTest`'s put-back test does. `PointOn` also keeps clear of the ticket, so a test never clicks Hand back by accident. Update `HandBackTest`, `GuardsTest`, `FullLoopTest`, `DataFixtureTest` and `TicketTest`, and add the new cases below. `Frames/PanelsFramesTest` gets the layout check.
6. **README:** the first job's steps 2 and 8, and *The first job is data*.

This is small enough for one build session, with a commit for each step. Steps 3 and 4 go in one commit, because the solution doesn't build between them.

## Verification

- **Definition of done:** Any code, UI, Data or schema

While building, run only the suites named here, with `--filter`. Run lint before the push, and the full `make check` once before the PR, through `heavy`, after asking Kieron.

| Criterion | Test | Expected |
|---|---|---|
| AC1 (R1) | `JobTests`: the shipped data and `valid_alt.json` list different criteria. The same machine, with its cover off, is refused by the first job and paid by the second | pass |
| AC2 (R1) | `ShopDataTests`: invalid fixtures for an unknown check, a missing list, an empty list, a repeated check, blank words and an unknown field. The error names the key or the check | pass |
| AC3 (R2) | `ShopDataTests`: the shipped list is exactly the four checks, in order | pass |
| AC4 (R2) | `JobTests`, on the shipped data: card fixed, booted, closed, five screws in. Paid, and the ticket is closed | pass |
| AC5 (R3) | `JobTests`: facts with a picture but failed checks. Picture met, boot not met | pass |
| AC6 (R3) | `JobTests`: a real `Machine` with the dead card, after its checks. Neither is met | pass |
| AC7 (R4) | `MachineTests` and `HandBackFactsTests`: both met after the checks pass, after the cover comes off and goes back, and with the power off or in a later start-up delay. Not met after the card or its screw changes, until the next checks | pass |
| AC8 (R4) | `JobTests`: data whose POST screen ends in "No system disk". After a good boot, the boot criterion is met | pass |
| AC9 (R5) | `TicketTest`: one line per criterion, with the data's words, before and after Accept. Also with `alt_shop.json`'s shorter list | pass |
| AC10 (R5) | `PanelsFramesTest`, at 640×480 at the start view, with no ticks and with all ticks: the ticket overlaps neither the toolbar nor the monitor's glass; every line is inside the ticket and the frame, not clipped, and passes the contrast and glyph-height checks | pass |
| AC11 (R6) | `JobTests`: cover off. Nothing paid, still accepted, the message has the cover's words | pass |
| AC12 (R6) | `JobTests`: several not met. The message has the first in list order, also when the list's order is changed; the money is unchanged | pass |
| AC13 (R6) | `HandBackTest`, through the button: booted with the cover off is refused, with the message shown and the money unchanged; then closed with five screws in, it is paid | pass |
| AC14 (R7) | `HandBackTest`: no ticks on a new ticket, and still none after the fix, the boot and closing the case | pass |
| AC15 (R7) | `HandBackTest`: after a refused press exactly the met lines are ticked, and they stay as they are when the machine then changes | pass |
| AC16 (R8) | `HandBackTest`: the card fixed, closed, not booted: refused, with the cover and screws ticked. Then boot, take one screw out, press again: picture and boot gain their ticks, the screws line loses its tick, and the message has its words | pass |
| AC17 (R8) | `JobTests`: two presses with a change between. The second result equals a first press on the same facts | pass |
| AC18 (R9) | `ShopDataTests`: an entry must be an object (a bare word is refused), and an unknown field in one is refused. `JobTests`: an entry with only a check and words is required | pass |
| AC19 (R9) | `JobTests`: the money changes by exactly the pay when all are met, and not at all otherwise | pass |
| AC20 (R10) | `make coverage` and `make lint` | exit 0, Core at 90% lines and 80% branches |
| AC21 (R10) | `HandBackTest`: in the scene, taking the cover off, putting it back and taking out one screw each change the facts Core gets | pass |
| AC22 (R11) | `make test` and `make frames` | exit 0 |
| AC23 (R11) | `make validate`, and `docs/shop-data.md` and the README read against the game, clause by clause | exit 0, every clause described |
| AC24 (R11) | `FullLoopTest`: the whole job through the mouse, now with the cover and five screws put back, ends paid in under 5 minutes of game time | pass |
| Extra | `HandBackTest`: a refused press doesn't prepare the picker again, so it causes no hitch. `ShopTextTests`: the shipped words are at most 18 characters | pass |

## Risks

- **The ticket and the case.** At the start view the Hand back button ends close to the case's back left corner. The ticket already lies over the bench, and clicks pass through everything on it except its buttons.
- **Tests that hand back with the cover off.** Five suites do. The shared `CloseCase` keeps each change to one line, and `make test` finds any that were missed.
- **The screw count is in two places:** the words say 5, and the case model has five screw points. The check uses the model's number. An existing test fixes that number at 5 (`BenchPoints.ScrewsOnCase`).
- Architecture decision needed: should `make test` be sped up before more in-engine tests are added? (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI"). Decision: keep the current architecture for this change. The new tests set the case up through state where they can, and test speed stays its own change. Kieron, 16 Dec 2026. No other trigger is met.

## Descopes

None.
