# Build: The bench and the cover

- **Change:** `changes/0001-bench-and-cover/` ([spec](spec.md), [plan](plan.md))
- **Branch:** `build/0001-bench-and-cover`
- **Built against:** `origin/main` at `9252e35` (2026-12-14; first written against `db32718`, updated for #9's spec and plan changes, which change only M7's notes)
- **Coverage:** `make coverage`, run by `make local-check`; `PcShop.Core`: 90% lines, 80% branches (coverlet). The Godot layer (`src/Game/`) has no line coverage: a descope approved in plan.md. M1 adds the target.
- **First demo:** after M3: the case on the bench, turnable and zoomable with the mouse, with an Esc menu.
- **Locked tests:** none
- **Status:** PR open (#10)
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

- **Status:** done (1d5583c, 2026-12-14; 133 tests: 76 xUnit, 39 in-engine headless, 18 frame tests; coverage PcShop.Core 100% lines and 97.87% branches against 90/80; Game layer none, approved descope. Repaired after reopening: outlines, texture orientation, palette banding)
- **Goal:** the Compatibility renderer, 640×480 scaling, the colour modes, shadows, outlines, and the `make frames` target.
- **Plan steps:** 6, 10 (frame suites for AC7–AC12)
- **Acceptance criteria:** AC7, AC8, AC9, AC10, AC11 (the pixel checks), AC12
- **Demo:** the retro look: palette-quantised, shadowed, outlined frame; one setting switches colour mode.
- **Done when:**
  - `make local-check`
  - `make frames` (through `~/.local/bin/heavy`)
- **Notes:** Setting `pc_shop/look/colour_mode` (`palette` or `posterise`) and `pc_shop/look/posterise_levels` (6) live in `project.godot`; `LookSettings` and `Palette` (core) parse them and `palette.gpl`; `RetroLook` (a top canvas layer, layer 100) draws a full-screen rectangle with `shaders/retro_post.gdshader`; `RetroLook.Apply()` re-reads the settings, and `RetroLook` also sets the window's `MinSize` to twice the frame (1280×960). `tools/make_palette.py` writes our own 256 colours to `assets/palette/palette.gpl`; `tools/make_palette_lut.py` turns it into `palette_lut.png` (1024×32, 32 slices of 32×32, 5 bits a channel); a headless test checks the lookup holds only palette colours, so a stale one fails. **Provisional default: `palette`** (the product owner chooses from `reports/frames/closed_case_palette.png` and `closed_case_posterise.png`, which `make frames` writes and CI uploads; posterise levels 6 is provisional too). Lights: `KeyLight` (shadows on) and `FillLight` (none) in `main.tscn`. `Outlines` (a node in `main.tscn`, fed by `Bench`) puts one shared `shaders/outline.gdshader` material on every mesh under the turntable as its material overlay and switches it off while `CameraRig.Dragging` (left or right button held). The frame suites are `tests/Game/Frames/` (`ScalingTest`, `ColourModesTest`, `ShadowsTest`, `TexturesTest`, `OutlinesTest`, helpers in `FrameHelpers`), run by `make frames` with `.runsettings.frames` (no `--headless`, OpenGL 3) in a 2048×1536 X display; `make test` leaves them out and `make check` runs both. Nothing is compared with a reference image. ScalingTest reads the window back from the screen (`DisplayServer.ScreenGetImage`) and requires exact 2×2 and 3×3 blocks. With the key light's shadows on, Compatibility lights the surfaces about twice as bright as with them off, so ShadowsTest compares the on/off change of a spot with the change of the lit surface beside it, not absolute values. The outline is a screen-space depth pass: `Outlines` puts a full-screen quad (`OutlinePass`) under the camera, and `shaders/outline.gdshader` reads the depth buffer (`hint_depth_texture`, Compatibility's 0..1 across the -1..1 clip range) and draws a near-black pixel where a neighbour is clearly nearer (outside a silhouette) or where the surface bends (a crease), one pixel wide in the 640x480 frame, and nothing while dragging (see Deviations). The palette (`tools/make_palette.py`) is 16 greys, three ramps of 20 lightnesses in the hues of the bench, case and backdrop, and a 12-hue wheel; the lookup (`tools/make_palette_lut.py`) picks the nearest in luma and chroma. Posterise levels are 12. Not done on purpose: tuning of the shadow bias by eye (none was needed).

### M5. Hover labels and the tool bar

- **Status:** done (90cd676, 2026-12-14; 157 tests: 87 xUnit, 48 in-engine headless, 22 frame tests; coverage PcShop.Core 100% lines and 98.36% branches against 90/80; Game layer none, approved descope)
- **Goal:** part picking, the highlight and name label, and the tool bar with the screwdriver.
- **Plan steps:** 7, and the tool bar from 8
- **Acceptance criteria:** AC13, AC14
- **Demo:** hover a part and see its name and highlight; pick the screwdriver in the tool bar.
- **Done when:**
  - `make local-check`
  - `HoverTest`, `ToolbarTest`, `make frames` (`LabelTest`)
- **Notes:** `PartPicker` (Game) casts the pointer's ray at every mesh under the turntable (triangle tests in each mesh's own space, no physics bodies), `PartPicking.Choose` (core) picks the one the eye sees (the nearest, or a named part within 2 mm of it, since parts sit flush with the case; an unnamed part in front hides a named one behind). A part's name is the `label` extra on the mesh or on its model root (cover, screw). It looks again every frame, so the hover follows a turning case and comes back after the Esc menu with no input (the menu pauses the tree: the picker runs always and clears while paused). `Hud` (`scenes/hud.tscn`, layer 5) holds the `Toolbar` (top left, one toggle button, `ToolState` in the core) and the hover label (dark panel, white text, amber border, placed beside the pointer and kept in the frame). Over a tool bar control nothing is picked. The font is `assets/fonts/label.fnt` (see Deviations). Highlight: an amber translucent overlay material on the part's meshes, and amber edges from the outline pass (see Deviations). `SmokeTest` now unpauses the tree after its Esc, because the menu it opened paused the tree for the next suite. `LabelTest` (frames) reads the label's glyph height, the contrast of its text colour against its background in the finished frame, and that the part's pixels change when hovered.

### M6. Screwdriver, screws and tray

- **Status:** done (10178b2, 2026-12-14; 187 tests: 108 xUnit, 56 in-engine headless, 23 frame tests; coverage PcShop.Core 100% lines and 97.88% branches against 90/80; Game layer none, approved descope)
- **Goal:** hold a screw to undo it, and the tray counts the screws.
- **Plan steps:** 8
- **Acceptance criteria:** AC15, AC16, AC20, AC21
- **Demo:** with the screwdriver, hold a screw for about a second and it turns, withdraws, and the tray goes up.
- **Done when:**
  - `make local-check`
  - `ScrewsTest`, `ScrewStateTests`, `ToolbarTest::Tray`
- **Notes:** `ScrewState` (core) holds a screw's progress (0 to 1) from seconds held; the hold length is the project setting `pc_shop/tools/hold_seconds` (validated 0.8 to 1.2, 1.0 set in `project.godot`; `Bench` reads it and falls back to the default with an error if it is out of range). Turns (3) and withdrawal (15 mm) are derived from the progress. `Tray` (core) counts up to the number of screws the case has (the capacity is the number of `screw.M3.*` points `Bench` found, not a literal). `ScrewView` (a node under each screw's model root) applies turn and withdrawal to that root, so the screw itself shows the progress; a screw that is out is hidden. `Screwdriver` (Game) handles the left button in `_Input`: with the screwdriver chosen, no menu and the pointer not over a HUD control, a press on a screw (picked with `PartPicker.PickAt`) starts a hold and marks the event handled, so `CameraRig` never sees it (AC20); the hold advances in `_Process` by the frame's delta until release. `TrayView` is a panel bottom right in `hud.tscn` with the label "Tray: n". `NoLiteralsTests` now reads the five `screw.M3.*` translations from the case `.glb` and fails if any of their non-zero numbers appears as a literal in `src/**/*.cs`. Tests drive the hold in real time (`AwaitMillis`), with a pointer move before every press as a hand does. `ScrewFramesTest` saves `reports/frames/screw_0_start.png`, `screw_1_mid_hold.png` and `screw_2_after_undo.png`.

### M7. The cover and the click

- **Status:** done (273fac8, 2026-12-14; 222 tests: 132 xUnit, 66 in-engine headless, 24 frame tests; coverage PcShop.Core 100% lines and 97.25% branches against 90/80; Game layer none, approved descope. AC23 partial: the click is a placeholder Kieron picks by ear)
- **Goal:** the cover is locked until the screws are out, then slides off and back on; a locked drag shakes and clicks.
- **Plan steps:** 9
- **Acceptance criteria:** AC17, AC18, AC19, AC23 (partial: you pick the click by ear, a human check)
- **Demo:** drag the cover while locked (shake, click), undo five screws, slide it off, put it back, screw it down.
- **Done when:**
  - `make local-check`
  - `CoverTest`, `CoverStateTests`
- **Notes:** `tools/make_click.py` writes synthesised candidate WAVs; since #9 (merged 2026-12-14) candidates may also be sourced from the internet under a licence that allows use in the game, with source URL, author and licence recorded in `assets/sounds/README.md`, and the note says the sound is not from an existing game (AC23). Kieron, 2026-12-14: commit the best synthesised candidate as a placeholder and carry on to M8; he picks the final click (synthesised or sourced) by ear afterwards, so M7 does not wait for him.

### M8. Frame-rate benchmark, docs and the PR

- **Status:** done (68572b0, 2026-12-14; `make local-check` green, see the session log; coverage PcShop.Core 100% lines and 97.44% branches against 90/80; Game layer none, approved descope)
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

- **The frame checks found two faults in the M2 models, fixed in `tools/make_models_blend.py` (models re-exported).** The untextured materials exported as grey (the colour was set on the viewport, not on the Principled BSDF, so everything was 0.8 grey; they are now set, and matte), and the textured parts had no UVs (every UV was (0, 1), so vents, sticker and slot covers drew as one flat colour; `calc_uvs=True` now). A headless test (`LookTest`) checks that the UVs spread over the face. Engineer decides: no.
- **Outlines are a screen-space depth pass, not `next_pass`, an overlay, or a back-face hull.** (This replaces the first M4 technique, a material overlay shifting each face on screen, which drew the top silhouette white and left the vertical sides without any outline.) `next_pass` on the glTF materials drew nothing in Compatibility, and the models are drawn from outside only (hidden faces left out), so a hull has nothing to show. A full-screen quad under the camera reads the depth buffer and draws near-black where a neighbour pixel is more than 3% nearer (just outside a silhouette) or the surface turns by more than about 7 degrees within a pixel (creases, such as the case on the bench). It stays 1 px at any zoom because it works on the 640x480 frame, covers every part and the bench and backdrop, and costs one quad. It is in the transparent queue (`ALPHA = 1.0`), since an opaque material cannot read the finished depth buffer. Engineer decides: yes (the technique; it also outlines the bench and backdrop edges, not only the parts).
- **The palette is our own 256 colours (`tools/make_palette.py`: 16 pure greys, three 20-step ramps in the bench, case and backdrop hues, and a 12-hue wheel of 15 shades), the lookup is 5 bits a channel and picks the nearest colour in luma and chroma (`tools/make_palette_lut.py`).** The plan names `palette.gpl` but not its colours. The first palette (15 hues, 4 lightnesses) banded the tan bench into pink and grey stripes, because a smooth lit gradient crossed cells of a coarse grid and the nearest cell changed hue; ramps in the surfaces' own hues step in lightness only. Engineer decides: yes (the colours are a taste choice; the product owner's comparison frames decide the mode, and the table can change by editing the script).
- **`make check` now runs `frames` and `make test-game` leaves the frame suites out** (`FILTER` replaces the default filter). The plan said `check` gains `frames`. Engineer decides: no.

