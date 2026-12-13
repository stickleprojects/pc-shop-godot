# Intent: The bench and the cover

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M1
Adjustment: 0001-agree-m1-scope

## Problem

The project has models (the AT desktop case, its cover, an M3 screw, the bench) but nothing the player can see or touch: there is no bench scene, no camera, no look and no interaction. Everything else in the game, from the first customer onwards, is played on the bench with tools in hand, so nothing can be built or judged until the bench exists.

The DOS version showed what has to be right first: at 640×480 its flat-shaded, untextured parts didn't say what they were, and the case could read as one flat blob (README, *History: why Godot*). Players have to recognise every part at a glance before diagnosis or repair can mean anything.

## Proposed outcome

The player sees the case on the bench in the game's retro look, can turn it and look at it from any useful angle, and can take the cover off by hand and put it back.

- **The bench and camera:** left-drag sideways turns the case like a turntable while the bench and backdrop stay still. Left-drag up and down moves the eye on an arc from level with the bench (0°) to about 60° above it, always looking at the case, within limits set as data on the case's model. Zoom with the wheel, `+`/`-` and right-drag, from the whole bench in view to a close look at a part. Esc opens a menu or quits (README, *Controls on the bench*).
- **The retro look:** the 3D scene is drawn at 640×480 and scaled up crisp, by whole multiples, with nearest-neighbour filtering. Colour is held to a limited palette or posterised. A fixed key light and a fill light, with the case shadowing the bench and parts shadowing each other. Textured models (vents, screws, slot covers, labels). Black edge outlines on still frames, which may be skipped while dragging (README, *A deliberately retro look*).
- **Hover labels, always on:** the part under the pointer is highlighted and named ("Expansion slot covers", "5.25-inch drive bay"). Text stays readable at 640×480.
- **The cover and screws** (README, *The cover and screws*):
  - choose the screwdriver from the tool bar (top left); screws under the pointer are highlighted;
  - hold the left button on a screw for about 1 s to undo it: it turns and backs out while held, keeps its progress if let go early, and drops into the tray (bottom right), which shows the count;
  - the cover won't move while any screw is in: dragging it makes it shake with a short click;
  - with all five out, drag the cover back along its rails to take it off; it's set aside on the bench;
  - putting it back works the other way: slide it on, then hold on each empty hole to do a screw up from the tray;
  - with the screwdriver chosen, a drag on empty space still turns the view.
- **Positions from the model:** the screw positions come from the model's named points (`screw.M3.01`–`05`), and the eye limits from data on the case's model, never from code.
- **Smooth:** 60 fps or better on an ordinary desktop PC with a GPU, at the window sizes the game supports.

Success is that someone new to the game, shown the bench, can name the main outside parts of the case from the picture and labels, and take the cover off and put it back without being told how beyond "use the screwdriver".

## Affected users and systems

- **Players:** this is the first thing they see and touch.
- **The Godot project:** the bench scene (`scenes/main.tscn` grows into it), the camera, the tool bar and tray UI, the render pipeline (the 640×480 viewport, palette or posterise pass, outline pass), and project settings.
- **Models:** `assets/models/models.blend` and the exported `.glb` files (case, cover, screw, bench), which may need textures, the eye-limit data and any extra named points. Models are changed in Blender through the Blender MCP and re-exported with `tools/export_gltf.py`.
- **Tests and CI:** gdUnit4 suites run headless; frame checks render in software on CI's GPU-less runners.

## Constraints

- Godot 4.7, GDScript (gdformat and gdlint), gdUnit4 tests run headless.
- An original game: assets are made by us (models and textures in Blender) or sourced from the internet under a licence that allows their use in the game, with the source, author and licence recorded; no brands, names or art from existing games (product owner, 14 Dec 2026).
- Reference images for frame checks are made in CI's software renderer or compared with a tolerance, never taken from a local GPU.
- Linux and Windows desktop.
- Out of scope for this change: the inside of the case (M3), any customer or job (M2), other tools, damage, saving.
- The bench stays plain: dressing it as a retro repair workbench and reviewing camera angles is on the roadmap's *Later* list, to try once the bench exists.
- One change, built in several sessions: the build plan splits it into milestones.

## Open questions

- **Palette:** a fixed 256-colour palette (every pixel snapped to one shared table, like VGA) or posterised colour (each channel cut to a few levels: more shades, a less strict era feel). The product owner asked for the spec to settle it, with frames of both to compare.
- **The cover-click sound:** what it sounds like, and whether it's made for the project (recorded or synthesised) or sourced under a suitable licence.
- **What counts as "the window sizes the game supports"** for the 60 fps check (for example 1280×960 and 1920×1440, the 2× and 3× multiples).
- **Which parts get hover labels** on the closed case: the README's list (expansion slot covers, drive bays, the power supply's fan and vents, the screws, the cover) or more.
