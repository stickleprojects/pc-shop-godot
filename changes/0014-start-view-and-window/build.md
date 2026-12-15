# Build: Fit the window to the screen, and start zoomed out on the labelled parts box

- **Change:** `changes/0014-start-view-and-window/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0014-start-view-and-window`
- **Built against:** `origin/main` at `d75bf81` (2026-12-15)
- **Coverage:** `make coverage`, run once, by `make check` in M6; Core suite and analyzer suite: 90% lines, 80% branches each. `src/Game` has no line coverage (descope approved in plan.md).
- **First demo:** after M1: resize the window to any size and the 640×480 picture fills it, 4:3, crisp, with black bars where needed
- **Locked tests:** none
- **Status:** in progress
- **Approved:** Kieron Wray, 2026-12-15

## Questions before approval

None.

## Milestones

### M1. Fractional scaling and the smallest size

- **Status:** done (56bf703, 2026-12-15). Core: 16 passed (WindowFitTests, LookSettingsTests). Engine: 16 passed (ProjectSettingsTest, LookTest, FpsBenchTest); frames: ScalingTest 6 passed, PointerScalingTest 2 passed. Coverage: not run in M1 (M6 runs it).
- **Goal:** The picture scales by any factor without blurring, the window can't go under 640×480, and the pointer still lands right. If in-between sizes blur, stop and ask.
- **Plan steps:** 1
- **Acceptance criteria:** AC14, AC15, AC16, AC17, AC22 (partial: hi-DPI setting)
- **Demo:** Drag the window to any size: the picture fills it in 4:3, black bars at the sides when wide, and it stops at 640×480.
- **Done when:**
  - `make lint`, once, just before the push
  - Core: `WindowFitTests`, `LookSettingsTests`
  - `make test-game FILTER=ProjectSettingsTest`, `LookTest`, `FpsBenchTest`
  - the frame suites this milestone touches, by filter, under `heavy xvfb-run` (ScalingTest, PointerScalingTest)
- **Notes:** Scaling prototype first: at 1000x750 every screen pixel is a colour of the frame pixel it falls on (0 blended of 750000), whole multiples are exact blocks, black bars are pure black. The test hides the HUD, whose changing text differed between the two captures. `PointerScalingTest` sends real input events in window pixels (`Input.ParseInputEvent`, flushed), so Godot's own mapping to the frame is tested, against positions the test works out itself. The scene runner keeps a scene in its own SubViewport, which window input never reaches, so the test moves the scene into the window. It fails with `scale_mode="integer"`.

### M2. Opening size

- **Status:** done (db67a80, 2026-12-15). Core: WindowFitTests 16 passed. Engine: LookTest, ProjectSettingsTest, FpsBenchTest 16 passed; frames: ScalingTest and PointerScalingTest 8 passed. Coverage: not run in M2 (M6 runs it).
- **Goal:** `WindowFit.Opening` in Core decides the window's place and size, and `GameWindow` applies it once at load.
- **Plan steps:** 2
- **Acceptance criteria:** AC12, AC13, AC22 (partial: size calculation at 125% and 150%)
- **Demo:** The game opens at 1280×960 where there is room, otherwise the largest 4:3 size that fits, title bar in view.
- **Done when:**
  - `make lint`, once, just before the push
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~WindowFitTests`
- **Notes:** `Opening(usable, decorations, frame)` returns the client area's rectangle: 1280x960 if it fits the usable area less the decorations, else the largest 4:3 size (width in steps of 4), never under the frame, the outer window centred and never starting outside the usable area. With no title bar reported (total height 0) `Allow` uses a 48 px title bar and 12 px borders (Windows at 150%). `GameWindow` skips the headless display and opens the window once per run (a static flag), so tests that reload the scene don't reset sizes a test has set.

### M3. Start view and move in (Core)

- **Status:** done (5c7d5f2, 2026-12-15). Core: OrbitViewTests 40 passed (22 new, 18 existing unchanged). Each new rule checked by mutation: removing the stop in Turn, Tilt, Zoom, the cover takeover, StartWide clearing the move, a linear curve, the long way round, the final snap, MoveIn/StartWide clearing the cover ease, a doubled move time, and the tilt easing each fail a test. Coverage: not run in M3 (M6 runs it).
- **Goal:** `OrbitView` has `StartWide()` and `MoveIn()`, and the stop and cover rules.
- **Plan steps:** 3
- **Acceptance criteria:** AC3, AC4, AC6 (partial: Core), AC7, AC10 (partial: Core), AC19 (partial: Core)
- **Demo:** nothing, backend only (the Godot wiring comes next)
- **Done when:**
  - `make lint`, once, just before the push
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~OrbitViewTests`
- **Notes:** `MoveIn()` records where the view is, then `Advance` eases distance, tilt and turn on a smoothstep curve of the time gone (so any split of the time gives the same view); the turn goes the shorter way (`IEEERemainder`) and lands on exactly 0. Zoom, Turn and Tilt (so every drag) clear the move. `FrameWide()` during the move clears it, takes the start distance as the way back, and leaves tilt and turn where they are (the cover only eases distance). `MoveIn()` and `StartWide()` clear any cover ease. New `IsMoving`. A reading to confirm: "the cover takes over and returns to today's start view" is done for the distance only.

