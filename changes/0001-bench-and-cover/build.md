# Build: The bench and the cover

- **Change:** `changes/0001-bench-and-cover/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0001-bench-and-cover`
- **Built against:** `origin/main` at `db32718` (2026-12-14)
- **Coverage:** `make coverage`, run by `make local-check`; `PcShop.Core`: 90% lines, 80% branches (coverlet). The Godot layer (`src/Game/`) has no line coverage: a descope approved in plan.md. M1 adds the target.
- **First demo:** after M3: the case on the bench, turnable and zoomable with the mouse, with an Esc menu.
- **Locked tests:** none
- **Status:** draft, awaiting approval
- **Approved:** not yet

## Questions before approval

### Q1. Where does the Godot .NET build come from?

The `godot` on the laptop's PATH (`~/.local/bin/godot`, 4.7.2) is the standard build, not the .NET one, so it can't run C#. M1 needs the .NET build of 4.7.2.

- **Option A (recommended):** you install the 4.7.2 .NET build somewhere (for example `~/opt/godot-mono/`) and tell me the path. `GODOT` in the Makefile points at it; `~/.local/bin/godot` stays as it is for other projects.
- **Option B:** M1 downloads it into a git-ignored `.tools/` folder, checked against `SHA512-SUMS.txt`, the same way CI does. Nothing outside the repo changes, but it is a large download.

Recommendation: B, if you are happy with the download, as it keeps every session on the same binary. Otherwise A.

## Milestones

### M1. Stack switch to C#

- **Status:** todo
- **Goal:** the repo builds and tests as C# (core xUnit and coverlet, in-engine GdUnit4Net), with `make coverage` and `make local-check` working, and CI on the new stack.
- **Plan steps:** 1
- **Acceptance criteria:** AC24 (partial: `make check` green on the new stack), core rule (`NoGodotReferenceTests`)
- **Demo:** nothing, backend only
- **Done when:**
  - `make local-check`
  - `make test` (core xUnit with the 90/80 floor, then the in-engine smoke suite that loads `main.tscn` and simulates a key)
- **Notes:** includes pinning GdUnit4Net (5.0.0, then 5.1.0-rc7), porting the two GDScript suites, committing the `project.godot` section reorder, removing `addons/gdUnit4` and `test/*.gd`, and the CLAUDE.md and README updates. If neither GdUnit4Net version works, stop and ask.

### M2. Models and core model data

- **Status:** todo
- **Goal:** the labelled, textured models with their extras, and a validated `ModelData` in the core.
- **Plan steps:** 2, 3
- **Acceptance criteria:** AC11 (partial: `.glb` files reference images; the pixel checks come in M4)
- **Demo:** nothing, backend only (the models can be opened in Godot)
- **Done when:**
  - `make local-check`
  - `tests/Core/ModelDataTests.cs` (valid and invalid fixtures) and `tests/Game/ModelsTest.cs`
- **Notes:**

### M3. Bench scene, camera and Esc menu

- **Status:** todo
- **Goal:** the case on the bench with an orbit camera driven by model data, and the Esc menu.
- **Plan steps:** 4, 5
- **Acceptance criteria:** AC1, AC2, AC3, AC4, AC5, AC6
- **Demo:** run the game: turn the case with the mouse, zoom with the wheel, press Esc for Resume and Quit.
- **Done when:**
  - `make local-check`
  - `BenchSceneTest`, `CameraTest`, `PauseMenuTest`, `OrbitViewTests` and `NoLiteralsTests`
- **Notes:**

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
- **Notes:** `tools/make_click.py` writes candidate WAVs; the session pauses for you to choose one.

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

None yet.

## Flaky tests

None.

## Session log
