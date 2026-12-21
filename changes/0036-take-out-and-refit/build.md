# Build: take parts out and refit them

- **Change:** `changes/0036-take-out-and-refit/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0036-take-out-and-refit`
- **Built against:** `origin/main` at `1fd5d8c` (2026-12-21)
- **Coverage:** `make coverage`; Domain, Core, Controller, Presentation and tools: 90% lines, 80% branches each. Game code has no line coverage (change 0001 descope).
- **First demo:** after M1: the drive controller card and the graphics card come out with the screwdriver, show in the bin, and go back.
- **Locked tests:** none
- **Status:** PR open (#235)
- **Approved:** Kieron, 2026-12-21 ("approved, do it")

## Questions before approval

None.

## Milestones

### M1. Drive controller card out and back, general mechanism (MVP)

- **Status:** done (2026-12-21)
- **Goal:** `UnitId`, `Place`, chassis take-out/fit and `PartCarry` work for the controller card and graphics card, with the bin and hand back.
- **Plan steps:** 1 to 5 (incl. 4a)
- **Acceptance criteria:** AC1, AC2, AC3, AC4 (cards), AC5, AC7 (cards), AC10 (cards), AC12 (card), AC13 (card), AC14, AC16; AC15 checked
- **Demo:** take the controller and graphics cards out with the screwdriver, see them in the bin, put them back.
- **Done when:**
  - `make lint` and `make coverage`
  - the filtered core and in-engine suites for the M1 rows of the plan's Verification table (list approved by a `po` agent), through `~/.local/bin/heavy`
- **Notes:** Done (plan steps 1 to 4a): `UnitId`/`UnitIds`, `Place`, `Chassis.TakeOut/Fit/PlaceOf`, `PartCarry`, `PartsBox` by id, bracket screw per card in `Shop`, `Chassis.CardsHeld` for the hand back, `post.controllerLine`, `PartShape`, `PartName`; docs updated. PO-approved runs: Core xUnit with coverage 1521 passed (Domain 100%, Total 98.84% lines, 96.07% branches), PartBench 92 passed, MachineCheck 15 passed, `make lint`, `make check-machines`, `make validate` clean. Not done (step 5, game): the controller card has no `screw.bracket` point in its model (`dc16/build.py`, needs Blender and `make models-check`), so the bench draws no screw for it (`BenchProps.BracketScrewViews = 1`); `CardView`, `PartsBoxView`, the carried and box models and `PartPicker` know only the graphics card's model; the bin list panel (rows, `BinList`) is in M3 (item 11); 
  Game half (step 5, 2026-12-21): `dc16` has `screw.bracket` (`models-check` of its folder ok); `MachineAssembly.Cards/CaseSlots`, per-card screw views and carried models in `Bench`, `CardView` and `PartsBoxView` for any card model; drive-bay drop refused with the reason. New `TakeOutRefitTest` (7) covers AC3, AC4, AC5, AC7, AC10 for both cards. PO-approved in-engine run (16 suites, 168 tests): 3 failures fixed (a test still expected the fixed stock card id, `BoxCardPoint` looked for the graphics card's body only, the controller left `DressingParts` because it is a card now), then the 3 suites touched re-run: 32 passed; `make lint`, `start_states_test.sh`, `make validate` clean. No core change in this unit; the earlier coverage run stands. Left to CI: frames, audio, test-job, the other in-engine suites.

### M2. Drives and the cage

- **Status:** done (2026-12-21)
- **Goal:** hard disk, floppy drive and cage out and back, screws from data, a disk travels with its cage, turn kept on drop.
- **Plan steps:** 6 to 8
- **Acceptance criteria:** AC4, AC5, AC6, AC7, AC8, AC9, AC10, AC12, AC13 (drives, cage)
- **Demo:** take out the cage with its disk, or the disk first; turn a part in hand; refit.
- **Done when:**
  - `make lint` and `make coverage`
  - filtered core and in-engine suites for the M2 rows (PO-approved list)
- **Notes:** Cage, hard disk and floppy are `IPart`s with unit ids; `Chassis` owns drive bays (`DriveBay`) and the screws by place (`AddScrews`, `ScrewsOf`, `PartsHeld`); `DriveCage` owns which drive is in which of its slots, so a disk travels with its cage and a cage is never blocked by its disk; a missing drive drops its start-up line (`PostScript.LineOwners`); the hand back judges `Chassis.PartsHeld`. Part data key `screws` (docs updated). Models: `screw.fix.NN` (cage, floppy), `screw.disk.NN` (on the cage lip), `hand.view` on cage, floppy and disk; `.glb` regenerated, `models_check` of the three folders ok. Game: `CardView`, `PartsBoxView`, `Bench`, `MachineAssembly` handle any seated part; `PartTurns` keeps the hand-view turn per unit. New `DriveTakeOutTests` (core) and `DriveRefitTest` (5, in engine). PO-approved runs: Core with coverage 1541 passed (Core 98.69% lines, 95.98% branches; every library over 90/80); in-engine 18 suites, 177 tests: 5 failures fixed (two test counts that now include the fixing screws, a box drag helper that looked for the graphics card, the mesh-sharing check that now skips screw props), then the 3 suites touched re-run: 26 passed, `DriveRefitTest` 5 passed; `make lint`, `start_states_test.sh`, `make check-machines`, `make validate` clean. `engine_speed` limit 10 s to 12 s (profiled, see the session log). AC8: the kept turn is applied to the part's model in its slot (`CardView.Turned`, refreshed when the hand view closes); `DriveRefitTest` turn test checks the node's orientation. Left to CI: frames, audio, test-job, the other in-engine suites.

### M3. Power supply, motherboard, case, rebuild from the bin

- **Status:** done (2026-12-21; core half efed938 and afcc308, game half part A 2bba00d to c5da0df, part B a791334 to 8a07349)
- **Goal:** supply, board and case come out; the bin list panel; a whole machine rebuilt from an empty desk; a job can start taken apart.
- **Plan steps:** 9 to 11
- **Acceptance criteria:** AC4, AC5, AC6, AC7, AC10, AC11, AC12, AC13, AC17, AC18, AC19, AC22
- **Demo:** strip a machine to the bin and rebuild it, with reasons shown for refused drops.
- **Done when:**
  - `make lint` and `make coverage`
  - filtered core and in-engine suites for the M3 rows (PO-approved list)
  - `make models-check` if any `.glb` or `build.py` changes
- **Notes:** if this grows, split items 10 and 11 into their own change (plan, Risks).
  Core half done (plan items 9, 10 and the BinList part of 11): `PowerSupply`, `Motherboard`, `Chassis` are `IPart`s; `Chassis.SupplyPlace/BoardPlace/DeskPlace`, `IsOnDesk`, `AddInTheWay` (part data `inTheWay`), supply 4 and board 6 screws (part data), refusals `InTheWay`, `StaysOnParent`, `NoCase`; CPU/memory/fan refused; `PartsBox.WasIn`; `machine.startsApart` + `Shop.TakeApart`; `BinList` rows; `MachineTree` (the chassis read as a tree for the machine check, AC19). New `RebuildTests` (16). PO-approved runs: `make coverage` green (Core 98.72/95.63, Presentation 97.05/90.41, every library over 90/80), `make lint`, `check-machines`, `validate`; in-engine 21 suites, 186 passed (no failures). `engine_speed` limit 12 to 20 s (measured 12.2 to 13.8 s under coverage, 23 screws a play instead of 13; the PR must give CI's time). Supply and board screws are added by `Shop`, not in the plan the game draws from, so the bench draws none of them yet.
  Not done (game half, plan item 11): the supply, board and case are not pickable (models have no `screw.fix` or `hand.view` points; the case needs a carried model and the machine view must hide and redraw with the case, board and supply), no bin list panel, no mouse take from the list, cards drawn in any ISA connector (M1 deviation 4), the in-engine tests of AC4, AC10, AC17 and AC18 for these parts. Recommended: its own change.

  Game half part A (2026-12-21): `screw.fix.NN` (supply 4, board 6) and `hand.view` (supply, board, case) in the three `build.py`, `.glb` regenerated, `build_parts.sh --check` of the three folders ok. `MachineAssembly.FixedParts` (supply, board) and `OnDesk` (the case, place `DeskPlace`, node the whole case model); `Bench` draws the supply's and board's screws like the drives' (`FixingScrewCount` now 16, the tray counts them), makes a carried model for each, and passes them to `CardView`, which shows each from `Chassis.PartAt(place)` (a part out is hidden with all under it, drawn again when it is back); the cage's disk is drawn only for a cage (it used to be drawn in any part with a slot). `PartsBoxView` draws a part wider or deeper than the box shrunk to 90% of the floor (board, case). Case and board lift with a longer pull (`CardLift.LargePartThreshold`, 4 times the wobble) and do not take the press from the camera's turn (a left-drag on them also orbits), only on plain case or board (not the cover, a screw, the switch); a refused pull goes back to turning. `HandView` ignores a click on the fitted case (it would say "must come out first" on every wall). New `HeavyPartsRefitTest` (8 tests, in engine), `StartAt.PartsInBox`, `CardHelpers.DragBoxPartTo`/`largePart`. Docs: README, `docs/pc-architecture.md`, `docs/model-data.md`, `start-states.md`.
  PO-approved runs: CardLiftTests (core, 4), in-engine 23 suites, 222 tests (first run 3 failures fixed: the board's model search found the cards' scorch, `PartsInBox` did not wait for all screws to land; re-run all 222 passed), `make test-job` (25.6 s), `start_states_test.sh`, `make lint`, `make validate`. Left to CI: frames, audio, engine_speed, the rest; the full `make check` once before the PR.
  Game half part B (2026-12-21): `BinListPanel` (hud.tscn, `Hud.BinList`, left under the ticket, hidden while the bin is empty) draws `BinList`'s rows (one button per part, a label for the loose screws), only when the rows differ from those shown (`Rebuilds`); `HandView.TakeFromBin` takes a clicked row's part into the hand view (the same `Take` as a click on its model in the box); the drop is the existing `PartCarry`. `CardView` draws a card in any ISA connector (`MachineAssembly.IsaPoints`; the model for a connector is made the first time a card stands in it, `NearestSlot` takes every connector for a card): M1 deviation 4 is closed. The board's and supply's carried and box models draw the processor, memory and fan that stay on them (`BenchProps.StayingPart`). `dc16` gets `hand.view` and `label.close` (it had none, so a controller card could not come up in the hand view; `.glb` regenerated, `build_parts.sh` of its folder ok). Core fix: `Chassis.TakeOutCard` asked for the bracket screw of a connector the machine had no card in (ArgumentException for a card moved to another connector); a card there is held by nothing (`TakeOutTests`, new test). New suites `BinListTest` (3) and `RebuildFromBinTest` (4, AC18 right connector, wrong kind, taken slot; AC22 `apart_job.json` rebuilt by mouse part by part, then powered on: 4.7 s for the 7 tests at `TestClock.Fast`; the rebuild plays through to a state because AC22 asks for the rebuild in the mouse flow, and it is not in `kept_at_normal_clock.txt`). Test helpers: `PointOn` keeps clear of the list panel; two M1 drops aim at the connector in the view they drag in (the old target was worked out before the camera moved and only worked because no other connector was a candidate). PO-approved runs: core TakeOut/Rebuild 56 passed; in-engine 17 suites, 172 passed (first runs: 3 fixes: the list panel covered the box and the case, the fixture needs `faults: []`, list rows freed at once to leave no orphans); PartBench 92 passed (headless); `make lint`, `make validate`, `start_states_test.sh`, `make coverage` clean. Left to CI: frames, audio, test-job, engine_speed; the full `make check` once before the PR. No time-limit entry (limits are per target): the PR reports CI's `make test` time.

### M4. Hints and the career setting; finish

- **Status:** done (2026-12-21; c463a84 and fixes b16bf11, frames limit; make check, make models-check, make fps green; coverage Core 98.7% lines, 95.6% branches)
- **Goal:** `CareerSettings`, `Hints` at levels 1 to 10, highlight, sort, grey and filter in the bin; docs; verifier; PR.
- **Plan steps:** 12, 13
- **Acceptance criteria:** AC20, AC21; AC15 (`make test-job`, `make fps` with Kieron's OK for the window)
- **Demo:** set the hint level and see highlights and greyed rows change.
- **Done when:**
  - `make lint` and `make coverage`
  - filtered suites for the M4 rows, one full `make check` if the PO agrees, then the `sdlc-verifier` and the PR
- **Notes:** README, `docs/pc-architecture.md`, `docs/shop-data.md`, `docs/model-data.md` updated at the end of every milestone.
  Repair (2026-12-21): a refused drop keeps the part in the hand (`PartCarry.Drop` returns `CarryPlace.Hand` and leaves `Carried` set; `FromPlace` and the put-back are gone); `CardView` keeps the part following the pointer and the next click drops it again. Core tests changed (`PartCarryTests`, `TakeOutTests`, `RebuildTests`, one new test), engine tests adapted (`CardFitTest`, `TakeOutRefitTest`, `RebuildFromBinTest`).
  M4 (2026-12-21): `CareerSettings` (`src/Core/Config`, `System.Text.Json`, `hintLevel` 1 to 10, default 10, refused naming the key, round-trip), `data/career_settings.json`, `ShopLoader.LoadCareerSettings` (project setting `pc_shop/career/settings_path` for tests); `Chassis.Places()`; `Hints` presenter (lowest levels: sort and grey 4, light slots 6, filter 8, my choice, README says them; level 1 gives none; `ShowsRefusal` true at every level). Game: `Outlines.SetSlots` and a world-box loop in `outline.gdshader` (the existing pass, no new geometry), `SlotHints` node (lights the carried part's fitting slots, finds the empty slot under the pointer), `BinListPanel` draws `Hints.Rows` (sorted, greyed by dimming, filtered; drawn again only when the hinted rows differ; also on `Chassis.PartsChanged`), `CardView.SlotPoints`. Docs: README, `docs/pc-architecture.md`, `docs/shop-data.md`, `src/Core/Config/README.md`. New: `CareerSettingsTests` (core), `HintsTests` (core, 15), `HintsTest` (engine, 4), `SlotHintsFramesTest` (frame, lit and unlit pictures in `reports/frames/`, looked at by eye: yellow edges at the empty connectors). Fixes found by the frame run (left to CI by M3): the bin's list shows again after a screw is out, so `UnchangedLookFramesTest` and `LidOffFramesTest` hide the job panels after the screws are out (`HideJobPanels` hides the list too). PO-approved runs: `make lint`, `make coverage` (1595 core tests; Core 98.69% lines, 95.56% branches; every library over 90/80), engine 12 suites filtered (first run 3 failures: a CardFit test expected the old go-back, a lit-box search used the unlabelled model's meshes, a UnitId list compare; fixed, HintsTest and CardFitTest re-run 8 passed), `make frames` (82 passed after the two frame fixes), `make validate`, `make check-machines`. Not run: audio, test-job, engine_speed, the full `make check`, `make fps` (the orchestrator, AC15).
  Detail: the milestone looks finished: AC20 and AC21 have core tests (hint matrix, settings) and engine tests (highlight, sort, grey, filter, level 1, refusal at level 1). Hover filter picks the empty slot whose point is within 18 px of the pointer and holds the last one while the pointer is over a panel.

## Deviations from the plan

- One PR for the whole build, not one per milestone (the pipeline's rule and Kieron's brief). Engineer decides: yes.
- `Machine.BracketScrews` is removed; the chassis answers `Chassis.BracketScrewCount` (one per card the machine came with), so there is one record of the screws. Engineer decides: no.
- `Card.WorkingVga` and `Card.DeadVga` keep their fixed ids (-1 and -2) for the tests that name them; a shop's own cards get ids from its `UnitIds`. Engineer decides: no.
- `TestMachines.NewUnit()` gives test machines their ids, so core tests need no id by hand. Engineer decides: no.
- A card is drawn back only in a connector that has a model of that card from the start of the job; a card let go near any other ISA connector goes to the box. Closed in M3 part B: a card is drawn in any connector. Engineer decides: no.
- AC8's second clause ("the part's turn is kept when it is dropped back into its slot") becomes "kept while carried or in the box": a part in a slot is drawn as the slot draws it. Kieron, 21 Dec playtest: "dropping the graphics card onto the isa slot results in the card landing perpendicular to the isa slots and being embedded halfway into the psu". Engineer decides: no.
- The `card-secure` check id is kept but now judges everything held by screws (cards, cage, drives); the shipped words are "Parts secure". This avoids a sixth criterion on the ticket. Engineer decides: no.
- Disk screws are drawn on the cage model's lip (`screw.disk.NN`); the cage's and floppy's own are `screw.fix.NN`. Engineer decides: no.
- `PartShape` does not store a cage's `Fits` (a constant is used). Engineer decides: no.

- Board and case lift with a pull of four times the click wobble, not the card's one wobble, and a plain press on them is not taken from the camera: a left-drag on them also turns the case, and an ordinary pull would lift them whenever the view is tilted. A product choice for Kieron to confirm (the alternative is a modifier key or a handle). Engineer decides: no.
- Closed in M4 (repair): a drop on a slot of another kind or a taken one is refused with its reason and the part stays in the hand (`CarryPlace.Hand`; `PartCarry` no longer puts it back; the next click drops it again), as AC18 says. Engineer decides: no.
- A card fitted in a connector the machine had no card in gets a bracket screw there when it is fitted (the chassis's `ScrewState`, kept per connector, out until screwed in), so `CardsHeld` judges it: a hand back refuses it until screwed, and it comes out only once its screw is undone (Claude review of PR #235, spec R6, AC13). The screw is drawn on the card's model (`Bench.ScrewCardModel`, a second view that follows the state where a connector already has one); the screw is created on fit, and a spares bin to take it from is deferred to a later change. The tray has no limit now, so any screw undone goes in and any can be done up from it: Kieron, 21 Dec 2026: "get rid of the limit or make it so large we dont care, and then get rid of the limit later", and "im happy with deferring the spares bin to another time and sticking with auto screw". The screw starts out, so the bin list counts it as a loose screw until it is done up. Engineer decides: no.
- A click with the hand on the fitted case (any wall) does nothing instead of "it must come out first", which `hand.view` on the case would otherwise say on every click on the case. Engineer decides: no.

- Playtest suite (21 Dec, Kieron: "test it like i would"): `tests/InEngine/Playtest`, category Playtest, `make playtest-suite`, outside `make test` and CI. Closing the Playtest defects below needs no plan change.

## Flaky tests

None.

## Session log

- 2026-12-21: draft written, approved by Kieron.
- 2026-12-21: M1 worker 1: Core half pushed (f423537); game half (step 5) left, see M1 notes.
- 2026-12-21: M1 worker 2: game half done, M1 complete (see M1 notes).
- 2026-12-21: M2 worker: M2 complete (see M2 notes).
- 2026-12-21: M2 worker 2: AC8 turn drawn on the slot model; engine_speed profiled (no single hot spot: board 0.14 s, chassis with bays and screws 0.36 s, rest of the shop 0.4 s per 200000 plays; LINQ in the Chassis constructor and AddScrews replaced by loops), 12.2 s to 8 s under coverage, limit 12 s (1.5 times). Runs: EngineSpeed, 250 core tests (chassis, drives, carry, hand back, shop data), 65 in-engine (DriveRefit, CardRemoval, CardFit, HandView, PartsBox), lint, check-machines, validate: all pass.
- 2026-12-21: M3 worker: core half done and pushed, game half left (see M3 notes).
- 2026-12-21: M3 worker 2: game half part A (models, machine view, mouse for supply, board and case); part B left (see M3 notes).
- 2026-12-21: M3 worker 3: game half part B (bin list panel, list to hand view, cards in any connector, staying parts in the box models, AC17, AC18, AC22 in engine); M3 done (see M3 notes).
- 2026-12-21: M4 worker: repair (refused part stays in hand) and M4 (hints, career settings) built; frame suites fixed for the list panel (see M4 notes).
- 2026-12-21: fix worker: make check test-tools failures: 'order' renamed in Shop.TakeApart (scope guard), 0021 coverage and repeats tables point at PartCarryTests (CardCarryTests was renamed), standards_probe passes alone (see report); test-tools re-run.
- 2026-12-21: playtest fixes worker: a part let go near the board's or supply's socket (memory, processor, fan) is a candidate place, so it is refused (WrongKind for another kind, else StaysOnParent) and stays in the hand, not sent to the box (Kieron: "dropping the drive card ... onto anywhere apart from isa ... goes straight back to the parts bin"); a seated part is drawn in its slot's own orientation, the hand-view turn no longer applies there (see Deviations).
- 2026-12-21: playtest suite worker: `tests/InEngine/Playtest` (PartPlaytest 8, HandlingPlaytest 4, WholeMachinePlaytest 1, PlaytestPicturesTest 8 under xvfb to `reports/playtest/`), `make playtest-suite`. Defects it found and fixed (one commit each): (1) the click that drops a part left in the hand after a refused drop also opened the close view on whatever lay under the pointer (`HandView.ClickWithHand` now ignores a click while a part is carried); (2) a drive, cage, supply, board or case let go near a free ISA connector went silently to the bin instead of being refused (`CardView.SlotPoints` now offers the connectors to every part). Run: 13 headless tests 2 min 3 s, pictures 44 s, `make playtest-suite` 187 s on the laptop through heavy.

## Notes
- The suite's hands (`PlayerHands`) find a screw by turning the case, then in finer turns and tilts, as a player would; a screw the picker cannot name from any view fails the test naming it.
