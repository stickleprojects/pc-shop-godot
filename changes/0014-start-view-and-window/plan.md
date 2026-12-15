# Plan: Fit the window to the screen, and start zoomed out on the labelled parts box

Spec: ./spec.md (checked against 360885f)

## Context

Found on 15 Dec 2026 while playing the Windows builds: a new player can't see the parts box (issue #73), and the window opens bigger than a laptop screen and can't shrink (issue #72). The game will start zoomed out on a box lettered PARTS, move in when the machine lands, and open in a window that fits.

## Decisions to check first

- **Human check:** the window in the Windows 11 VirtualBox VM (there is no Windows PC) at 100%, 125% and 150% scaling, and on the Linux laptop.
- **Human check:** how the 1 s move feels, and how easily PARTS reads.
- **Accepting the job also undoes the player's turn and tilt,** not only their zoom, so the move always ends at exactly today's start view (AC3). Chosen by Kieron, 15 Dec 2026.
- **Two descopes:** no line coverage for the Godot-layer code, and `make models-check` on the laptop only.
- **Main risk:** Godot may not scale by in-between sizes without blurring. This is tested first, in step 1.

## Approach

- **View.** `OrbitView` (`src/Core`) gains a zoomed-out start and a timed move in. Today's furthest zoom (1.60 m) already shows the whole box. Worked out from the models, the box spans x 531–627 and y 213–266 of the 640×480 picture, clear of every panel, so neither the zoom limits nor the box's place change.
- **Window.** A new Core class works out where and how big the window opens, and a small Godot node applies it. `scale_mode` changes from `integer` to `fractional`; stretch mode `viewport` and aspect `keep` give the black bars and map the pointer.
- **Lettering.** Our own 3×5 pixel letters, made as the "386 AT" badge is, on a pale plate on the front of the box. No font is used.
- **Build or adopt.** Godot's `Tween` could do the move, but what stops it has to be decided and tested in Core, where `OrbitView` already eases the view for the cover. Godot has no setting that fits a window to the usable screen. No new dependency.

## Steps

1. **Scaling and smallest size.**
   - `project.godot`: `scale_mode="fractional"`, with `aspect="keep"` and `dpi/allow_hidpi=true` written out.
   - New `src/Core/WindowFit.cs`: the smallest size (the frame itself) and the opening scale (2). They replace `LookSettings.MinimumScale` and `MinimumWindowSize`.
   - Move the smallest size from `RetroLook.cs` to a new node, `src/Game/GameWindow.cs`, in `scenes/main.tscn`.
   - Update `ScalingTest`, `LookTest`, `LookSettingsTests`, `ProjectSettingsTest`, `FpsBench` and `FpsBenchTest`.
   - If in-between sizes turn out blurred, stop and ask before going on.
2. **Opening size.**
   - `WindowFit.Opening(usable, decorations, frame)` returns the window's position and size: 1280×960 if it fits inside the usable area less the title bar and borders, otherwise the largest 4:3 size that does, never under 640×480, centred with the title bar in view.
   - If the window manager hasn't reported a title bar yet, it allows for a named height instead.
   - `GameWindow` reads the usable area and the decorations from `DisplayServer` and applies the result once, at load. `FpsBench` still sets its own sizes afterwards.
3. **Start view and move in (Core).** In `OrbitView`:
   - `StartWide()` puts the eye at the furthest zoom.
   - `MoveIn()` eases distance, tilt and turn (the shorter way round) to today's start view over `MoveInSeconds = 1.0`, with a smooth start and end.
   - A zoom, turn or tilt during the move stops it where it is. Turning still doesn't stop the cover's ease, as now.
   - If the cover's trip begins during the move, it takes over and returns to today's start view.
   - The constructor still starts at today's start view, so the existing tests keep their meaning.
4. **Start view and move in (Godot).**
   - `Bench.cs` calls `StartWide()` at load, and `MoveIn()` once, when the job goes from offered to accepted. `CameraRig` applies both.
   - With `AcceptOnReady` (the test scene) the view starts at today's start view with no move, so suites using `MainScene` are unaffected.
   - `FpsBench` sets `AcceptOnReady` on the main scene, so it measures with the machine on the bench.
   - New helper `BenchHelpers.AcceptJob` clicks Accept and waits for the move to end. `FullLoopTest` and `TicketTest` use it where they need the close view.
5. **Lettering.**
   - `tools/make_models_blend.py`: add P and S to the shared glyphs, a `paint_parts_label` texture, and a `parts_box_label` mesh under `parts_box`, with no label of its own, so hovering it still says "Parts box".
   - Regenerate `models.blend` and export. Only `parts_box.glb` and its new texture should change.
   - Update `AssetsTest` (the box's allowed materials) and `docs/model-data.md`.
6. **Docs.** README: the first job, the cover's trip, the bench controls, the content pipeline (PARTS is our own lettering), the Look row and `make fps`. `assets/LICENSE.md` already covers textures in `assets/models/`. The roadmap text is already updated; its status changes at the PR.

## Verification

- **Definition of done:** Any code, UI
- **Any code:** every new behaviour has a test below that fails without it. `make check` covers lint, format and the Core coverage floor (90% lines, 80% branches).
- **UI:** the view, hover, clicks and window are tested in engine with real input. The lettering's size and contrast are measured.

Core suites run with `dotnet test tests/Core/PcShop.Core.Tests.csproj --filter …`, in-engine ones with `make test-game FILTER=…`, and frame suites with `heavy make frames`. Each must pass.

| Criterion | Test | Passes when |
|---|---|---|
| AC1 | `StartViewTests` (Core) | The box's bounds, place and view limits, read from the `.glb` files, project wholly inside 640×480 at the start view |
| AC1, AC2 | `StartViewTest` (engine) | In the game scene, the real box is wholly in the picture and no visible panel overlaps it |
| AC3, AC4 | `OrbitViewTests` | The move starts at the furthest zoom and equals today's start view after `MoveInSeconds`, including after an earlier zoom, turn or tilt |
| AC5 | `TicketTest` | Clicking Accept shows the machine and monitor and starts the move; the view ends at today's start view |
| AC6, AC7 | `OrbitViewTests`, `CameraTest` | A zoom, turn or tilt part way stops the move for good; also done with the real wheel and mouse |
| AC8 | `AssetsTest`, `PartsBoxFramesTest` | The exported texture holds PARTS. In the 640×480 frame at the start view, each letter cell read back matches it, letters are at least 8 px high and contrast is at least 4.5:1 |
| AC9, AC11 | `HoverTest` | Hovering the box, and its lettering, says "Parts box" before the job, part way through the move, and after it (zoomed back out) |
| AC10 | `OrbitViewTests`, `CameraTest` | The wheel, `+`/`-` and right-drag change the zoom in all three phases; also through real input |
| AC12, AC13 | `WindowFitTests` | 1280×960 where there is room. For 1374×752 and 1366×768, less a taskbar and title bar, the result is 4:3, fits, and the next size up doesn't. Also: an offset screen, and a screen too small for 640×480 |
| AC14 | `ScalingTest` | The smallest size is 640×480, and asking for less leaves the window at 640×480 |
| AC15 | `ScalingTest` | The picture fills the window at the four 4:3 sizes; at 1600×900 the bars at the sides are black and the picture is 4:3 |
| AC16 | `ScalingTest` | Exact blocks at 1280×960 and 1920×1440. At 1000×750 every screen pixel is an unblended pixel of the frame |
| AC17 | `PointerScalingTest` (frames) | At 640×480, 1000×750 and 1600×900, real input in window pixels hovers and clicks the intended part |
| AC18 | `PowerLightsFramesTest` | The existing checks pass, and a new case passes after Accept and the move in the game scene |
| AC19 | `OrbitViewTests`, `CoverTest`, `HandBackTest` | The existing cover tests pass unchanged; the view is the same before and after hand-back |
| AC20 | `OutlinesTest`, `ColourModesTest`, `ProjectSettingsTest`, `make models-check` | The frame, outlines and palette are unchanged, and the `.glb` files match `models.blend`; README records the lettering as ours |
| AC21 | `FpsBenchTest`, then `make fps` | The benchmark starts with the job accepted and the view settled; `make fps` exits 0 |
| AC22 | `WindowFitTests`, `ProjectSettingsTest`, human check | The size calculation holds with 125% and 150% taskbar and title bar sizes, and hi-DPI is on; the rest by hand |
| AC23 | `make check` | Exits 0 |

- **While building,** only the suites a step touches are run, with Kieron's approval. `make check` runs once, before the PR.
- **Laptop limits:** heavy runs go through `heavy`, one at a time. `make fps` opens a live window, so it waits for the VM crash test to end (about midnight on 15 Dec) and for Kieron's word.

## Risks

- **Scaling could blur or misplace the pointer at in-between sizes.** Step 1 settles the blur before anything builds on it, and `PointerScalingTest` checks the pointer.
- **Linux may report the title bar late.** The allowance in step 2 covers that, and the Linux hand check confirms it.
- **Accepting the job re-prepares the highlight shaders,** which could make the first frame of the move jump. The feel check looks for it; if it shows, a single slow frame will be limited in how far it moves the view.
- **`make fps` results won't compare with earlier ones,** because it used to measure an empty bench and now draws the machine. AC21 asks only that it exits 0, but a figure under 60 fps will be reported to Kieron.
- **The benchmark and the cover tests depend on the view,** so a missed wait could make them unreliable. They use the shared helper, never fixed waits.
- **The VM isn't a physical PC.** Its screen and graphics driver are VirtualBox's, so a fault that only shows on a physical PC would be missed. The size calculation is also tested without a screen. The game also closes by itself in the VM after about 10 minutes (issue #74), so each check there has to be shorter than that.
- Architecture decision needed: should `make test` be sped up before more in-engine tests are added? (ADR 0001, trigger: "`make test` takes longer than 2 minutes on the laptop or in CI", met since 0006). Decision: keep the current architecture for this change, as for 0008 and 0012. The spec asks for in-engine tests, and test speed stays its own change. Kieron, 15 Dec 2026. No other trigger is met: Core uses only value types already on its allowlist, and the decisions stay in Core.

## Descopes

- Descope: the new and changed `src/Game` code (`GameWindow`, and the edits to `Bench`, `CameraRig`, `RetroLook` and `FpsBench`) has no line coverage because it is wiring, its behaviour is tested in engine, and the decisions are in Core. Approved: Kieron Wray, 2026-12-15.
- Descope: `make models-check` runs on the laptop only, with its result recorded in the PR, because the CI runners have no Blender; CI tests the committed `parts_box.glb`, its parts, label and lettering. Approved: Kieron Wray, 2026-12-15.
- Human check: in the exported game, check that the window opens with its title bar and whole picture in view and clear of the taskbar, in the Windows 11 VirtualBox VM at 100%, 125% and 150% display scaling and once on the Linux laptop; at 100% in the VM, also play one whole job to being paid, because CI has no desktop with a taskbar or display scaling. No Windows PC is available, so the VM is the only Windows check. Approved: Kieron Wray, 2026-12-15.
- Human check: accept the job and judge whether the 1 s move in feels right, and whether PARTS reads easily from the start view, because no test can judge feel or ease of reading. Approved: Kieron Wray, 2026-12-15.
