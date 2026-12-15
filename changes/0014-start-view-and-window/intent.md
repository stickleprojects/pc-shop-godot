# Intent: Fit the window to the screen, and start zoomed out on the labelled parts box

Originator: Kieron Wray
Product owner: Kieron Wray
Milestone: M2
Adjustment: 0010-start-view-and-window

## Problem

Two things stop a new player seeing what they need when the game opens. Both were found on 15 Dec 2026, playing the Windows builds in the VM.

**The parts box is out of the picture (issue #73).** Kieron watched v0.2.0 being played and asked for the view to start further out: "we need to zoom out and see the box (by default) and ensure its labelled".

The parts box is where a removed card goes. At the start view it is mostly off the right edge of the picture, so a new player may not know it is there. Nothing on the box says what it is either: its name shows only when the pointer is over it, which doesn't help a player who hasn't found it.

Before the first job is accepted there is no machine on the bench, so the close start view shows an almost empty bench.

**The window doesn't fit a laptop screen (issue #72).** It opens at 1280×960 and can't be made smaller. On a 1374×752 desktop the title bar is off the top and about a quarter of the window is off the bottom, so the captions, the messages and the tray count can't be seen. A common 1366×768 laptop would do the same. This was deliberate in 0001, which scales the 640×480 picture by whole numbers only, from 2× up.

## Proposed outcome

1. **The game starts zoomed out.** Until the job is accepted, the view starts far enough out that the whole parts box is in the picture, with no panel covering it.
2. **The view zooms in when the machine lands.** Accepting the job puts the machine and its monitor on the bench, as now, and the view eases in to today's start view. It does this even if the player zoomed beforehand.
3. **The player's own input wins.** If the player zooms or turns the view while it is moving in, the move stops there and the view is theirs.
4. **The box is labelled.** Its front is lettered "PARTS", and the word can be read from the zoomed-out start view at 640×480. The hover name "Parts box" stays as it is.
5. **Zoom and hover work throughout.** Before the job, during the move and after it, the wheel, `+`/`-` and right-drag zoom as they do now, and hovering over the parts box with the hand names it.
6. **The window opens at a size that fits.** It opens at 1280×960 where the screen has room. Otherwise it opens at the largest 4:3 size that fits, with the title bar and the whole picture in view and clear of the taskbar.
7. **The window can be made as small as 640×480,** the picture's own size, and no smaller.
8. **The picture fills the window at any size.** It grows and shrinks smoothly, keeps its 4:3 shape (black bars where the window is another shape), and is no longer held to whole-number scales. Pixels are exact at 1280×960 and 1920×1440; slightly uneven pixels in between are accepted. Clicks and hovering still land on what is under the pointer at every size.

## Affected users and systems

- **Players:** the whole game can be seen on an ordinary laptop. A new player sees where removed parts go before needing it, and is brought in close when there is a machine to work on.
- **Core (`src/Core`):** where the view starts, and the move in, including what stops it. `OrbitView` already eases the view out and back for the cover's trip. Tested in xUnit.
- **Godot layer (`src/Game`, `project.godot`):** starting the move when the job is accepted, the window's opening and smallest size, and how the picture scales. Tested in engine.
- **Assets:** lettering on the parts box model (`tools/make_models_blend.py`, `assets/models/models.blend`, exported to `.glb`).
- **0001's spec:** this replaces R5 and AC7, where the picture scales by whole numbers only and the window is never smaller than 1280×960.
- **Existing tests:** those that rely on the start view need the job accepted and the move finished first. `make fps` plays a scripted view from the start, so it is checked too.
- **README and roadmap:** the README's account of the first job, the bench controls and the look, M1's first exit criterion (whole multiples) and M2's scope.

## Constraints

- **The zoomed-in view doesn't change:** it is today's start view, so 0012's checks that the power LED and the monitor light can be read there still hold.
- **The cover's trip still works as it does now:** the view eases out while the lid travels to the background, then back, unless the player has zoomed.
- **After hand-back the view stays put.** There is only one job and the machine stays on the bench, so the bench is never empty again. Going back out belongs with the change that brings a second job.
- **Both targets:** the window has to fit on Windows and Linux. How Windows' own display scaling (125%, 150%) affects the game hasn't been checked, so it has to be.
- **The retro look stays:** the scene is still drawn at 640×480, with the outlines and the limited palette, and scaled with nearest-neighbour filtering, not blurred. The lettering is our own work, or uses a font whose licence allows it.
- **Coding standards (0005):** decisions in Core, no magic numbers, shared test helpers.

## Open questions

None. Kieron settled the label, the player's input, hand-back, the window's sizes and scaling, and the milestone on 15 Dec 2026, and the answers are above.
