# Spec: The bench and the cover

<!-- Stage 2 (Design). Generated from intent.md with the policy skills applied.
Reviewed by the product owner; flagged concerns resolved with policy owners. -->

Intent: ./intent.md

## Summary

The game gets its first playable scene: the AT desktop case on the bench, drawn at 640×480 and scaled up crisp by whole multiples with a limited palette, key and fill lights, shadows, textures and edge outlines. The player turns the case and moves the eye with the left button, zooms with the wheel, `+`/`-` and right-drag, and sees the part under the pointer highlighted and named. With the screwdriver chosen from the tool bar, the player holds on each of the five screws to undo it into the tray, slides the cover off its rails once all are out, and puts it back and screws it down again. Screw positions and eye limits are read from the models' data, not from code. The palette choice is not decided here: both options are built behind one setting, with comparison frames, for the product owner to choose (see Open questions).

## Requirements

- R1. The main scene shows the case (`case_at_desktop`) with its cover and five M3 screws on the bench (`bench`), with a camera that always looks at the case.
- R2. Left-drag sideways turns the case like a turntable about its vertical axis while the bench and backdrop stay still; left-drag up and down moves the eye on an arc round the case from 0° (level with the bench) to about 60° above it, clamped at both ends. The limits are read from data on the case's model, not from code.
- R3. Zoom changes with the mouse wheel, `+`/`-` and right-drag up and down, between a limit showing the whole bench and a limit giving a close look at a part, and stays clamped within them.
- R4. Esc opens a menu offering to resume or quit; choosing quit exits the game.
- R5. The 3D scene is rendered at 640×480 and scaled to the window by whole-number multiples only, with nearest-neighbour filtering and no blur, at every window size the game supports.
- R6. Colour is limited by a post-process pass with two switchable modes, a fixed 256-colour palette and posterised colour, selected by one setting, so the product owner can choose between them.
- R7. The scene has one fixed key light and one fill light; the case casts a shadow on the bench, and parts cast shadows on each other.
- R8. The case, cover and screw models carry textures (vents, screws, slot covers, labels), made in Blender, not flat-coloured.
- R9. Black edge outlines are drawn round parts on still frames, and may be skipped while the view is being dragged.
- R10. The part under the pointer is highlighted and its name is shown, always on, in text readable at 640×480. The closed case names at least: expansion slot covers, 5.25-inch drive bay, the power supply's fan and vents, the screws and the cover.
- R11. A tool bar at the top left offers the screwdriver; choosing it highlights the screws under the pointer.
- R12. With the screwdriver chosen, holding the left button on a screw for about 1 second undoes it: the screw turns and backs out while held, keeps its progress if the button is released early, and on completion drops into the tray at the bottom right, which shows the count of screws in it.
- R13. While any screw is in, the cover will not move: dragging it makes it shake and plays a short click.
- R14. With all five screws out, dragging the cover back along its rails takes it off, and it is set aside on the bench.
- R15. Putting the cover back works the other way: the cover slides on along its rails, then holding the left button on an empty screw hole for about 1 second does a screw up from the tray, reducing the tray count by one.
- R16. With the screwdriver chosen, a left-drag on empty space still turns the view.
- R17. Screw positions come from the model's named points `screw.M3.01` to `screw.M3.05`, and the eye limits from data on the case's model; neither is hard-coded in GDScript.
- R18. The bench scene runs at 60 frames per second or better on an ordinary desktop PC with a GPU, at the supported window sizes.
- R19. The click when the cover is dragged against a screw is an original sound, made for this project (recorded or synthesised), not taken from elsewhere.

## Acceptance criteria

