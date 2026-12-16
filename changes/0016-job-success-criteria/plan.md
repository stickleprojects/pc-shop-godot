# Plan: Each job lists what counts as done, and hand back checks the list

Spec: ./spec.md (checked against 473a81a)

**Read first: descopes and risks**

- Descopes: none. No check by hand either.
- The ticket gets five lines taller. Its lines move closer together, so that it stays off the monitor's glass and the Hand back button stays off most of the case.
- `make test` is already over ADR 0001's 2-minute mark (about 5 minutes in game), and this adds roughly half a minute. Kieron, 16 Dec 2026: keep going.

## Amended after the playtest

Kieron played the first build on 16 Dec 2026, before the in-engine tests were written, and changed the design. The sections below describe the new design.

- **Crosses as well as ticks,** so that one press with nothing right shows that every check works.
- **The customer replies** with a random line for the kind of problem, instead of naming the first criterion not met. The crosses show what is missing.
- **"Card secure"** is a fifth criterion. In the playtest the card's bracket screw was forgotten, and nothing pointed at it.
- **Game logic is tested in Core only.** Kieron: "godot testing should be presenter and mouse/controller interface not game logic, game logic should be in c# only unless by exception". This change names no exception. Issue #86 covers the older tests.

Left for a change of its own: packing the PC in a box and sending it off for a report (Kieron's idea, the same day).

## Context

Today `Job.TryHandBack` asks one fixed question: has the machine booted since its last change? So the customer pays with the cover off and the screws in the tray, and a job can't ask for anything else. Kieron wants each job to list its own criteria, so that later jobs can ask for other things (replace a fan, install an operating system).

## Approach

**The criteria are data.** `data/first_job.json` gets a list. Each entry is an object, so a later change can add fields for optional criteria and points without touching the jobs already written (R9):

```json
"criteria": [
  { "check": "shows-picture", "words": "Shows a picture" },
  { "check": "boots-without-fault", "words": "Boots, no faults" },
  { "check": "card-secure", "words": "Card secure" },
  { "check": "cover-on", "words": "Cover back on" },
  { "check": "cover-screws-in", "words": "5 cover screws in" }
]
```

The words are Kieron's choice (16 Dec 2026). The data is refused when the list is missing or empty, or when an entry has an unknown check, a repeated check, blank words or an unknown field.

**The customer's replies are data too.** `notDoneReplies` has two groups, `notWorking` and `leftUndone`, with five replies each. The data is refused when a group is missing, empty or unknown, or when a reply is blank.

**Core decides.** New types in `src/Core`:

- `CriterionCheck`: the checks the game knows, with the id each has in the data and the kind of problem it is when not met.
- `SuccessCriterion`: a check and its words.
- `HandBackFacts`: what hand back looks at: picture seen, checks passed, card secure (a card, working or not, in the slot with its bracket screw done up), cover closed, screws in, and how many screws the case has. It is built from the `Machine` and a small `CaseClosure` value (cover closed, screws in, screw count).
- `HandBackProblem`: the two kinds. The picture, the boot and the card are "not working"; the cover and its screws are "left undone". "Not working" wins when both apply, whatever the list's order.
- `HandBackResult`: paid, no open job, or not done, with the kind of problem.
- `CriterionMark`: not checked, met or not met, for each line of the ticket.
- `ReplyPicker`: picks a random reply of the kind, never the same one twice running while there is another. `Shop.ReplyTo` uses it.

`Job` takes its list of criteria. `TryHandBack(facts, wallet)` judges every criterion afresh on each press, stores which were met (`MetAtLastCheck`, which `Marks` is made from), and pays only when all were. Nothing from an earlier press is used (R8). A new `HandBackChecked` event tells the ticket to redraw. `Job.Changed` isn't used for that, because the bench prepares the picker again on it, which a refused press doesn't need.

**Picture and boot are separate.** `PostResult` gets `ShowsPicture` beside `Boots`, and `Machine` gets `ShowedPictureSinceChange` beside `BootedSinceChange`. Both are set only by the power-on checks, cleared when the card or its screw changes, and kept when the power goes off (R4).

**The Godot layer shows and reports.** `TicketPanel` shows one line per criterion: its mark, drawn by `CriterionMarkView` (an empty box before any press, then a green tick or a red cross), and its words. `Bench` gives it a function returning the `CaseClosure` now, from `CoverState.IsClosed` and the same count of screws that locks the cover. A refused hand back shows the customer's reply on the message line. `Refusal.DoesNotBoot` goes, as nothing uses it any more.

**The ticket's layout.** A line holds its mark and at most 18 characters before the ticket reaches the monitor's glass at the start view. The gap between the ticket's lines goes from 4 px to 0, which makes room for the list. The list sits between the state and the Hand back button.

**Build or adopt:** nothing here replaces a library. A general rules engine would be far more than five yes-or-no checks need.

## Steps

1. **Picture and boot apart, in Core.** `src/Core/PostResult.cs`, `Machine.cs`, `tests/Core/MachineTests.cs`.
2. **The criteria in the data.** New `src/Core/CriterionCheck.cs`, `SuccessCriterion.cs` and `HandBackProblem.cs`; `ShopData.cs`; `ShopJson.cs` (a reader for a list of objects, with paths such as `criteria[1].check`); `data/first_job.json`; `docs/shop-data.md`. Add a valid list to every existing fixture in `tests/Core/Fixtures/shop/` and `tests/Game/Fixtures/`, so each invalid one still has a single fault. `valid_alt.json` and `alt_shop.json` get a different list (picture and boot only). New invalid fixtures, one for each refusal above.
3. **Hand back in Core.** New `HandBackFacts.cs`, `CaseClosure.cs`, `HandBackResult.cs`, `CriterionMark.cs` and `ReplyPicker.cs`; `Job.cs`, `Shop.cs`, `Refusal.cs`; `tests/Core/JobTests.cs`, `ShopTests.cs`, `ShopTextTests.cs`, new `HandBackFactsTests.cs` and `ReplyPickerTests.cs`.
4. **The ticket and the bench.** `src/Game/TicketPanel.cs`, new `CriterionMarkView.cs`, `Hud.cs`, `Bench.cs`, `MessageLine.cs`, `scenes/hud.tscn`.
5. **The in-engine tests.** New helpers in `tests/Game/Support/`: `CloseCase`, which puts the cover and screws back through state, as `TakeCoverOff` takes them off, and `CloseCaseByHand`, through the mouse, built from what `CoverTest`'s put-back test does. `PointOn` also keeps clear of the ticket, so a test never clicks Hand back by accident. Update `HandBackTest`, `GuardsTest`, `FullLoopTest`, `DataFixtureTest` and `TicketTest`, and add the new cases below. `Frames/PanelsFramesTest` gets the layout, mark and reply checks. `Frames/OutlinesTest` leaves out the parts of the case that lie under a panel, because the taller ticket covers a corner of it.
6. **README:** the first job's steps 2, 6 and 8, and *The first job is data*.

This is small enough for one build session, with a commit for each step. Steps 3 and 4 go in one commit, because the solution doesn't build between them.

## Verification

- **Definition of done:** Any code, UI, Data or schema

While building, run only the suites named here, with `--filter`. Run lint before the push, and the full `make check` once before the PR, through `heavy`, after asking Kieron.

| Criterion | Test | Expected |
|---|---|---|
| AC1 (R1) | `JobTests`: the shipped data and `valid_alt.json` list different criteria. The same machine, with its cover off, is refused by the first job and paid by the second | pass |
| AC2 (R1) | `ShopDataTests`: invalid fixtures for an unknown check, a missing list, an empty list, a repeated check, blank words and an unknown field. The error names the key or the check | pass |
| AC3 (R2) | `ShopDataTests`: the shipped list is exactly the five checks, in order | pass |
| AC4 (R2) | `JobTests`, on the shipped data: card fixed, booted, closed, five screws in. Paid, and the ticket is closed | pass |
| AC5 (R3) | `JobTests`: facts with a picture but failed checks. Picture met, boot not met | pass |
| AC6 (R3) | `JobTests`: a real `Machine` with the dead card, after its checks. Neither is met | pass |
| AC7 (R4) | `MachineTests` and `HandBackFactsTests`: both met after the checks pass, after the cover comes off and goes back, and with the power off or in a later start-up delay. Not met after the card or its screw changes, until the next checks | pass |
| AC8 (R4) | `JobTests`: data whose POST screen ends in "No system disk". After a good boot, the boot criterion is met | pass |
| AC9 (R5) | `TicketTest`: one line per criterion, with the data's words, before and after Accept. Also with `alt_shop.json`'s shorter list | pass |
| AC10 (R5) | `PanelsFramesTest`, at 640×480 at the start view, with empty boxes and with every line ticked: the ticket overlaps neither the toolbar nor the monitor's glass; every line is inside the ticket and the frame, not clipped, and passes the contrast and glyph-height checks | pass |
| AC11 (R6) | `JobTests`: cover off. Nothing paid, still accepted, the result is "left undone", and the cover is not met | pass |
| AC12 (R6) | `JobTests`: both kinds not met. The result is "not working", also when the list's order is changed; the money is unchanged. `ShopTests`: each kind gets a reply from its own group | pass |
| AC13 (R6) | `HandBackTest`, through the button: booted with the cover off is refused, with a "left undone" reply from the data shown and the money unchanged; then closed with five screws in, it is paid | pass |
| AC14 (R7) | `HandBackTest`: empty boxes on a new ticket, and still empty after the fix, the boot and closing the case | pass |
| AC15 (R7) | `HandBackTest`: after a refused press exactly the met lines are ticked and the others crossed, and they stay as they are when the machine then changes | pass |
| AC16 (R8) | `JobTests`: the card fixed and the case closed, not booted: refused, with the picture and boot not met and the rest met. Then boot, take one screw out, press again: picture and boot are met, the screws are not, and the result is "left undone" | pass |
| AC17 (R8) | `JobTests`: two presses with a change between. The second result equals a first press on the same facts | pass |
| AC18 (R9) | `ShopDataTests`: an entry must be an object (a bare word is refused), and an unknown field in one is refused. `JobTests`: an entry with only a check and words is required | pass |
| AC19 (R9) | `JobTests`: the money changes by exactly the pay when all are met, and not at all otherwise | pass |
| AC20 (R10) | `make coverage` and `make lint` | exit 0, Core at 90% lines and 80% branches |
| AC21 (R10) | `HandBackTest`: in the scene, taking the cover off, putting it back and taking out one screw each change the facts Core gets | pass |
| AC22 (R11) | `make test` and `make frames` | exit 0 |
| AC23 (R11) | `make validate`, and `docs/shop-data.md` and the README read against the game, clause by clause | exit 0, every clause described |
| AC24 (R11) | `FullLoopTest`: the whole job through the mouse, now with the cover and five screws put back, ends paid in under 5 minutes of game time | pass |
| AC25 (R7) | `PanelsFramesTest`: one press with nothing right crosses every line, and the crosses are really drawn (their colour is in the frame). `JobTests`: the same press meets no criterion | pass |
| AC26 (R2) | `JobTests`: a working card in the slot without its screw is not secure; with the screw done up and Hand back pressed again, it is | pass |
| AC27 (R8) | `FullLoopTest`, with the mouse: a press with the cover screws out, then one with all five in; the screws line goes from a cross to a tick | pass |
| AC28 (R6) | `ReplyPickerTests`: every reply comes up, and none twice running. `ShopDataTests`: an invalid fixture for a missing, an empty and an unknown group and for a blank reply; the error names the key | pass |
| AC29 (R6) | `PanelsFramesTest`, at 640×480: the longest reply is inside the frame and clear of the stock and the bin | pass |
| AC30 (R2) | `JobTests`: the dead card, screwed in, after its checks. The card is secure; the picture and the boot are not met | pass |
| AC31 (R2) | `JobTests`: the card pulled and the slot left empty. The card is not secure | pass |
| AC32 (R6) | `JobTests`: each of the five criteria fails alone. The picture, the boot and the card each give "not working"; the cover and the screws each give "left undone" | pass |
| Extra | `JobTests`: a refused press doesn't raise `Job.Changed`, so the bench doesn't prepare the picker again. `ShopTextTests`: the shipped words are at most 18 characters | pass |

## Risks

- **The ticket and the case.** At the start view the Hand back button ends close to the case's back left corner. The ticket already lies over the bench, and clicks pass through everything on it except its buttons.
- **Tests that hand back with the cover off.** Five suites do. The shared `CloseCase` keeps each change to one line, and `make test` finds any that were missed.
- **The screw count is in two places:** the words say 5, and the case model has five screw points. The check uses the model's number. An existing test fixes that number at 5 (`BenchPoints.ScrewsOnCase`).
- Architecture decision needed: should `make test` be sped up before more in-engine tests are added? (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI"). Decision: keep the current architecture for this change. The new tests set the case up through state where they can, and test speed stays its own change. Kieron, 16 Dec 2026. No other trigger is met.

## Descopes

None.
