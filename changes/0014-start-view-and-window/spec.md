# Spec: Fit the window to the screen, and start zoomed out on the labelled parts box

Intent: ./intent.md

## Summary

The game opens with the view zoomed out far enough that the whole parts box is in the picture, with no panel covering it, and the box's front is lettered "PARTS". Accepting the job puts the machine on the bench and the view eases in to today's start view, unless the player zooms or turns the view during the move, which stops it. The window opens at 1280×960 where the screen has room, otherwise at the largest 4:3 size that fits, can be shrunk to 640×480 and no smaller, and the 640×480 picture fills it at any size, keeping its 4:3 shape with black bars, scaled without whole-number steps and without blurring. The decisions (start view, move in, what stops it, opening size) are made in `src/Core`; the Godot layer applies them. This replaces R5 and AC7 of 0001.

## Requirements

- R1. Until the job is accepted, the view starts zoomed out so that the whole parts box is inside the picture, with no panel covering it.
- R2. Accepting the job puts the machine and its monitor on the bench and eases the view in to today's start view, even if the player zoomed beforehand.
- R3. If the player zooms or turns the view while it is moving in, the move stops where it is and the view stays the player's.
- R4. The parts box's front is lettered "PARTS", and the word can be read from the zoomed-out start view at 640×480. The hover name "Parts box" is unchanged.
- R5. The wheel, `+`/`-` and right-drag zoom work as they do now before the job is accepted, during the move in and after it, and hovering the hand over the parts box names it in all three.
- R6. The window opens at 1280×960 where the screen has room for it. Otherwise it opens at the largest 4:3 size that fits, with the title bar and the whole picture in view and clear of the taskbar.
- R7. The window can be made as small as 640×480 and no smaller.
- R8. The picture fills the window at any size, scaled smoothly (not only by whole numbers) with nearest-neighbour filtering, keeping its 4:3 shape with black bars where the window is another shape. Pixels are exact at 1280×960 and 1920×1440.
- R9. Clicks and hovering land on what is under the pointer at every window size.
- R10. The zoomed-in view after the move is today's start view, so the power LED and the monitor light can still be read there (0012).
- R11. The cover's trip still works as now: the view eases out while the lid travels to the background and back, unless the player has zoomed. After the hand-back the view stays where it is.
- R12. The scene is still drawn at 640×480 with its outlines and limited palette. Any lettering is our own work or uses a font whose licence allows it, recorded beside it.

## Acceptance criteria

- AC1 (R1): An xUnit test of the Core start view shows the whole parts box's bounds inside the 640×480 picture at the start view before the job is accepted.
- AC2 (R1): In engine, with the job not yet accepted, no panel overlaps the parts box's on-screen area at the start view.
- AC3 (R2): An xUnit test shows that accepting the job starts a move from the zoomed-out view to today's start view, and that after the move's duration the view equals today's start view.
- AC4 (R2): An xUnit test shows that if the player zoomed in or out before the job was accepted, the move still ends at today's start view.
- AC5 (R2): In engine, accepting the job puts the machine and its monitor on the bench and starts the move in.
- AC6 (R3): An xUnit test shows that a zoom input part way through the move stops it, and the view then stays at the zoomed value with no further easing.
- AC7 (R3): An xUnit test shows that a turn (orbit) input part way through the move stops it, and the view then stays where the player left it.
- AC8 (R4): The `.glb` of the parts box, exported by `tools/export_gltf.py`, contains lettering on its front reading "PARTS", and a frame check at 640×480 from the zoomed-out start view shows the lettering on the box's front.
- AC9 (R4): In engine, hovering the parts box still shows the name "Parts box".
- AC10 (R5): An xUnit test shows the wheel, `+`/`-` and right-drag zoom change the view before the job, during the move and after it.
- AC11 (R5): In engine, hovering over the parts box names it before the job is accepted, during the move in, and after it.
- AC12 (R6): An xUnit test of the Core opening-size decision returns 1280×960 where the usable screen area is at least that size.
- AC13 (R6): An xUnit test returns the largest 4:3 size that fits the usable area (clear of the taskbar and with room for the title bar) for a 1374×752 and a 1366×768 desktop.
- AC14 (R7): In engine, the main window's minimum size is 640×480, and a request to make it smaller leaves it at 640×480.
- AC15 (R8): In engine, at window sizes 640×480, 1000×750, 1280×960 and 1920×1440 the picture fills the window with a 4:3 shape, and at 1600×900 black bars appear at the sides.
- AC16 (R8): A frame check shows the picture at 1280×960 and 1920×1440 is pixel-exact, and the scaling uses nearest-neighbour filtering with no whole-number restriction.
- AC17 (R9): In engine, at 640×480, 1000×750 and 1600×900, a click and a hover at a given point on a part pick the part under the pointer, including with black bars present.
- AC18 (R10): The existing 0012 checks that the power LED and the monitor light can be read at the start view pass once the job is accepted and the move has finished.
- AC19 (R11): An xUnit test shows the cover's trip eases the view out and back as before, and not when the player has zoomed. In engine, the view is unchanged after hand-back.
- AC20 (R12): A frame check shows the picture is drawn at 640×480 with the outlines and palette unchanged, and the lettering's source and licence are recorded beside it (or it is made in Blender by us).
- AC21 (R1, R2): `make fps` plays its scripted view from the start, with the job accepted and the move finished first, and exits 0.
- AC22 (R6, R7, R8): On both Windows and Linux builds, with Windows display scaling at 125% and 150%, the window opens with its title bar and whole picture in view.
- AC23 (R12): `make check` exits 0.

## Policy concerns

None. The security policy is a placeholder and this change handles no user data, credentials, network access or dependencies. Any sourced font or texture needs a recorded source, author and licence under CLAUDE.md.

## Out of scope

- Zooming back out after the hand-back, which belongs with the change that brings a second job.
- A way to change the window size or scaling from a settings screen.
- Changing today's start view or the 640×480 drawing size.
- Replacing 0001's whole-number scaling anywhere other than R5 and AC7 of its spec.