- AC1 (R1): a gdUnit4 scene test loads `res://scenes/main.tscn` and finds the case, the cover, five screws, the bench and a camera whose view direction points at the case.
- AC2 (R2): a gdUnit4 input test injects horizontal left-drag events: the case node's yaw changes by an amount proportional to the drag, while the bench and backdrop transforms and the camera's position are unchanged.
- AC3 (R2): a gdUnit4 input test injects vertical left-drag events past each end: the eye elevation moves smoothly, stops at 0° and at the model's upper limit (about 60°), and the camera still faces the case at every step.
- AC4 (R2, R17): a test changes the elevation limits in the case model's data (a fixture copy) and the camera's clamp changes to match; `grep` finds no literal elevation limit in the `.gd` files.
- AC5 (R3): gdUnit4 input tests inject wheel, `+`/`-` and right-drag-vertical events: each changes the zoom in the expected direction, and repeated input clamps at the whole-bench limit and at the close-look limit.
- AC6 (R4): a gdUnit4 input test sends Esc: a menu with resume and quit appears and the game is paused; a second Esc or resume closes it; quit asks the tree to exit.
- AC7 (R5): a test sets the window to each supported size, and the render viewport is 640×480 with the final scale an integer multiple, nearest-neighbour filtered; a frame check at 1280×960 shows each source pixel as an exact 2×2 block.
- AC8 (R6): a frame test renders the same frame in each mode: in palette mode the frame has at most 256 distinct colours, all in the shared table; in posterise mode each channel has at most the configured number of levels. The mode changes by one setting and `make validate` or the test shows both are available.
- AC9 (R6): CI produces and uploads, as an artifact, a frame of the closed case in each mode, rendered in the software renderer, for the product owner to compare.
- AC10 (R7): a scene test finds exactly one key light with shadows on and one fill light; a software-rendered frame shows a shadow of the case on the bench, and a part-on-part shadow (such as the cover's edge on the case top) darker than the lit surface beside it.
- AC11 (R8): a test checks that the exported case, cover and screw `.glb` files reference textures, and that `assets/models/models.blend` produces them via `tools/export_gltf.py`; a frame check shows the vents, slot covers and screw heads are not flat colour (more than one distinct colour within each part's region).
- AC12 (R9): a frame test with the view still shows near-black pixels along a part's silhouette edge; a test with a drag in progress confirms outlines may be off, and they return after the drag ends.
- AC13 (R10): a gdUnit4 test moves the pointer over each of the listed closed-case parts (through injected mouse motion and picking): the part is highlighted and the label shows its name; over empty bench the label is hidden. A frame check at 640×480 confirms the label text occupies a legible glyph height of at least 8 px.
- AC14 (R11): a UI test finds the tool bar at the top left with a screwdriver button; after choosing it, hovering a screw highlights it and hovering the case body does not.
- AC15 (R12): a gdUnit4 input test holds the left button on a screw for the configured duration of about 1 s (between 0.8 s and 1.2 s): the screw's rotation and withdrawal grow during the hold; on completion the screw leaves the case and the tray count rises by one. A second test releases at half time: the progress is kept, and a further hold of the remainder finishes it.
- AC16 (R12): a UI test checks the tray sits at the bottom right and its label shows 0 to 5 matching the number of screws out.
- AC17 (R13): with one or more screws in, a test injects a drag on the cover: the cover's net position along its rails does not change, a shake animation is started, and the click sound is played.
- AC18 (R14): with all five screws out, a test injects a drag along the rails: the cover follows the drag, and past the end of the rails it is placed in its set-aside position on the bench and no longer overlaps the case.
- AC19 (R15): from the set-aside state, a test drags the cover back onto the rails to its closed position; holding on an empty hole for about 1 s puts the screw back and decreases the tray count, and after five the case is closed with a tray count of 0. Holding on an empty hole while the tray is empty does nothing.
- AC20 (R16): with the screwdriver chosen, a test injects a left-drag starting on empty bench: the view turns as in AC2. A drag starting on a screw does not turn the view.
- AC21 (R17): a test reads the five named points `screw.M3.01` to `screw.M3.05` from the case model and checks that the screws sit at those positions; moving a point in a fixture model moves the screw, and `grep` finds no literal screw coordinates in the `.gd` files.
- AC22 (R18): a benchmark run on a machine with a GPU, over a scripted orbit and zoom at each supported window size, averages 60 fps or more with no frame slower than 25 ms; reported, not run in CI's software renderer.
- AC23 (R19): the sound file is in the repository with a note of how it was made (recorded or synthesised, by whom), and a test confirms it plays when AC17's drag happens and is under 1 s long.
- AC24 (R1–R19): `make check` exits 0.
- Untestable (R18): "60 frames per second or better on an ordinary desktop PC with a GPU" cannot be proved on CI's GPU-less runners; AC22 is a benchmark a person runs on a real GPU, so it is a human check.
- Untestable (R19): "an original sound" cannot be judged by a test beyond the recorded provenance in AC23; the product owner confirms by listening.

## Policy concerns

- `sdlc-security-policy`: checked. The change takes no user data, credentials, network access or external dependencies. The only inputs are local mouse and keyboard. Nothing flagged.
- Project rule (CLAUDE.md): reference frames for checks come from CI's software renderer, or are compared with a tolerance, never from a local GPU. AC7–AC13 follow this, but AC22 needs a real GPU: it is a benchmark whose results are not reference images, so it doesn't conflict, but it is the one check CI cannot run.

## Open questions

For the product owner. This spec does not decide them.

- **Palette:** fixed 256-colour palette or posterised colour. R6 builds both behind one setting, and AC9 produces comparison frames. Which one ships, and the other's removal, needs the product owner's choice after the comparison.
- **The cover-click sound:** what it sounds like, and whether it is recorded or synthesised. R19 only requires that it is original.
- **Supported window sizes** for the 60 fps check: the spec assumes 1280×960 (2×) and 1920×1440 (3×), but the product owner must confirm, and say whether smaller windows or a minimum size also count.
- **Which parts get hover labels** on the closed case: R10 uses the README's list as a minimum; the product owner should say whether more (for example ports on the back, the case's front panel) are wanted.
- **Esc menu contents:** the intent says "a menu or quits". R4 assumes a menu with resume and quit.
- **Palette size and levels:** the spec assumes 256 colours and a few levels per channel for posterise; the product owner may want to set the exact number of levels.

## Out of scope

- The inside of the case (M3), customers and jobs (M2), tools other than the screwdriver, damage and saving.
- Dressing the bench as a retro repair workbench and reviewing camera angles (roadmap *Later*).
- Settings screens, key rebinding, gamepad input and sound beyond the single cover click.
