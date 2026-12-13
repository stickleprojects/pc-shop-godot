# Plan: The bench and the cover

<!-- Stage 3 (Build). Produced in plan mode against intent.md + spec.md, approved by the
engineer before any code is written. -->

Spec: ./spec.md

## Context

Change 0001 delivers roadmap M1. The spec (merged in #4, amended for C# in #6) has 19 requirements and 24 acceptance criteria. ADR 0001 (#5) decided that all game code is C# with the Godot .NET build: a plain core with no Godot references, tested fast with xUnit and coverlet, under a thin Godot layer with in-engine tests.

Today the repo has:
- the models (`case_at_desktop`, `cover`, `screw_m3`, `bench`), built from code by `tools/make_models_blend.py` and exported by `tools/export_gltf.py`;
- a stub `scenes/main.tscn`;
- project settings for 640×480 with integer scaling;
- two GDScript gdUnit4 suites.

This plan switches the stack, then builds the bench, the look, the hover labels, the screwdriver, the screws and tray, and the cover. It is large, so `/sdlc-build` writes a build.md with one milestone per session. The first milestone is the stack switch.

## Approach

- **Solution layout:**
  - `PcShop.sln`.
  - `PcShop.csproj` (`Godot.NET.Sdk/4.7.2`, at the root beside `project.godot`): the Godot layer, in `src/Game/`.
  - `src/Core/PcShop.Core.csproj` (net8.0, **no Godot reference**): rules, state and maths.
  - `tests/Core/PcShop.Core.Tests.csproj`: xUnit plus coverlet.
  - `tests/Game/`: in-engine GdUnit4Net suites, compiled into `PcShop.csproj` only under a `Test` build configuration, so exports never contain them.
  - `PcShop.csproj` removes `src/Core/**` and `tests/**` from its compile glob, and references the core as a project.
  - `Directory.Build.props` turns on `Nullable`, `TreatWarningsAsErrors` and the .NET analysers for every project.
- **Core (`PcShop.Core`):**
  - `ModelNames` maps Godot's underscore names to the dotted names (`screw_M3_01` ↔ `screw.M3.01`).
  - `ModelData` parses and validates the extras as plain C# values. It returns clear errors for missing or malformed data.
  - `OrbitView` holds yaw, elevation and zoom with their clamps, and the eye position.
  - `ScrewState` holds hold progress over a configured duration (1.0 s by default, kept between 0.8 s and 1.2 s), with the screw's turn and withdrawal growing as it goes; it keeps progress on release, and knows when the screw is out.
  - `Tray` holds the count, from 0 to 5.
  - `CoverState` is the state machine: `Locked`, then `On` (slides up to `cover.travel`), then `Aside`, and back.
  - `PartLabels`, and the palette maths used by the LUT test.
  - A test checks that `PcShop.Core`'s assembly references no Godot assembly (ADR 0001's rule).
- **Model data, not code:** positions come from the glTF files. Blender custom properties export as glTF extras (`export_extras=True` is already set), and Godot imports them as node metadata. Already there: `view.closed` on the case (eye minimum, maximum and start in degrees, zoom-out and zoom-in in metres) and `screw.M3.01`–`05`. Added in this change:
  - `label` on each hoverable part;
  - `cover.travel` on the cover;
  - an empty `place.cover_aside` on the bench;
  - a plain backdrop wall in the bench model.

  The format is written down in `docs/model-data.md`.
- **Models** stay built by `tools/make_models_blend.py` in headless Blender, then re-exported. The case's single mesh is split into labelled child meshes:
  - the front panel's power switch, reset button (added), turbo button (added), LEDs and key lock;
  - the 5.25-inch bays and the 3.5-inch bay;
  - the front vents and the slot covers;
  - the keyboard socket and card bracket connectors;
  - the power supply's fan and vents.

  Small pixel textures (vent slots, slot-cover ribs, the screw head's cross, and the power supply's rating sticker, our own design with no brand) are painted procedurally in the script as images and packed into the `.glb` files.
- **Renderer: Compatibility (OpenGL 3).** Decided by Kieron in planning: CI's xvfb and Mesa software rendering then draw the same pipeline players get.
- **The look:**
  - The root viewport stays 640×480 with `viewport` stretch and integer scaling. The window minimum is 1280×960.
  - A top `CanvasLayer` draws a full-screen `ColorRect` with `shaders/retro_post.gdshader` (a Godot shader file, not GDScript), reading the screen texture. The layer sits above the UI, so the whole frame is quantised.
  - The mode is set by the project setting `pc_shop/look/colour_mode`:
    - `palette` maps through a 32³ lookup texture that `tools/make_palette_lut.py` precomputes from `assets/palette/palette.gpl` (256 colours);
    - `posterise` cuts each channel to `pc_shop/look/posterise_levels` levels.
  - One shadowed key light and one fill light without shadows.
