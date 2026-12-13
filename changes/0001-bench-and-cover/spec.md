# Spec: The bench and the cover

<!-- Stage 2 (Design). Generated from intent.md with the policy skills applied.
Reviewed by the product owner; flagged concerns resolved with policy owners. -->

Intent: ./intent.md

## Summary

The game gets its first playable scene: the AT desktop case on the bench, drawn at 640×480 and scaled up crisp by whole multiples with a limited palette, key and fill lights, shadows, textures and edge outlines. The player turns the case and moves the eye with the left button, zooms with the wheel, `+`/`-` and right-drag, and sees the part under the pointer highlighted and named. With the screwdriver chosen from the tool bar, the player holds on each of the five screws to undo it into the tray, slides the cover off its rails once all are out, and puts it back and screws it down again. Screw positions and eye limits are read from the models' data, not from code. The palette choice is not decided here: both options are built behind one setting, with comparison frames, for the product owner to choose (see Product owner decisions).

## Requirements

- R1. The main scene shows the case (`case_at_desktop`) with its cover and five M3 screws on the bench (`bench`), with a camera that always looks at the case.
- R2. Left-drag sideways turns the case like a turntable about its vertical axis while the bench and backdrop stay still; left-drag up and down moves the eye on an arc round the case from 0° (level with the bench) to about 60° above it, clamped at both ends. The limits are read from data on the case's model, not from code.
- R3. Zoom changes with the mouse wheel, `+`/`-` and right-drag up and down, between a limit showing the whole bench and a limit giving a close look at a part, and stays clamped within them.
- R4. Esc opens a menu offering Resume and Quit, and the game pauses while it is open; choosing Quit exits the game.
- R5. The 3D scene is rendered at 640×480 and scaled to the window by whole-number multiples only, with nearest-neighbour filtering and no blur, at every window size the game supports. The supported sizes are 1280×960 (2×) and 1920×1440 (3×), and the window is never smaller than 1280×960.
- R6. Colour is limited by a post-process pass with two switchable modes, a fixed 256-colour palette and posterised colour, selected by one setting, so the product owner can choose between them.
- R7. The scene has one fixed key light and one fill light; the case casts a shadow on the bench, and parts cast shadows on each other.
- R8. The case, cover and screw models carry textures (vents, screws, slot covers, labels), made in Blender, not flat-coloured.
- R9. Black edge outlines are drawn round parts on still frames, and may be skipped while the view is being dragged.
- R10. The part under the pointer is highlighted and its name is shown, always on, in text readable at 640×480. The closed case names at least: expansion slot covers, 5.25-inch drive bay, 3.5-inch drive bay, the front panel's controls (power switch, reset button, turbo button, LEDs, key lock), the back ports (keyboard socket and the card bracket connectors), the power supply's fan and vents, the screws and the cover.
- R11. A tool bar at the top left offers the screwdriver; choosing it highlights the screws under the pointer.
- R12. With the screwdriver chosen, holding the left button on a screw for about 1 second undoes it: the screw turns and backs out while held, keeps its progress if the button is released early, and on completion drops into the tray at the bottom right, which shows the count of screws in it.
- R13. While any screw is in, the cover will not move: dragging it makes it shake and plays a short click.
- R14. With all five screws out, dragging the cover back along its rails takes it off, and it is set aside on the bench.
- R15. Putting the cover back works the other way: the cover slides on along its rails, then holding the left button on an empty screw hole for about 1 second does a screw up from the tray, reducing the tray count by one.
- R16. With the screwdriver chosen, a left-drag on empty space still turns the view.
- R17. Screw positions come from the model's named points `screw.M3.01` to `screw.M3.05`, and the eye limits from data on the case's model; neither is hard-coded in the C# code.
- R18. The bench scene runs at 60 frames per second or better on an ordinary desktop PC with a GPU, at the supported window sizes (1280×960 and 1920×1440).
- R19. The click when the cover is dragged against a screw is either made for this project (recorded or synthesised) or sourced from the internet under a licence that allows its use in the game, and not taken from an existing game.

## Acceptance criteria