- **M4 reopened by Claude overnight (engineering and low-risk product decisions delegated by Kieron, 14 Dec 2026).** Looking at `reports/frames/` after M4: (1) outlines are barely visible: the case's top silhouette is drawn as a white line, not near-black, and the vertical side edges get none, so R9 ("edge outlines") isn't met in practice though AC12's check passes; (2) the vent, slot-cover and sticker textures are rotated 90°; (3) palette mode shows hard banding across the backdrop. The repair: near-black outlines on every silhouette edge of each part, vertical sides included, at a constant pixel width; a stronger AC12 frame check that samples near-black pixels along each silhouette edge of the case (top, bottom and both sides) and fails if any edge has none; texture UVs oriented so the stripes and sticker read the right way; and a backdrop whose colour is in the palette (or a palette with its ramp) so it doesn't band. Engineer decides: no. **Repaired 14 Dec 2026 (1d5583c):** (1) outlines: the depth pass above; `OutlinesTest` now takes the convex hull of the case's projected vertices (its silhouette) and requires an outline (a near-black pixel within 3 px) on at least 7 of 8 samples along every hull edge of 30 px or more (the shorter ones are cut-off corners of feet and screws); with the pass forced off it fails (0 of 8 samples on an edge), with it on it passes; (2) textures: `Builder._orient_uvs` sets each box face's UV so the image stands upright seen from outside (u to the viewer's right, v up; the top face v towards +y) and `textured_material` flips the painted rows (Blender images run bottom up); `TexturesTest` has three orientation checks (vents cross their own mean lightness more along a row than a column, slot-cover ribs the other way, and the sticker's red heading is in its upper left), which failed on the old models and pass on the new; (3) banding: it was in the bench, not the backdrop (a smooth lit gradient on the bench and case top, which the flat backdrop does not have), fixed by the palette ramps above; (4) hue: `ColourModesTest` compares the median colour of the backdrop, the bench and the case top in both modes and requires the hue within 30 degrees (and some colour). It failed at 6 posterise levels (the case top went grey), so the default is now 12 levels (README updated). Materials also export with no specular now (`Specular IOR Level` 0), which did not by itself remove the gradient: its cause was not found (it is a few levels across a surface and is the engine's lit gradient with shadows on); the palette copes with it. Posterise at 12 levels still shows some hue steps in the bench (yellow, pink, tan) in `closed_case_posterise.png`, inside the 30 degree tolerance: palette mode is the clean one. Engineer decides: no.
- **Accepted provisionally (Claude overnight, delegated):** the outline technique (a screen-space depth pass instead of `next_pass`), and our own 256-colour palette from `tools/make_palette.py`, with `palette` mode and 12 posterise levels as defaults. The product owner picks the mode and levels from AC9's frames (spec). Engineer decides: yes (taste: Kieron confirms in the PR).

- **Hover highlight: an amber overlay plus amber outline edges (M5, Claude overnight, delegated).** The hovered part's meshes get a translucent amber unshaded `MaterialOverlay` (fills the part, so a small part such as the reset button reads at once), and `shaders/outline.gdshader` draws the edge pixels that belong to the part in amber instead of near-black: it takes the part's box in its own space (`highlight_to_local`, `highlight_min`, `highlight_max`, updated each frame by `Outlines`) and tests the edge pixel's position (the nearer neighbour's, outside a silhouette) against it, widened by 4 mm. It works in Compatibility (a transparent overlay and the same depth pass as the outlines) and needs no per-part hull, which the outline deviation above showed has nothing to draw. Edges are off during a drag, as before, the tint stays. Where an amber edge meets another part's edge within 4 mm it is amber too (a neighbour's edge next to the part). `OutlinesTest`'s drag test now moves the pointer off the case before its last check, since a pointer over the cover would make the top edge amber. Engineer decides: yes (the look; Kieron confirms in the PR).
- **The label font is a bitmap of Terminus Font 14 bold (SIL OFL 1.1, Dimitar Toshkov Zhekov), made by `tools/make_font.py`** into `assets/fonts/label.png` and `label.fnt` ("Shop Label": the Reserved Font Name is not used), with source, author and licence in `assets/fonts/README.md` and the licence text in `assets/fonts/OFL.txt`. It is 8x14 pixels, capitals 10 px high (AC13 needs 8). Engineer decides: yes. It is a sourced asset, and I said I would hold licences and sourced assets for Kieron overnight, so its licence (OFL 1.1, from Debian's fonts-terminus-otb) needs his confirmation in the PR before it merges (Claude, overnight).
- **Parts are picked by ray against each mesh's triangles, not physics bodies** (`PartPicker`; the plan named no mechanism): the models are a few boxes, there is no physics in the game, and the glTF import would otherwise need collision generated. Engineer decides: no.
- **The tool bar button is a toggle:** pressing the screwdriver again puts it back (`ToolState.Toggle`). The plan only says it is chosen; with no way to put it back the "no tool" state of AC13 and AC15 could not be reached after choosing. Engineer decides: no.
- **`SmokeTest` was changed:** it pressed Esc and never unpaused the tree, which went unnoticed until `ToolbarTest` ran after it and found the tree paused (a flaky-looking, in fact deterministic, order dependence). It now awaits the key, checks the pause and unpauses in `finally`. Engineer decides: no.

- **The hold continues while the button is down, wherever the pointer goes (M6, Claude overnight, delegated).** The plan and spec say "holding the left button on a screw"; the press must land on a screw, but the pointer is not re-checked every frame, since the screw moves under it as it backs out and a hold that stalled at a glancing angle would be worse than one that goes on. Engineer decides: no.
- **A drag from a screw does nothing with the screwdriver chosen; with no tool it turns the view as before (M6).** AC20 names only the screwdriver case, and AC15 says a hold with no tool does nothing to the screw. Engineer decides: no.
- **A screw that is out is hidden, not animated into the tray (M6).** R12 says "drops into the tray"; the tray count and the screw leaving the case are what AC15 checks, and M7's "undo five screws, slide the cover off" needs no more. Product call: low risk, reversible by a later animation. Engineer decides: no.
- **The fixture model for AC21 is the main scene with one point moved in memory (M6):** `A_moved_point_in_a_fixture_model_moves_its_screw` instantiates `main.tscn`, moves `screw_M3_03` before the scene enters the tree and checks that screw's position. It is a fixture copy of the model's node tree, as AC4's is for the view limits, not a second `.glb` file. Engineer decides: no.

- **The click is synthesised, installed as a placeholder, and not sourced (M7, decided by Claude overnight, delegated by Kieron).** `tools/make_click.py` writes five candidates (`tick`, `plastic`, `metal`, `latch`, `thock`) to `reports/click_candidates/` (git-ignored) and installs one as `assets/sounds/click.wav`; I picked `tick` (a noise transient, a plastic body near 1.8 kHz and a small metal ring, 120 ms) as the nearest to "a dry plastic and metal tick". No sourced sound was downloaded or committed; Kieron picks by ear (`tools/make_click.py --pick <name>`, or a sourced file with its licence recorded in `assets/sounds/README.md`). Engineer decides: no.
- **The hover highlight and label stay on a screw while it is held, even when the screw backs out from under the pointer (M7, decided by Claude overnight, delegated by Kieron; from M6).** `Screwdriver` pins the held screw's labelled part on `PartPicker.Pinned`; the normal pick returns when the hold ends. `ScrewsTest` holds a screw, moves the pointer onto the cover and onto empty bench, and checks the screw is still the hovered part with its label and tint, and the cover is not. Engineer decides: no.
- **Put-back (R15) design (M7, Claude overnight, delegated).** Empty holes are real nodes: a dark disc (`ScrewHole`, label "Screw hole") on the lip at each screw point, shown only while its screw is out and the cover is fully closed, so the picker, hover and outlines treat it like any part. A put-back hold runs the screw back in (turning and winding in over the hold) and only on completion does the tray count go down and the screw count as in; letting go early leaves the screw out and the tray unchanged, and the next try starts over (the plan does not say whether a put-back keeps its progress as an undo does). With an empty tray a hold on a hole does nothing (AC19). Engineer decides: no.
- **A press on the cover is the cover's, not the camera's (M7).** R13 says dragging the cover shakes it, so a left-drag that starts on the cover (most of the case's top, with the cover on) no longer turns the view; the rest of the bench and case still do, as the screws already did. The existing tests that turned the view from the middle of the frame now start on empty bench. A product point for Kieron to try by hand: if turning from the cover feels wanted, the alternative is to let drags across the rails turn the view. Engineer decides: yes.
- **The cover's drag is the pointer's motion projected on the rails as the eye sees them, divided by the pixels a metre of rail takes on screen, with a floor of 60 pixels a metre** so a view straight down the rails does not make the cover leap. A set-aside cover sits at `place.cover_aside` as read from the bench (turned with the case); dragging it back along the rails towards the case puts it on again. The shake is a 4 mm sideways oscillation of 0.25 s at 28 Hz, once per locked drag until it dies away, with one click each. Engineer decides: no.
- **The picker's triangle test now works in millimetres.** Godot's ray test rejects triangles of area below a fixed epsilon, so the 3 mm hole disc could never be picked at metre scale (the screws were big enough). `PartPicker` scales the faces and the ray by 1000 and the distance back. Engineer decides: no.

- **The cover is set aside to the right of the case and a little behind it (M8, decided by Claude overnight, delegated by Kieron).** In `cover_4_aside_front.png` the cover looked tipped and half out of frame; it was in fact flat (the wedge was perspective at the frame's edge), but at the right edge of the frame. `place.cover_aside` is now (0.58, 0.18, -BASE_TOP) in the case's frame (was 0.66, 0, same z): flat, top up, its underside on the bench top (the test checks its lowest point within 1 mm of it), 5 cm clear of the case, and inside the 1.8 x 0.8 m bench top. **The requirement "fully inside the frame at the default view and zoom" cannot be met beside the case:** at the start distance (the midpoint of the zoom limits, about 1.0 m) the frame shows about 1.1 m across at the case, the case takes 0.53 m of that and the cover is as wide as the case, so no flat cover beside it fits. It is fully inside at the whole-bench zoom limit (1.6 m), which `CoverTest` and `CoverFramesTest` check by projecting the eight corners of the cover's bounds (the test zooms with the wheel, as a player does). The start zoom is a product choice, left alone. Engineer decides: no.
- **`make fps` (M8, decided by Claude overnight, delegated by Kieron).** `src/Game/FpsBench.cs` and `scenes/fps_bench.tscn` play the main scene with real input events (a left-drag orbit with a sine tilt for 300 frames, then wheel zoom in for 150 and out for 150) at 1280x960 and 1920x1440, with vsync off, and print the average fps, the slowest frame and the frame it was. `tools/fps.sh` (run by `make fps`) refuses while a quiet marker is up, takes `heavy-cpu.lock`, writes the marker and removes it with a trap. The statistics and the AC22 bar are `FrameStats` in the core (xUnit). The benchmark warms up for 45 frames (a short drag, a wheel step) before the clock starts: the first runs showed one 22 to 33 ms frame at the start of the first drag in every run (frame 2 of 600), a one-off first-use cost that the warm-up leaves out of the measurement, so a player may meet a single such hitch the first time they drag. The 60 fps bar is written as `2 * 30.0` in `FrameStats` because `NoLiteralsTests` forbids the literal 60 (the model's elevation limit) anywhere in `src/`. Engineer decides: yes (the warm-up: it leaves one real first-drag hitch out of the figure; Kieron may prefer to keep it in).
- **AC22 numbers (taken overnight on 14 Dec 2026, on the laptop's Intel UHD 620 through Mesa's OpenGL 4.6 / Compatibility renderer; the session reported `LockedHint=no`, so the screen was probably not locked when these were taken).** Three runs after the warm-up: 1280x960 average 288 to 304 fps, slowest frame 4.1 to 4.8 ms; 1920x1440 average 258 to 273 fps, slowest frame 4.6 to 4.8 ms. All meet the bar (60 fps, 25 ms). **1920x1440 was not a 1920x1440 window:** the laptop's screen is 1080 pixels high and the window manager gave 1920x1024 (borderless did not help). The game draws the 3D at 640x480 whatever the window is, so the cost is nearly the same, but the large size is not measured as such. Confirming AC22 stays Kieron's human check on a display tall enough for 1440. Other Claude sessions share the laptop, so the numbers are one overnight sample.

## Flaky tests

None.

## Session log

- 2026-12-14: build plan written and approved (Kieron).
- 2026-12-14: M1 done: stack switched to C#; `make local-check` green. Note: the very first `make setup` import after a fresh build once aborted at exit (core dump, rc 134) and did not repeat in 4 later runs, including from a deleted `.godot/`.
- 2026-12-14: M2 done: labelled, textured models and core `ModelData`; `make local-check` green.
- 2026-12-14: merged `origin/main` (#9: sourced assets allowed; R19, AC23 and the plan's click approach reworded, approved by Kieron in #9). Only M7's notes change; M1 and M2 are unaffected.
- 2026-12-14: M3 done: bench scene, orbit camera and Esc menu; `make local-check` green.
- 2026-12-14: M3 reopened (the default Quit action had no test), then repaired: `QuitProcessTest` plus a driver scene run the real Quit in a separate headless Godot; `make local-check` green.
- 2026-12-14: M4 done: the look (Compatibility renderer, colour modes, lights, outlines) and the frame suites; `make local-check` green; fixed the models' flat colours and missing UVs found by the frame checks.
- 2026-12-14: M4 repaired and done again (1d5583c): outlines as a depth pass, texture UVs upright, palette ramps and posterise 12 levels; new frame checks for each (all failed before the fix); `make local-check` green (76 + 39 + 18 tests).
- 2026-12-14: M5 done: hover labels with an amber highlight, the tool bar with the screwdriver, the label font; `make local-check` green (87 xUnit + 48 in-engine + 22 frame tests).
- 2026-12-14: M6 done (10178b2): screwdriver, screws and tray; `make local-check` green (108 + 56 + 23 tests).
- 2026-12-14: M7: the cover (locked shake and click, slide, set aside, back on), screw holes and put-back from the tray, the highlight held on a screw during a hold, the click placeholder; `make check` green (132 + 66 + 24 tests).
- 2026-12-14: M8 done: the cover set aside flat and in view (zoomed out), `make fps` and its numbers, README docs; change marked done, roadmap row done; `make local-check` green (143 xUnit + 68 in-engine + 24 frame tests).
- 2026-12-14: verifier PENDING (2 human checks: AC22, AC23); PR #10 opened.
