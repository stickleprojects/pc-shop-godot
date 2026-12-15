# Build: Fit the window to the screen, and start zoomed out on the labelled parts box

- **Change:** `changes/0014-start-view-and-window/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0014-start-view-and-window`
- **Built against:** `origin/main` at `d75bf81` (2026-12-15)
- **Coverage:** `make coverage`, run once, by `make check` in M6; Core suite and analyzer suite: 90% lines, 80% branches each. `src/Game` has no line coverage (descope approved in plan.md).
- **First demo:** after M1: resize the window to any size and the 640×480 picture fills it, 4:3, crisp, with black bars where needed
- **Locked tests:** none
- **Status:** PR open (#78)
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

- **Status:** done (d442cf1, 2026-12-15). Core: OrbitViewTests 42 passed (24 new, 18 existing unchanged). Each new rule checked by mutation: removing the stop in Turn, Tilt, Zoom, the cover takeover, StartWide clearing the move, a linear curve, the long way round, the final snap, MoveIn/StartWide clearing the cover ease, a doubled move time, and the tilt easing each fail a test. Coverage: not run in M3 (M6 runs it).
- **Goal:** `OrbitView` has `StartWide()` and `MoveIn()`, and the stop and cover rules.
- **Plan steps:** 3
- **Acceptance criteria:** AC3, AC4, AC6 (partial: Core), AC7, AC10 (partial: Core), AC19 (partial: Core)
- **Demo:** nothing, backend only (the Godot wiring comes next)
- **Done when:**
  - `make lint`, once, just before the push
  - `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter FullyQualifiedName~OrbitViewTests`
- **Notes:** `MoveIn()` records where the view is, then `Advance` eases distance, tilt and turn on a smoothstep curve of the time gone (so any split of the time gives the same view); the turn goes the shorter way (`IEEERemainder`) and lands on exactly 0. Zoom, Turn and Tilt (so every drag) clear the move. `FrameWide()` during the move hands the distance to the cover's ease, with the start distance as the way back, while the move finishes the tilt and turn, so the view returns to exactly today's start view. `MoveIn()` and `StartWide()` clear any cover ease. New `IsMoving`.

### M4. Start view and move in (Godot)

- **Status:** done (e716086, 2026-12-15). Core: StartViewTests 3 passed. Engine (headless): StartViewTest, TicketTest, CameraTest, FpsBenchTest, HandBackTest 27 passed; HoverTest, CoverTest, FullLoopTest 46 passed; frames (xvfb): PowerLightsFramesTest 4 passed. `make lint` passed once, before the push. Coverage: not run in M4 (M6 runs it).
- **Goal:** The game starts zoomed out and moves in when the job is accepted. Test helpers and the benchmark follow.
- **Plan steps:** 4
- **Acceptance criteria:** AC1, AC2, AC5, AC6, AC9 and AC11 (partial: before the lettering), AC10, AC18, AC19, AC21 (partial: `FpsBenchTest`)
- **Demo:** Start the game: the parts box is in view, zoomed out. Accept the job and the view eases in to the usual start view.
- **Done when:**
  - `make lint`, once, just before the push
  - `make test-game FILTER=StartViewTest`, `TicketTest`, `CameraTest`, `HoverTest`, `CoverTest`, `HandBackTest`, `FullLoopTest`, `FpsBenchTest`
  - the frame suites this milestone touches, by filter, under `heavy xvfb-run` (PowerLightsFramesTest)
- **Notes:** `Bench` calls `StartWide()` at load (unless `AcceptOnReady`) and `MoveIn()` once, on the first change of the job out of offered; `CameraRig` advances the view while it eases or moves. `FpsBench` sets `AcceptOnReady` on the main scene. `BenchHelpers.AcceptJob` clicks Accept and waits on `IsMoving`; `AcceptJobMidMove` and `FinishMoveIn` hold the camera's `_Process` (`SetProcess(false)`) so a test can look at the view part way through the move without a timing race, and the player's input still reaches `_UnhandledInput`. `StartViewTests` (Core) reads the box, its place, the case's height (case, cover and screws) and the view limits from the `.glb` files through `GlbModel` and projects the box through the game's camera: x 531 to 627, y 214 to 264 of the 640x480 picture, as the plan worked out. Each of Bench's StartWide, Bench's MoveIn and CameraRig's `IsMoving` step was removed in turn: seven or eight tests fail each time. First step of the move (Kieron's risk): measured per frame, headless (14 ms frames) and under xvfb with Mesa software GL (about 75 ms frames): every frame's step follows its own frame time, with no large first step. A real GPU was not measured. The hover over the box in the three phases is checked with the box's label "Parts box"; the lettering is M5.

### M5. PARTS lettering

- **Status:** done (3f75a85, 2026-12-15). Engine: AssetsTest, HoverTest, ModelsTest, PartsBoxTest, StartViewTest 70 passed; Core StartViewTests 3 passed; frames (xvfb): PartsBoxFramesTest, OutlinesTest, ColourModesTest 8 passed; `heavy make models-check`: every .glb matches models.blend. `make lint` passed once, before the push. Coverage: not run in M5 (M6 runs it).
- **Goal:** The parts box front is lettered PARTS, made by us in Blender, exported, and still hovers as "Parts box".
- **Plan steps:** 5
- **Acceptance criteria:** AC8, AC9, AC11, AC20 (partial: models-check, glb)
- **Demo:** PARTS reads on the front of the box at the start view.
- **Done when:**
  - `make lint`, once, just before the push
  - `make models-check` (laptop only, result recorded in the PR)
  - `make test-game FILTER=AssetsTest`, `HoverTest`
  - the frame suites this milestone touches, by filter, under `heavy xvfb-run` (PartsBoxFramesTest, OutlinesTest, ColourModesTest)