- AC1 (R1): an in-engine scene test loads `res://scenes/main.tscn` and finds the case, the cover, five screws, the bench and a camera whose view direction points at the case; the case rests on the bench top (its lowest point within 1 mm of the bench surface), with the cover and the five screws attached to the case.
- AC2 (R2): an in-engine input test injects horizontal left-drag events: the case node's yaw changes by an amount proportional to the drag, while the bench and backdrop transforms and the camera's position are unchanged, and the camera still faces the case after the turn.
- AC3 (R2): an in-engine input test injects vertical left-drag events past each end: the eye elevation moves smoothly, stops at 0° and at the model's upper limit (about 60°), and the camera still faces the case at every step.
- AC4 (R2, R17): a test changes the elevation limits in the case model's data (a fixture copy) and the camera's clamp changes to match; `grep` finds no literal elevation limit in the `.cs` files.
- AC5 (R3): in-engine input tests inject wheel, `+`/`-` and right-drag-vertical events: each changes the zoom in the expected direction, and repeated input clamps at the whole-bench limit and at the close-look limit; the camera still faces the case at each step and at both limits.
- AC6 (R4): an in-engine input test sends Esc: a menu with Resume and Quit appears and the game is paused; a second Esc or Resume closes it and unpauses; Quit asks the tree to exit.
- AC7 (R5): a test sets the window to 1280×960 and to 1920×1440, checks that it can't be made smaller than 1280×960, and the render viewport is 640×480 with the final scale an integer multiple, nearest-neighbour filtered; a frame check at 1280×960 shows each source pixel as an exact 2×2 block.
- AC8 (R6): a frame test renders the same frame in each mode: in palette mode the frame has at most 256 distinct colours, all in the shared table; in posterise mode each channel has at most the configured number of levels. The mode changes by one setting and `make validate` or the test shows both are available.
- AC9 (R6): CI produces and uploads, as an artifact, a frame of the closed case in each mode, rendered in the software renderer, for the product owner to compare.
- AC10 (R7): a scene test finds exactly one key light with shadows on and one fill light; a software-rendered frame shows a shadow of the case on the bench, and a part-on-part shadow (such as the cover's edge on the case top) darker than the lit surface beside it.
- AC11 (R8): a test checks that the exported case, cover and screw `.glb` files reference textures, and that `assets/models/models.blend` produces them via `tools/export_gltf.py`; a frame check shows the vents, slot covers, screw heads and labels (such as the power supply's rating sticker, our own generic design with no brand) are not flat colour (more than one distinct colour within each part's region).
- AC12 (R9): a frame test with the view still shows near-black pixels along a part's silhouette edge; a test with a drag in progress confirms outlines may be off, and they return after the drag ends.
- AC13 (R10): an in-engine test moves the pointer over each of the listed closed-case parts (through injected mouse motion and picking): the part is highlighted and the label shows its name; over empty bench the label is hidden. This holds with no tool chosen, again with the screwdriver chosen, and again after the Esc menu has been opened and closed, with no other input needed to show the highlight and label. A frame check at 640×480 confirms the label text occupies a legible glyph height of at least 8 px.
- AC14 (R11): a UI test finds the tool bar at the top left with a screwdriver button; after choosing it, hovering a screw highlights it and hovering the case body does not.
- AC15 (R12): an in-engine input test chooses the screwdriver, then holds the left button on a screw for the configured duration of about 1 s (between 0.8 s and 1.2 s): the screw's rotation and withdrawal grow during the hold; on completion the screw leaves the case and the tray count rises by one. A second test releases at half time: the progress is kept, and a further hold of the remainder finishes it. A third test, with no tool chosen, holds the left button on a screw for 1 s: the screw doesn't move and the tray count is unchanged.
- AC16 (R12): a UI test checks the tray sits at the bottom right and its label shows 0 to 5 matching the number of screws out.
- AC17 (R13): with one or more screws in, a test injects a drag on the cover: the cover's net position along its rails does not change, a shake animation is started, and the click sound is played.
- AC18 (R14): with all five screws out, a test injects a drag along the rails: the cover follows the drag, and past the end of the rails it is placed in its set-aside position on the bench and no longer overlaps the case.
- AC19 (R15): from the set-aside state, a test drags the cover back onto the rails to its closed position; holding on an empty hole for about 1 s puts the screw back and decreases the tray count, and after five the case is closed with a tray count of 0. Holding on an empty hole while the tray is empty does nothing.
- AC20 (R16): with the screwdriver chosen, a test injects a left-drag starting on empty bench: the view turns as in AC2. A drag starting on a screw does not turn the view.
- AC21 (R17): a test reads the five named points `screw.M3.01` to `screw.M3.05` from the case model and checks that the screws sit at those positions; moving a point in a fixture model moves the screw, and `grep` finds no literal screw coordinates in the `.cs` files.
- AC22 (R18): a benchmark run on a machine with a GPU, over a scripted orbit and zoom at 1280×960 and at 1920×1440, averages 60 fps or more with no frame slower than 25 ms; reported, not run in CI's software renderer.
- AC23 (R19): the sound file is in the repository with a note of where it came from (made for the project: how and by whom; or sourced: source URL, author and licence), and that the sound is not from an existing game, and a test confirms it plays when AC17's drag happens and is under 1 s long.
- AC24 (R1–R19): `make check` exits 0.
- Untestable (R18): "60 frames per second or better on an ordinary desktop PC with a GPU" cannot be proved on CI's GPU-less runners; AC22 is a benchmark a person runs on a real GPU, so it is a human check.
- Untestable (R19): whether the sound is right, and whether a sourced sound's licence allows its use, cannot be judged by a test beyond the provenance recorded in AC23; the product owner confirms by listening and by checking the licence.

## Policy concerns

- `sdlc-security-policy`: checked. The change takes no user data, credentials, network access or external dependencies. The only inputs are local mouse and keyboard. Nothing flagged.
- Project rule (CLAUDE.md): reference frames for checks come from CI's software renderer, or are compared with a tolerance, never from a local GPU. AC7–AC13 follow this, but AC22 needs a real GPU: it is a benchmark whose results are not reference images, so it doesn't conflict, but it is the one check CI cannot run.

## Product owner decisions

Decided by Kieron, product owner, on 13 Dec 2026, in the review of this spec.

- **Out of scope:** accepted as listed below.
- **The camera** must face the case after turning and at every zoom level, as well as at load and while the eye moves: added to AC2 and AC5 (review finding on R1).
- **Labels on the models:** kept in R8, and tested in AC11's frame check. A label is our own generic design with no brand, such as the power supply's rating sticker (review finding on R8).
- **The case rests on the bench,** with the cover and screws attached to it: checked in AC1 (review finding on R1, PR 6).
- **Holding works only with the screwdriver chosen:** AC15 chooses it, and a hold with no tool does nothing (review finding on R12, PR 6).
- **Hover labels always on:** tested with no tool, with the screwdriver, and after the Esc menu, in AC13 (review finding on R10).
- **Window sizes:** 1280×960 (2×) and 1920×1440 (3×), with 1280×960 the smallest window (R5, R18, AC7, AC22).
- **Hover-labelled parts** on the closed case, at least: the README's list, plus the 3.5-inch drive bay, the front panel's controls and the back ports (R10). Parts not yet on the model are modelled in Blender in this change.
- **The Esc menu:** Resume and Quit, with the game paused while it's open (R4).
- **The cover-click sound:** decided during the build. The build tries options, synthesised or sourced, and the product owner picks one by ear. A sourced sound needs a licence that allows its use in the game (product owner, 14 Dec 2026: "we can and will identify suitable assets from the internet, we may choose to build our own also").
- **The palette:** chosen during the build from AC9's comparison frames, with the posterise levels set at the same time. The chosen mode becomes the default setting; both modes stay, as R6 requires, until a later change removes the other.
- **Language (13 Dec 2026):** all game code is C# with the Godot .NET build, desktop first ([ADR 0001](../../docs/adr/0001-csharp-for-game-code.md)). The criteria's "in-engine" tests run inside Godot. The literal checks in AC4 and AC21 look in the `.cs` files. This replaces the intent's constraint "GDScript (gdformat and gdlint), gdUnit4 tests run headless". The plan updates CLAUDE.md and the Makefile to match.

## Out of scope

- The inside of the case (M3), customers and jobs (M2), tools other than the screwdriver, damage and saving.
- Dressing the bench as a retro repair workbench and reviewing camera angles (roadmap *Later*).
- Settings screens, key rebinding, gamepad input and sound beyond the single cover click.
