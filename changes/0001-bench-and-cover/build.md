# Build: The bench and the cover

- **Change:** `changes/0001-bench-and-cover/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0001-bench-and-cover`
- **Built against:** `origin/main` at `9252e35` (2026-12-14; first written against `db32718`, updated for #9's spec and plan changes, which change only M7's notes)
- **Coverage:** `make coverage`, run by `make local-check`; `PcShop.Core`: 90% lines, 80% branches (coverlet). The Godot layer (`src/Game/`) has no line coverage: a descope approved in plan.md. M1 adds the target.
- **First demo:** after M3: the case on the bench, turnable and zoomable with the mouse, with an Esc menu.
- **Locked tests:** none
- **Status:** in progress
- **Approved:** Kieron, 2026-12-14

## Questions before approval

None.

## Milestones

### M1. Stack switch to C#

- **Status:** done (3f71d74, 2026-12-14; 15 tests: 8 xUnit, 7 in-engine; coverage PcShop.Core 100% lines and 100% branches against 90/80; Game layer none, approved descope)
- **Goal:** the repo builds and tests as C# (core xUnit and coverlet, in-engine GdUnit4Net), with `make coverage` and `make local-check` working, and CI on the new stack.
- **Plan steps:** 1
- **Acceptance criteria:** AC24 (partial: `make check` green on the new stack), core rule (`NoGodotReferenceTests`)
- **Demo:** nothing, backend only
- **Done when:**
  - `make local-check`
  - `make test` (core xUnit with the 90/80 floor, then the in-engine smoke suite that loads `main.tscn` and simulates a key)
- **Notes:** includes pinning GdUnit4Net (5.0.0, then 5.1.0-rc7), porting the two GDScript suites, committing the `project.godot` section reorder, removing `addons/gdUnit4` and `test/*.gd`, and the CLAUDE.md and README updates. If neither GdUnit4Net version works, stop and ask. Godot .NET build: `make setup` downloads the 4.7.2 .NET build into a git-ignored `.tools/` folder, checked against `SHA512-SUMS.txt` as CI does, and `GODOT` defaults to it (Kieron, 2026-12-14: "download the .NET build into .tools"). `~/.local/bin/godot` is left alone.

### M2. Models and core model data

- **Status:** done (3be9d57, 2026-12-14; 55 tests: 42 xUnit, 13 in-engine; coverage PcShop.Core 100% lines and 100% branches against 90/80; Game layer none, approved descope)
- **Goal:** the labelled, textured models with their extras, and a validated `ModelData` in the core.
- **Plan steps:** 2, 3
- **Acceptance criteria:** AC11 (partial: `.glb` files reference images; the pixel checks come in M4)
- **Demo:** nothing, backend only (the models can be opened in Godot)
- **Done when:**
  - `make local-check`
  - `tests/Core/ModelDataTests.cs` (valid and invalid fixtures) and `tests/Game/ModelsTest.cs`
- **Notes:** the case is split into 15 labelled child meshes (the front panel's controls, the bays, vents, back parts); labels, `cover.travel`, `place.cover_aside` and the `backdrop` child of the bench are in `docs/model-data.md`. `src/Game/ModelExtras.cs` turns a node's extras into plain values for `ModelData`. Godot puts a model's Blender root node under the scene root, so read a model's own extras from the child with its name. Godot extracts the textures next to the `.glb` files (`*_tex_*.png` and their `.import`), committed with them.

### M3. Bench scene, camera and Esc menu

- **Status:** done (8f7a7f8, 2026-12-14; 83 tests: 55 xUnit, 28 in-engine; coverage PcShop.Core 100% lines and 100% branches against 90/80; Game layer none, approved descope)
- **Goal:** the case on the bench with an orbit camera driven by model data, and the Esc menu.
- **Plan steps:** 4, 5
- **Acceptance criteria:** AC1, AC2, AC3, AC4, AC5, AC6
- **Demo:** run the game: turn the case with the mouse, zoom with the wheel, press Esc for Resume and Quit.
- **Done when:**
  - `make local-check`
  - `BenchSceneTest`, `CameraTest`, `PauseMenuTest`, `QuitProcessTest`, `OrbitViewTests` and `NoLiteralsTests`
- **Notes:** `OrbitView` (core) holds yaw, elevation and distance with their clamps; `CameraRig` (Godot) turns the `Turntable` node and sits the camera on the arc, looking at a point on the turntable's axis half way up the case; `Bench` (main scene root) reads `case_origin`, fits `cover.glb` under the case body and one `screw_m3.glb` under each `screw_M3_*` point, and gives the camera the limits from the case's `view.closed` (`ApplyModelData` reads them again). Controls: left-drag right turns, left-drag down raises the eye; wheel up, `+` and right-drag up zoom in. The camera starts midway (geometric mean) between the zoom limits, and the field of view is 45 degrees so the zoom-out limit shows the whole bench. `PauseMenu.QuitGame` is a settable action (default `tree.Quit()`), so the test can check Quit without ending the run; `QuitProcessTest` runs the default action for real, starting `tests/Game/quit_driver.tscn` in its own headless Godot process (Esc, then Quit pressed) and requiring exit code 0 within 30 s (it fails, by timeout, if the default stops quitting). `NoLiteralsTests` reads the five `view.closed` numbers from the case `.glb` and fails if any appears as a literal in `src/**/*.cs`; M6 extends it to screw coordinates (AC21).

### M4. The look and the frame checks

- **Status:** todo
- **Goal:** the Compatibility renderer, 640×480 scaling, the colour modes, shadows, outlines, and the `make frames` target.
- **Plan steps:** 6, 10 (frame suites for AC7–AC12)
- **Acceptance criteria:** AC7, AC8, AC9, AC10, AC11 (the pixel checks), AC12
- **Demo:** the retro look: palette-quantised, shadowed, outlined frame; one setting switches colour mode.
- **Done when:**
  - `make local-check`
  - `make frames` (through `~/.local/bin/heavy`)
- **Notes:**

### M5. Hover labels and the tool bar

- **Status:** todo
- **Goal:** part picking, the highlight hull and name label, and the tool bar with the screwdriver.
- **Plan steps:** 7, and the tool bar from 8
- **Acceptance criteria:** AC13, AC14
- **Demo:** hover a part and see its name and highlight; pick the screwdriver in the tool bar.
- **Done when:**
  - `make local-check`
  - `HoverTest`, `ToolbarTest`, `make frames` (`LabelTest`)
- **Notes:**

### M6. Screwdriver, screws and tray

- **Status:** todo
- **Goal:** hold a screw to undo it, and the tray counts the screws.
- **Plan steps:** 8
- **Acceptance criteria:** AC15, AC16, AC20, AC21
- **Demo:** with the screwdriver, hold a screw for about a second and it turns, withdraws, and the tray goes up.
- **Done when:**
  - `make local-check`
  - `ScrewsTest`, `ScrewStateTests`, `ToolbarTest::Tray`
- **Notes:**

### M7. The cover and the click

- **Status:** todo
- **Goal:** the cover is locked until the screws are out, then slides off and back on; a locked drag shakes and clicks.
- **Plan steps:** 9
- **Acceptance criteria:** AC17, AC18, AC19, AC23 (partial: you pick the click by ear, a human check)
- **Demo:** drag the cover while locked (shake, click), undo five screws, slide it off, put it back, screw it down.
- **Done when:**
  - `make local-check`
  - `CoverTest`, `CoverStateTests`
- **Notes:** `tools/make_click.py` writes synthesised candidate WAVs; since #9 (merged 2026-12-14) candidates may also be sourced from the internet under a licence that allows use in the game, with source URL, author and licence recorded in `assets/sounds/README.md`, and the note says the sound is not from an existing game (AC23). Kieron, 2026-12-14: commit the best synthesised candidate as a placeholder and carry on to M8; he picks the final click (synthesised or sourced) by ear afterwards, so M7 does not wait for him.

### M8. Frame-rate benchmark, docs and the PR

- **Status:** todo
- **Goal:** `make fps`, the finished docs, and the PR.
- **Plan steps:** 11, 12
- **Acceptance criteria:** AC22 (human check on the laptop's GPU), AC24
- **Demo:** `make fps` prints the average fps and slowest frame at 1280×960 and 1920×1440.
- **Done when:**
  - `make local-check`
  - the `sdlc-verifier` subagent, then the PR
- **Notes:** `make fps` runs under the exclusive CPU lock.

## Deviations from the plan

- **Added a labelled "Rating sticker" part** (the power supply's sticker is its own mesh, so AC11's sticker check has a region). Engineer decides: no.

- **In-engine suites compile in Debug, not a `Test` configuration.** GdUnit4Net's runner always runs `dotnet build --configuration Debug`, so `tests/Game` and the test packages compile into `PcShop.csproj` in every configuration except `ExportDebug` and `ExportRelease`. Exports still never contain them. Engineer decides: no.
- **GdUnit4Net 5.1.0-rc7 with adapter 3.2.0 is pinned.** Stable 5.0.0 with adapter 3.0.0 failed on 4.7.2 (the generated runner references `GdUnit4TestRunnerHost`, which 5.0.0 lacks), as the plan's risks expected. Engineer decides: no.
- **Core tests use coverlet.msbuild, not coverlet.collector,** because only coverlet.msbuild can fail the run below the 90/80 floor. Engineer decides: no.
- **`tools/fetch_godot.sh` is the one place the Godot .NET build is downloaded and checked against `SHA512-SUMS.txt`;** `make setup` and CI both call it. Engineer decides: no.
- **Tests run on the installed .NET 10 runtime** (`RollForward=Major` in `Directory.Build.props`) though the projects target net8.0, since the laptop has only the .NET 10 SDK and runtime. Engineer decides: no.
- **`ModelNames` (plan step 3) was added in M1** so the core has real code and tests for the coverage floor, and the ported `ModelsTest` uses it. M2 adds the rest of the core's model data. Engineer decides: no.

- **`PauseMenu.QuitGame` is a settable action** (default `tree.Quit()`) so the test can check Quit without ending the run. The default itself was not exercised by a test, which leaves AC6's "Quit asks the tree to quit" untested on the real path (scope.md). Decided by Claude overnight (engineering decision delegated by Kieron, 14 Dec 2026): keep the settable action, and add a test that starts the game in its own headless Godot process, opens the Esc menu, presses Quit and checks that the process exits by itself (exit code 0, within a timeout). M3 reopened for it, and repaired with `QuitProcessTest`. Engineer decides: no.

## Flaky tests

None.

## Session log

- 2026-12-14: build plan written and approved (Kieron).
- 2026-12-14: M1 done: stack switched to C#; `make local-check` green. Note: the very first `make setup` import after a fresh build once aborted at exit (core dump, rc 134) and did not repeat in 4 later runs, including from a deleted `.godot/`.
- 2026-12-14: M2 done: labelled, textured models and core `ModelData`; `make local-check` green.
- 2026-12-14: merged `origin/main` (#9: sourced assets allowed; R19, AC23 and the plan's click approach reworded, approved by Kieron in #9). Only M7's notes change; M1 and M2 are unaffected.
- 2026-12-14: M3 done: bench scene, orbit camera and Esc menu; `make local-check` green.
- 2026-12-14: M3 reopened (the default Quit action had no test), then repaired: `QuitProcessTest` plus a driver scene run the real Quit in a separate headless Godot; `make local-check` green.