- **Notes:** (The lettering described here was redrawn in df6bc84, 2026-12-16: 200x64 texels, pen strokes, smooth filtering, read back at points on the strokes; contrast about 12.5:1 in the frame.) Before regenerating, the unchanged `make_models_blend.py` and `export_gltf.py` reproduced all seven committed .glb files byte for byte, so nothing hand-made was in models.blend that the script lacks. After the change only `parts_box.glb` differs (plus models.blend, and the new Godot-extracted `parts_box_tex_parts_label.png` and its `.import`). The plate is 0.150 x 0.048 m, 2 mm proud of the front wall, 23x9 texels (dark letters on a pale plate). In the 640x480 start-view frame the letters are 9 px high with a contrast of about 16:1 (ink 34,34,34 on 232,228,218); the test measures both from the rendered pixels and reads back all 75 letter cells at the texel middles. `PartPicker.PickAt` returns the named part (the box), not the mesh, so the hover test checks that the lettering stands proud of the wall and that hovering its middle says "Parts box", in the three phases (the last zoomed out, since the close view does not show the plate). Mutations: with the pre-lettering .glb, 4 headless tests and the frame test fail; with the S glyph made wrong, AssetsTest and the frame test (S cells 0,3 and 2,3) fail.

### M6. Docs, full check and PR

- **Status:** in progress (PR open, #78). AC21's `make fps` ran on 2026-12-16 and exits 0. AC22's hand checks are still to do.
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
- Plan step 5 says 3×5 pixel letters; PARTS is to be redrawn with finer letters, with smoother filtering on that one texture if it helps, because it "looks very jagged" in play. Agreed by Kieron, 2026-12-15 ("1. yes"). AC8's limits stay (8 px, 4.5:1), still our own lettering. Show him before and after pictures before the PR. Engineer decides: no.

## Flaky tests

None.

## Session log

- 2026-12-15: build plan approved by Kieron.
- 2026-12-15: M1 done: WindowFit and GameWindow, fractional scaling, ScalingTest and PointerScalingTest.
- 2026-12-15: M2 done: WindowFit.Opening and its use in GameWindow.
- 2026-12-15: M3 done: OrbitView StartWide, MoveIn and the stop and cover rules.
- 2026-12-15: M4 done: Bench and CameraRig start wide and move in on Accept; AcceptJob helpers; StartViewTests, StartViewTest and the changed suites.
- 2026-12-15: M5 done: PARTS lettering on the parts box.
- 2026-12-15: M6 docs: README, CLAUDE.md, roadmap row and change.toml updated.
- 2026-12-15, 22:58: paused at Kieron's request (tokens). M6's docs are done. The one full `make check` runs unattended from `~/.local/state/pc-shop-0014/overnight-check.sh`; read `result.txt` there first (full output in `check.log`). Next: fix anything that failed, drop README's misleading "(the same trip as at the start, unless you have zoomed)" in the cover paragraph, record counts and coverage, run `sdlc-verifier`, open the PR. `make fps` is on hold: Kieron, "hold off until another day".
- 2026-12-15, 23:04: the full `make check` passed on ec3809a (Core 651, analyzer 77, in-engine 257, frames 44; Core 99.78% lines and 97.91% branches, analyzer 98.92% and 93.02%).
- 2026-12-15, 23:08: Kieron playtested on the Linux laptop: "it looks really good and shrinking the window to the current size, the font looks sharp and really good - we should consider making that the normal size tbh". The window was 840×480 then, so the picture was at 640×480, one to one. Opening size: Kieron decided to "leave the size as-is for now" (1280×960, as R6 and AC12 say). On the move in: "the zoom in felt good". On PARTS: "i can read the parts wording but the font looks very jagged". Kieron agreed to smoother lettering before the PR. On this laptop: "the window starts away from the taskbar", so the Linux half of the window check is done. Left: the Windows VM with a build of this branch (he remembers the window being too tall there, which was an older build).
- Next session, in order: smoother PARTS lettering (small tests, `make models-check`, pictures to Kieron), the README phrase, lint, `sdlc-verifier`, the PR. The full check already passed on ec3809a and CI runs it on the PR, so don't repeat it locally.
- 2026-12-16: the PARTS lettering is redrawn as pen strokes on a 200x64 texture, filtered smoothly (that texture only), and the README phrase is dropped. Only `parts_box.glb` changed in the export. With Kieron's go-ahead for the small set: AssetsTest 20 and HoverTest 25 passed, PartsBoxFramesTest 2 passed, `make models-check` and `make lint` passed. The letters are checked at points on the strokes' centre lines, in the texture and in the drawn frame. Next: Kieron looks at the before and after picture, then `sdlc-verifier` and the PR.
- 2026-12-16: Kieron saw the before and after pictures of the lettering: "yes happy raise pr etc". `sdlc-verifier` on df6bc84: every criterion passes except AC21's `make fps` half (not run: on hold by Kieron) and AC22's hand checks. It also found that no automated test covers `GameWindow` applying the opening size and place (deleting those lines fails no test), though plan.md says that code is tested in engine. Both go first in the PR body for Kieron to decide. Stale README text on the lettering fixed.
- 2026-12-16: Kieron said yes to the window test and to `make fps`. `OpeningWindowTest` (frames) checks that the real window opens at the size and place `WindowFit.Opening` decides; it fails without either line of `GameWindow` that applies them. `make fps` (UHD Graphics 620) exits 0: 1280x960 averages 119.9 fps, with one frame of 26.7 ms (frame 2 of 600), over the benchmark's own 25 ms bar; 1920x1440 (the window manager gave 1920x1024) averages 104.5 fps, slowest 15.2 ms. It now draws the machine, so it doesn't compare with earlier runs.