### M4. Start view and move in (Godot)

- **Status:** todo
- **Goal:** The game starts zoomed out and moves in when the job is accepted. Test helpers and the benchmark follow.
- **Plan steps:** 4
- **Acceptance criteria:** AC1, AC2, AC5, AC6, AC9 and AC11 (partial: before the lettering), AC10, AC18, AC19, AC21 (partial: `FpsBenchTest`)
- **Demo:** Start the game: the parts box is in view, zoomed out. Accept the job and the view eases in to the usual start view.
- **Done when:**
  - `make lint`, once, just before the push
  - `make test-game FILTER=StartViewTest`, `TicketTest`, `CameraTest`, `HoverTest`, `CoverTest`, `HandBackTest`, `FullLoopTest`, `FpsBenchTest`
  - the frame suites this milestone touches, by filter, under `heavy xvfb-run` (PowerLightsFramesTest)
- **Notes:**

### M5. PARTS lettering

- **Status:** todo
- **Goal:** The parts box front is lettered PARTS, made by us in Blender, exported, and still hovers as "Parts box".
- **Plan steps:** 5
- **Acceptance criteria:** AC8, AC9, AC11, AC20 (partial: models-check, glb)
- **Demo:** PARTS reads on the front of the box at the start view.
- **Done when:**
  - `make lint`, once, just before the push
  - `make models-check` (laptop only, result recorded in the PR)
  - `make test-game FILTER=AssetsTest`, `HoverTest`
  - the frame suites this milestone touches, by filter, under `heavy xvfb-run` (PartsBoxFramesTest, OutlinesTest, ColourModesTest)
- **Notes:**

### M6. Docs, full check and PR

- **Status:** todo
- **Goal:** README and roadmap updated, everything green, verifier run, PR open.
- **Plan steps:** 6
- **Acceptance criteria:** AC20 (README), AC21 (`make fps`, with Kieron's word), AC22 (human checks listed in the PR), AC23
- **Demo:** nothing new
- **Done when:**
  - `heavy make local-check` (it is the full `make check`; once, after telling Kieron)
  - the `sdlc-verifier` subagent, then the PR
- **Notes:** `make fps` opens a live window: ask Kieron first and wait for the VM crash test to end.

## Deviations from the plan

- M1 to M5 run only small suites that cover the code they change, and `make lint` once before their push. `make coverage`, the full `make frames` and `make check` (`make local-check` here) run once, in M6. Kieron, 2026-12-15: "we need linting before push, so dont run those until its needed, run local small tests to cover the code you have written". Engineer decides: no.
- Extra, not in the plan: `tools/fetch_godot.sh` copies the main checkout's verified Godot into a new worktree instead of downloading it. Kieron asked for it in this worktree, 2026-12-15 ("just do the fix", "in this worktree"). Engineer decides: no.

## Flaky tests

None.

## Session log

- 2026-12-15: build plan approved by Kieron.
- 2026-12-15: M1 done: WindowFit and GameWindow, fractional scaling, ScalingTest and PointerScalingTest.
- 2026-12-15: M2 done: WindowFit.Opening and its use in GameWindow.
- 2026-12-15: M3 done: OrbitView StartWide, MoveIn and the stop and cover rules.
