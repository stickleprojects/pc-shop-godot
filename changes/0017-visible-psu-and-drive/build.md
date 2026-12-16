# Build: A power supply and a hard disk you can see inside the case

- **Change:** `changes/0017-visible-psu-and-drive/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0017-visible-psu-and-drive`
- **Built against:** `origin/main` at `1b083cb` (16 Dec 2026)
- **Coverage:** `make coverage`, run once by `make check` before the PR (see Deviations); Core (`tests/Core`): 90% lines, 80% branches; analyzer: unchanged. `src/Game` has no line coverage (0001 descope, approved).
- **First demo:** after M4: the open case shows the power supply with its fan, the hard disk and the blank bay covers, each named on hover. After M3 the hard disk LED flickers during start-up.
- **Locked tests:** none
- **Status:** PR open (#96)
- **Approved:** Kieron, 16 Dec 2026 ("approved, carry on")

## Questions before approval

None.

## Milestones

<!-- Status values: todo | in progress | done (<sha>, <date>, <N> tests, <coverage per suite>) | reopened (<reason>) -->

One milestone per plan step. Commits are small, one logical step each, each building and passing `make lint`. Heavy runs (Blender, headless Godot, frames) go through `~/.local/bin/heavy`, after checking `cpu-quiet`.

### M1. Parts and ordered checks in Core

- **Status:** done (a846212, 16 Dec 2026, 108 Core tests in the Done when filter (767 in the whole Core suite) and 48 in engine (CardFitTest, GuardsTest, PowerLightsTest, plus HandBackTest, PowerTest, BeepTest, CardRemovalTest, FullLoopTest), coverage: at M5)
- **Goal:** the machine has a power supply and drives, runs its checks as ordered stages, and the dead card's fault lives in the card; unscrewed working cards boot; "Card secure" gives `LeftUndone`.
- **Plan steps:** 1
- **Acceptance criteria:** AC14, AC15, AC17, AC18, AC20, AC21, AC23, AC25, AC26; AC10 (partial: Core machine text), AC16 and AC19 (partial: Core side)
- **Demo:** nothing visible new, backend only (the game still plays the first job as before)
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~PowerOnChecksTests|FullyQualifiedName~CardFaultTests|FullyQualifiedName~MachineTests|FullyQualifiedName~HandBackFactsTests|FullyQualifiedName~JobTests"`
  - in engine, via `heavy`: `CardFitTest`, `GuardsTest`, `PowerLightsTest` (filtered)
- **Notes:**
  - Interim for M2 to replace: `Shop` builds the machine as `new Machine(new PowerSupply(data.Machine.FanId), Card.DeadVga, [new HardDisk(InterimDiskMegabytes)], startUpSeconds)` with a named constant of 40 MB, because the data keeps its old shape until M2. `Card.DeadVga` and `Card.WorkingVga` stay as shared cards (the fault is `DeadCardFault`); M2 builds the card from `CardFaults.FromId` and the data's drive list.
  - `PowerOnChecks.Run(ask, drives)` takes the drive list so `StartsFrom` is the first drive; `Machine.Post()` is `Run(AnswerAt, Drives)`. `PowerSupply.FanId` is the key of the fan in the data's `fanModels`. `MachinePart` gained `PowerSupply` and `HardDisk`.
  - `IsaSlot` has `CardChanged` (seat and remove) next to `Changed` (also the screw); `Machine` clears `BootedSinceChange` and `ShowedPictureSinceChange` on `CardChanged` only. `CriterionCheck.CardSecure.Problem()` is now `LeftUndone`.
  - `GuardsTest` needed no change (its unscrewed-card hand back is still refused as not booting, since fitting a card clears the result and the machine was never tested). The in-engine `HandBackTest` rows for AC16 and AC19 are not in M1's Done when and are left for a later milestone.
  - `tests/Core/TestMachines.Of(card, fanWorks, startUpSeconds)` replaces `new Machine(...)` in the Core suites. `FaultSet`, `Fault` and `FaultSetTests` are deleted.
  - Commits were split by group after the code was written, so only the tip (a846212) was built and tested.

### M2. The data

- **Status:** done (492834f, 16 Dec 2026, 156 Core tests in the Done when filter and 25 in engine (DataFixtureTest, FullLoopTest, TicketTest, StockTest, BeepTest), coverage: at M5)
- **Goal:** the power supply, drive list and card faults come from `data/first_job.json`; the disk line follows the drive list; every fixture is updated; the old shape is refused.
- **Plan steps:** 2
- **Acceptance criteria:** AC10, AC22, AC24, AC25 (data side)
- **Demo:** nothing visible new, backend only
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter "FullyQualifiedName~ShopDataTests|FullyQualifiedName~PostScreenTests|FullyQualifiedName~PowerOnChecksTests|FullyQualifiedName~MachineTests"`
  - in engine, via `heavy`: the suites that load shop data (filtered by name)
- **Notes:**

### M3. The hard disk LED

- **Status:** done (5bc061e, 16 Dec 2026, 101 Core tests in the Done when filter (PostScreenTests and ShopDataTests) and 11 in engine (PowerLightsTest), coverage: at M5)
- **Goal:** the LED flickers from the fixed disk line until the prompt, then stays dark; dark with the dead card, no card or power off.
- **Plan steps:** 3
- **Acceptance criteria:** AC12, AC13
- **Demo:** the hard disk LED flickers during a start-up
- **Done when:**
  - `make lint`
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~PostScreenTests`
  - in engine, via `heavy`: `PowerLightsTest`
- **Notes:**
  - `PostScript` gained an optional `DiskLineIndex` (where the first drive's line lands in `Lines`; `ShopData` sets it), because the lines are already filled in when `PostScreen` sees them. `PostScreen.DiskFlickerSeconds` (0.1 s, a constant, not data) is the lit and dark spell; lit first.
  - `PowerLights.Setup` takes the `MonitorView` and paints the disk LED each frame (and on `Changed`), lit only while the power is on and `MonitorView.DiskLedLit`, so switching off mid-flicker is dark at once.

### M4. The models

- **Status:** done (7a9e7f9, 16 Dec 2026, 93 in-engine tests (ModelsTest, ToolHoverTest, HoverTest, InsidePartsTest, FanSoundTest, CoverTest, AssetsTest) and 10 frame tests (InsidePartsFramesTest, LabelTest, LidOffFramesTest); make models-check and make lint clean; coverage: at M5)
- **Goal:** the power supply with fan, the hard disk and the blank bay covers are in `case_at_desktop.glb`, named, hoverable and look-only; the card, slot and screw stay clear.
- **Plan steps:** 4
- **Acceptance criteria:** AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC11, AC27, AC28
- **Demo:** the open case shows the new parts and their hover labels
- **Done when:**
  - `make lint`, `make models-check` (laptop only: approved descope)
  - in engine, via `heavy`: `ModelsTest`, `DressingParts`, `HoverTest`, `ToolHoverTest`, `InsidePartsTest`, `FanSoundTest`, `CoverTest`
  - frames, via `heavy` and xvfb: `InsidePartsFramesTest`, `LabelTest`, `LidOffFramesTest`
- **Notes:**
  - The power supply and the disk are both steel boxes, so they look alike in the frames (the disk has a dark label strip, a gold connector end and two bracket rails): Kieron's human check decides whether the disk needs another colour. The rear grille `psu_fan_grille` stays; both fans are labelled "Power supply fan".
  - `InsidePartsFramesTest` samples the picker on a 4 px grid: visible area, colour against what surrounds, and no overlap of the part's visible bounds with the card, its screw hole and the slot. Frames: `reports/frames/inside_parts_{start,turned,covers}.png`.
  - The three bay labels are now "Blank 5.25-inch cover" and "Blank 3.5-inch cover" (tests updated).

### M5. Documents, verify and PR

- **Status:** done (80979ad, 16 Dec 2026; docs c8b384d docs and DocumentedPartsTests, 405505b change done, then the CardCarryTests fix; make check exit 0 with 802 Core, 77 analyzer, 283 in-engine and 53 frame tests; Core coverage 99.77% lines, 97.97% branches (thresholds 90/80); verifier and PR left to the orchestrator)
- **Goal:** README and `docs/pc-architecture.md` updated; the change marked done; the whole check green; the PR open.
- **Plan steps:** 5
- **Acceptance criteria:** AC29, AC30, AC31
- **Demo:** nothing new
- **Done when:**
  - the README/model-data Core test passes
  - `make check`, once, through `heavy`, after asking Kieron (CLAUDE.md, *Running tests*); it covers lint, coverage, in-engine, frames and validate
  - the `sdlc-verifier` subagent on `changes/0017-visible-psu-and-drive`, then the PR
- **Notes:**

## Deviations from the plan

- Milestones do not run `make local-check` (here the whole `make check`); they run `make lint` and small filtered suites, and the full `make check` runs once in M5 before the PR. Why: Kieron's rule of 15 Dec 2026 (run tests deliberately, big runs once per feature). A break elsewhere, or coverage under its floor, shows only in M5. Engineer decides: no.

- 16 Dec 2026, plan amendment (SDLC_BUILD_AMENDS_PLAN is on): the power supply's fan moves from the power supply's top face to its right side face, and the cover's right wall gets a round opening (radius 0.03 m) in front of it, so the fan is seen through it. plan.md (models table, rationale, AC1/AC2 row) and spec.md (R1, AC1, AC3) are amended; the power supply is 0.172 m wide (was 0.18) so the fan stands clear of the wall. The rear grille `psu_fan_grille` stays (a separate exhaust on the back panel). Not included: a power cable, which Kieron mentioned; the intent keeps cables out of scope, so it waits for his word. Decided by Kieron, 16 Dec 2026: "Hole in the side of case for the fan, I meant", and, choosing where to build it, "Amend #96 now"; earlier: "The fan need to move to side of case and we need power cable and hope in side of case for the fan". Engineer decides: yes.
- 16 Dec 2026, plan amendment, scope added to the one above (the socket and cable are superseded by the amendment below): a look-only mains lead, `power_socket` ("Power socket", an inlet on the back panel left of the power supply; the old unlabelled outer socket box is now part of it, moved to x = 0.05) and `power_cable` ("Power cable", from its inner connector forward past the power supply's front face and back to a plug on it). Only this cable: no drive or card cables, no outside cable. The intent and spec kept cables out of scope; this one is brought in. Decided by Kieron, 16 Dec 2026: "Psu has no meaning without power cable we need to make the change". Engineer decides: yes.
- 16 Dec 2026, plan amendment (replaces the mains socket and front-face cable above; the last word on the mains cable and the disk's cage): `power_socket` is dropped. The power supply's back face is now snug against the back panel (its centre moved 0.25 mm to y = 0.13225) and carries a C14-style inlet (a shroud and three male pins, part of the `power_supply` mesh); the back panel is cut with a hole of the C14 outline, 3 mm larger all round (`Builder.wall_with_hole`, `prism_y`, `c14_outline`). `power_cable` is its own model, `power_cable.glb`, placed at `place.power_cable` on the stage (`BenchProps.PlacePowerCable`, `Bench.PowerCable`, hidden until the job is accepted): a C13 plug, a flexible run and a UK BS 1363-shaped three-pin plug, lying loose on the bench in front of the case; no wall socket, nothing plugged in, so it does not turn with the case. The hard disk's bracket becomes a 5.25-inch cage 0.150 m wide on the bays' x of 0.13 m (two side plates and a plate under the disk; the 3.5-inch disk, 0.100 m wide, is moved from x 0.17 to 0.13 to sit in it); the cage reaches x 0.055 to 0.205 m, within the old limit's spirit (the card's bracket ends at x 0.02; the cover's wall is at 0.259; the power supply starts at y 0.062, the cage ends at y -0.027). The rear grille, the fan on the right side and the cover's round opening are unchanged. plan.md (models table, hard_disk row, AC1 row), spec.md (R1, AC1, AC3, out of scope), docs/model-data.md, README and tests are updated. Decided by Kieron, 16 Dec 2026, in order: (1) "what i can see is a psu with a big grey cable going from the front of the psu to the back of the case, this is unexpected, since i was expecting a cable to go from the wall to the back of the psu via a small hole in the back of the case"; earlier: "Psu has no meaning without power cable we need to make the change". (2) "the cable, has a plug at one end that goes into the power outlet on the wall, and another plug at the other end that plugs into the psu - this is usually a iec 60320 c14 inlet female connector. the psu has a c14 male prong inlet on the back of the psu. the psu is inside the case and fits snugly against the back wall of the case. the case has a c14 shaped hole in its back and the power cable plugs straight into the psu through that hole, does that make sense?" (the case's hole and the PSU's inlet are C14, the cable's PSU end is the C13). (3) Asked how the cable's far end should work, he chose "Plug lies on the desk". (4) "correction, unplug the cable from the case and leave the cable on the desk so you can spin the case". The reason: the case turns on its turntable and the wall does not, so a cable plugged into both would swing through the bench. A cable plugged into the inlet, or a fixed wall socket with a cable that stretches as the case turns, is a possible later change and not part of 0017. (5) "is the disk drive bay on the outside of the case already 5.25 inch size? if so, the disk cage inside is too small, it should be the same width as the bay on the case". Engineer decides: yes.
- 16 Dec 2026, plan amendment (the loose cable is a coil; the disk's cage reads as a mounting frame; two test gaps closed): (a) `power_cable`'s flexible run is a round coil of two loops (a helix of straight pieces) with a straight tail at each end, the C13 plug and the UK plug sticking out of it; the cable is placed at the bench's front left (`place.power_cable` at x -0.42, y -0.26, no turn; it was at x -0.02, y -0.375 turned a quarter turn) because the strip in front of the case is only 0.06 m deep and the coil is 0.1 m across; same node, label, colour, look-only, not the case's child. (b) The hard disk stays a 3.5-inch disk in the 0.150 m cage; the cage gains a lip along each side plate's top edge, a rail between plate and disk, and three screw heads on each plate's outer face and lip; the 3.5-inch front cover and the 5.25-inch covers are unchanged and every earlier clearance holds. (c) spec.md gets AC32 (the cage's bounds against the bay cover's width and centre; the test `The_disks_cage_is_as_wide_as_the_bay_and_on_the_same_x` already existed, so only the criterion and its plan row are new) and AC33 (the cable's hover and look-only tests: the existing hover and drag tests in `InsidePartsTest` now also run on the cable). Decided by Kieron, 16 Dec 2026: "cable needs to be coiled, and confused about the 3.5" drive in the cage with 5.25" bay, vs the 3.5" slot on the front of the case with no drive"; asked how to fix the disk, he chose to keep the disk in the 5.25-inch cage and "make it clearer": a visible mounting frame with side rails and screws, the front 3.5-inch blank cover kept blank. Engineer decides: yes.

## Flaky tests

None.

## Session log

- 16 Dec 2026: build plan written and approved.
- 16 Dec 2026: M1 done (a846212): parts and ordered checks in Core. `make lint` clean; 108 Core tests in the filter pass, 48 in-engine tests pass.
- 16 Dec 2026: M2 done (492834f): shop data reads power supply, drives and card faults; fixtures and docs updated; worker resumed after a stop. `make lint` clean; 156 Core and 25 in-engine tests pass.
- 16 Dec 2026: M3 done (5bc061e): the hard disk LED flickers from the fixed disk line until the prompt. `make lint` clean; 101 Core and 11 in-engine tests pass.
- 16 Dec 2026: M4 done (7a9e7f9): power supply, fan, hard disk and blank covers in the case model. `make lint`, `make models-check`, 93 in-engine and 10 frame tests pass.
- 16 Dec 2026: M5 done (80979ad): README, architecture doc and DocumentedPartsTests; change marked done; the one full `make check` exit 0 (802 Core, 77 analyzer, 283 in-engine, 53 frame tests; Core coverage 99.77% lines, 97.97% branches). Verifier and PR next.
- 16 Dec 2026: repair after verifier (AC16, AC19): two in-engine HandBackTest cases added; `make lint` clean, HandBackTest 10 of 10 pass.
- 16 Dec 2026: plan amendment unit (Kieron's decisions: the fan on the power supply's right side behind a round opening in the cover's right wall, and a look-only mains socket and cable). `make lint`, `make models-check`, 74 in-engine tests (ModelsTest, InsidePartsTest, HoverTest, ToolHoverTest, FanSoundTest, CoverTest, DressingParts) and the frame suites InsidePartsFramesTest (5), LabelTest (5), LidOffFramesTest (2) pass.
- 16 Dec 2026: repair (Kieron: no cable or plug visible at the start view): socket, cable and plug raised to z 0.105, cable thicker (6.5 mm), plug and inner connector bigger, plug left of the hard disk so it is not hidden; InsidePartsFramesTest now checks socket, cable and plug area and colour against their surroundings at the start view (min areas 160, 400, 150 px; socket seen at 240 px). `make lint`, `make models-check` clean; ModelsTest, InsidePartsTest, DressingParts, HoverTest 43 of 43 pass; InsidePartsFramesTest 5, LabelTest 5, LidOffFramesTest 2 pass. Frame: reports/frames/inside_parts_start.png.
- 16 Dec 2026: plan amendment unit 2 (mains inlet and hole, loose cable prop, 5.25-inch disk cage; Kieron's five decisions above). `make lint`, `make models-check` clean; ModelsTest 12, InsidePartsTest 9, ToolHoverTest 15, HoverTest 8, CoverTest 21 pass; InsidePartsFramesTest 6, LabelTest and LidOffFramesTest pass. Frames: reports/frames/inside_parts_start.png (cable in front of the case, both plugs) and inside_parts_back.png (case turned 180 degrees, the empty inlet through the hole).
- 16 Dec 2026: plan amendment unit 3 (coiled cable, disk cage rails and screws, AC32 and AC33). Models regenerated. Frames: reports/frames/inside_parts_start.png (coil, both plugs) and inside_parts_turned.png (cage). Test results in the PR.
- 16 Dec 2026: repair (CI failures BenchSceneTest, PartsBoxTest on #96): a leaked loop variable (pz) hung the fan 0.088 m below the case floor; fixed in build_inside, models regenerated, InsidePartsTest checks the fan against the supply's height. Full in-engine run 290 of 290 pass; InsidePartsFramesTest 6, LabelTest 5, LidOffFramesTest 2 pass; lint, models-check, validate clean. Frames: reports/frames/inside_parts_fan_cover_off.png, inside_parts_fan_through_hole.png.