- **Outlines:**
  - Each part mesh gets an inverted-hull `next_pass` material, `shaders/outline.gdshader`: it grows along the normal, culls front faces and is near-black.
  - While a drag is in progress, the hull pass is hidden, and it comes back when the drag ends.
  - The hover highlight is the same hull in a highlight colour.
- **Picking:** each labelled mesh gets a `StaticBody3D` with a trimesh collision shape at load. The ray comes from `Camera3D.ProjectRayOrigin` and `ProjectRayNormal`, through `IntersectRay`, and walks up to the nearest node with a `label`.
- **Camera:** a turntable node turns the case (yaw). The camera sits on `OrbitView`'s arc and calls `LookAt` on the case every frame. Turning never moves the camera.
- **Click sound:** `tools/make_click.py` synthesises candidate WAVs with the Python standard library, and candidates may also be sourced from the internet under a licence that allows their use in the game. Kieron picks one by ear, and only that one is committed, with a provenance note in `assets/sounds/README.md`: how and by whom it was made, or for a sourced sound its source URL, author and licence; and that it is not from an existing game.
- **Esc menu:** a `CanvasLayer` with `ProcessMode = Always`, offering Resume and Quit. While it's open, `GetTree().Paused` is true.
- **Build or adopt:**
  - The orbit camera, picking, outline and post-process are each small on top of Godot's built-ins. No widely used add-on fits a fixed 640×480 scene better.
  - The test frameworks are adopted, not built: xUnit, coverlet and GdUnit4Net (Kieron's choice in planning). GdUnit4Net brings the scene runner with simulated mouse and keys.
  - Formatting and lint use `dotnet format` and the .NET analysers.

## Steps

1. **Stack switch** (first milestone).
   - Add `PcShop.sln`, `PcShop.csproj`, `src/Core/`, `tests/Core/`, `tests/Game/`, `Directory.Build.props`, `.editorconfig` and `global.json`.
   - Add `config/features` `"C#"` to `project.godot`, and commit the stray section reorder that's in the working tree.
   - Remove `addons/gdUnit4/` and `test/*.gd`, porting `test_models` and `test_project_settings` to C# in-engine suites.
   - **Makefile:** `setup` checks the Godot .NET build (`GODOT` points at it) and the .NET SDK, and imports. `fmt` and `lint` run `dotnet format` (and `--verify-no-changes`). `test` runs core xUnit plus coverlet with the 90/80 floor, then the in-engine suites. `check` keeps `lint test validate exec-bits` and gains `frames`.
   - `.github/actions/setup-stack/action.yml`: download the Godot 4.7.2 .NET build, checked against `SHA512-SUMS.txt`; install the .NET SDK and `xvfb` with Mesa; drop gdtoolkit. The `commit` needs-level installs only the SDK, for `dotnet format`.
   - **Docs:** CLAUDE.md (C#, `dotnet format`, the commands table, the Godot .NET build) and README (tech stack, building and testing, the IDE note: Rider or VS Code, with the Godot .NET build).
   - Pin GdUnit4Net: try stable 5.0.0 on Godot 4.7.2 first, then 5.1.0-rc7, with a smoke suite that loads `main.tscn` and simulates a key. Record which one in the README.
2. **Models** (`tools/make_models_blend.py`, `tools/export_gltf.py`, `assets/models/*`): split the case into labelled parts, add the reset and turbo buttons, the textures, `cover.travel`, `place.cover_aside` and the backdrop; rebuild and re-export. Test that every labelled part and its extras import, and that the `.glb` files reference textures.
3. **Core model data** (`src/Core/ModelNames.cs`, `ModelData.cs`, `docs/model-data.md`, `tests/Core/ModelDataTests.cs` with valid and invalid fixtures).
4. **Bench scene and camera** (`scenes/main.tscn`, `src/Game/Bench.cs`, `src/Game/CameraRig.cs`, `src/Core/OrbitView.cs`, plus core and in-engine tests): R1–R3, AC1–AC5.
5. **Esc menu** (`scenes/pause_menu.tscn`, `src/Game/PauseMenu.cs`): R4, AC6.
6. **Look** (`project.godot`: the Compatibility renderer and the window minimum; `shaders/retro_post.gdshader`, `shaders/outline.gdshader`, `src/Game/RetroLook.cs`, `tools/make_palette_lut.py`, `assets/palette/`): R5–R9.
7. **Hover labels** (`src/Game/PartPicker.cs`, `scenes/hud.tscn`, `src/Core/PartLabels.cs`): R10, AC13 in all three states, with a pixel font at 640×480.
8. **Tool bar, screwdriver, screws, tray** (`src/Game/Toolbar.cs`, `Screwdriver.cs`, `ScrewView.cs`, `TrayView.cs`, `src/Core/ScrewState.cs`, `Tray.cs`): R11, R12, R16, R17.
9. **Cover and click** (`src/Game/CoverView.cs`, `src/Core/CoverState.cs`, `tools/make_click.py`, `assets/sounds/`): R13–R15, R19. Kieron picks the click by ear.
10. **Frame checks:**
    - A `frames` target in the Makefile runs the in-engine frame suites under `xvfb-run -a` with `--rendering-driver opengl3`. Locally it runs through `~/.local/bin/heavy`.
    - The suites cover AC7–AC13's pixel checks.
    - AC9's comparison frames go to `reports/frames/`, which CI already uploads.
11. **Frame-rate benchmark** (`src/Game/FpsBench.cs`, a scene run by `make fps`): a scripted orbit and zoom at 1280×960 and 1920×1440 that prints the average fps and the slowest frame. Run on the laptop's GPU under the exclusive lock.
12. **Docs:** README status, controls, the colour-mode setting, `make frames` and `make fps`.

## Verification

- **Definition of done:** Any code, UI, Data or schema
- **Any code:**
  - Every behaviour has a test that fails without it: xUnit for the core, in-engine GdUnit4Net for the Godot layer.
  - `make lint` runs `dotnet format --verify-no-changes`, and warnings are errors, on all our C#.
  - The core's coverage floor is 90% of lines and 80% of branches, enforced by coverlet in `make test`. The Godot layer is a descope (below).
  - The Python tool scripts are small and checked by running them in the steps that use them.
- **UI:** behaviour is tested through simulated mouse and keys in GdUnit4Net's scene runner, reading what's shown (the label, the tray count, the menu). Readability: AC13 checks a glyph height of at least 8 px, and a frame check checks label contrast of at least 4.5:1 against the background.
- **Data or schema:** `docs/model-data.md` defines the extras and named points, and `ModelData` validates them. Fixtures cover valid and invalid models. No data exists in an old shape, so nothing needs migrating.

| AC | Test (`make check` unless noted) | Expected |
|---|---|---|
| AC1 | `tests/Game/BenchSceneTest.cs` | case, cover, five screws, bench and camera facing the case; the case's lowest point within 1 mm of the bench top; cover and screws children of the case |
| AC2 | `tests/Game/CameraTest.cs::Turn` + `tests/Core/OrbitViewTests.cs` | yaw follows the drag; bench, backdrop and camera position unchanged; camera faces the case |
| AC3 | `CameraTest.cs::ElevationClamps` | stops at 0° and at the model's maximum; faces the case at every step |
| AC4 | `OrbitViewTests.cs::LimitsFromData` (fixture) + `tests/Core/NoLiteralsTests.cs` | the clamp follows the fixture; no literal limits in the `.cs` files |
| AC5 | `CameraTest.cs::Zoom*` | wheel, `+`/`-` and right-drag move the zoom and clamp at both limits; faces the case throughout |
| AC6 | `tests/Game/PauseMenuTest.cs` | Esc pauses and shows Resume and Quit; Esc or Resume unpauses; Quit asks the tree to quit |
| AC7 | `tests/Game/LookTest.cs` + `tests/Game/Frames/ScalingTest.cs` (`make frames`) | minimum window 1280×960; at 1280×960 and at 1920×1440 the viewport is 640×480 and the scale is an integer, nearest-neighbour; exact 2×2 blocks at 1280×960 and exact 3×3 blocks at 1920×1440 |
| AC8 | `Frames/ColourModesTest.cs` | palette mode: ≤ 256 colours, all in the table; posterise mode: ≤ levels per channel; one setting switches |
| AC9 | `Frames/ColourModesTest.cs` | `reports/frames/closed_case_palette.png` and `…_posterise.png` uploaded by CI |
| AC10 | `LookTest.cs` + `Frames/ShadowsTest.cs` | one shadowed key and one fill; the case's shadow on the bench and the cover-edge shadow darker than the lit area beside them |
| AC11 | `tests/Game/ModelsTest.cs` + `Frames/TexturesTest.cs` | `.glb` files reference images; vents, slot covers, screw heads and the sticker each show more than one colour |
| AC12 | `Frames/OutlinesTest.cs` | near-black silhouette pixels when still; outlines off during a drag and back after |
| AC13 | `tests/Game/HoverTest.cs` + `Frames/LabelTest.cs` | in each of the three states (no tool, screwdriver, after the Esc menu), every listed part's highlight hull is on and its name shown while hovered, and both go off when the pointer leaves; hidden over the bench; glyphs ≥ 8 px; contrast ≥ 4.5:1 |
| AC14 | `tests/Game/ToolbarTest.cs` | tool bar top left; with the screwdriver, a screw highlights and the case body doesn't |
| AC15 | `tests/Game/ScrewsTest.cs` + `tests/Core/ScrewStateTests.cs` | the configured hold is between 0.8 s and 1.2 s (1.0 s by default); with the screwdriver, the screw's rotation and withdrawal increase at points during the hold, and a full hold undoes it and the tray goes up by 1; a half hold keeps its progress; with no tool, a hold does nothing |
| AC16 | `ToolbarTest.cs::Tray` | tray bottom right; count 0–5 |
| AC17 | `tests/Game/CoverTest.cs::Locked` + `tests/Core/CoverStateTests.cs` | no net move; shake started; click played |
| AC18 | `CoverTest.cs::SlideOff` | follows the drag; ends at `place.cover_aside`, clear of the case |
| AC19 | `CoverTest.cs::PutBack` | slides back; five holds bring the tray to 0; a hold with an empty tray does nothing |
| AC20 | `ScrewsTest.cs::DragEmptyTurns` | a drag on empty space turns the view; a drag from a screw doesn't |
| AC21 | `ScrewsTest.cs::PointsFromModel` + `NoLiteralsTests.cs` | screws at the named points; a moved fixture point moves the screw; no literal coordinates |
| AC22 | `make fps` on the laptop's GPU (human check) | average ≥ 60 fps, no frame over 25 ms, at both sizes |
| AC23 | `CoverTest.cs::ClickSound` + `assets/sounds/README.md` | plays on the locked drag; under 1 s; provenance recorded (made: how and by whom; sourced: URL, author, licence) and not from an existing game (picked by ear, licence checked: human check) |
| AC24 | `make check` | exits 0 |
| Core rule | `tests/Core/NoGodotReferenceTests.cs` | `PcShop.Core` references no Godot assembly |

## Risks

- **GdUnit4Net and Godot 4.7.2:** stable 5.0.0 predates 4.7, and 5.1.0-rc7 targets it. Step 1's smoke suite settles which one is pinned. If neither works, stop and ask before falling back to another runner.
- **Godot's import of glTF extras:** if 4.7 drops extras for some node types, a small `GLTFDocumentExtension` copies them. Step 2's test finds this before anything relies on it.
- **Frame checks under llvmpipe** may be slow or differ slightly between Mesa versions. They count colours and compare regions with a tolerance, never against exact reference images.
- **`make test` time:** ADR 0001 revisits the decision past 2 minutes. In-engine suites share one Godot process per run.
- **Inverted-hull outlines** draw silhouettes and creases, not every internal edge. That's enough for R9.
- **Shadows at 640×480** with Compatibility may need bias and resolution tuning by eye.
- **CI change:** `.github/actions/setup-stack/action.yml` changes, so the PR needs Kieron's CI approval.
- Architecture decision needed: use the Compatibility (OpenGL 3) renderer instead of Forward+ (no ADR). Decision: Kieron, 2026-12-14: Compatibility, so CI's software renderer draws the same pipeline players get.
- Architecture decision needed: use GdUnit4Net for in-engine C# tests (no ADR). Decision: Kieron, 2026-12-14: GdUnit4Net, pinned to the version that passes the 4.7.2 smoke suite. Core tests use xUnit and coverlet (ADR 0001).

## Descopes

- Descope: no line coverage for the Godot layer (`src/Game/`) because its tests run inside Godot, where coverlet can't measure; every behaviour there is still tested in-engine, and the core has a 90% line / 80% branch floor. Approved: Kieron, 2026-12-14.
- Human check: run `make fps` on the laptop's GPU, under the exclusive CPU lock, at 1280×960 and 1920×1440, and confirm an average of at least 60 fps with no frame over 25 ms (AC22) because CI's runners have no GPU. Approved: Kieron, 2026-12-14.
- Human check: listen to the click candidates (synthesised or sourced) and pick the one that sounds right, and for a sourced one confirm its licence allows use in the game (R19, AC23) because whether a sound is right, and whether a licence fits, can't be judged by a test. Approved: Kieron, 2026-12-14.
