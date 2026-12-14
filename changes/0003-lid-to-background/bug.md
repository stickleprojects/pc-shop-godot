# Bug: The cover set aside turns with the case and crowds the view

<!-- Stage 1 (Plan), for a bug found in testing or use. Lighter than an intent: say what
happens, what should happen and how to see it. Drafted by Claude with whoever found it,
accepted by the product owner. Merging this file triggers spec generation (a short spec). -->

<!-- block: header -->
Found by: Kieron
Product owner: Kieron
Came from: 0001-bench-and-cover
<!-- /block: header -->

## What happens

Once the cover slides off its rails, it's set aside next to the case as part of the case. When the player turns the case, the set-aside cover swings round with it, and it sits beside the case taking up the view. With 0001's ease-out (decision 9), the camera pulls back to fit both, so the case being worked on is shown smaller for as long as the cover is off.

## What should happen

Kieron, after playtesting on 14 Dec 2026:

- The cover goes out of the way. The camera zooms out so the player sees it go, the cover moves to the background behind the case, and the camera zooms back in on the case.
- In the background it isn't part of the case: turning the case leaves it where it is. Only the case turns; the camera, bench, backdrop and lights stay still.
- To put it back on, the player clicks it: it comes back beside the case the same way, lined up with the case, and is slid on along the rails and screwed down as before.

- Found in the playtest of the fix: the cover's slide-off place was partly behind the backdrop wall, only 0.2 m behind the case; Kieron chose to move the wall back.

This replaces 0001's R14 ("it is set aside on the bench") and the start of R15, and their tests AC18 and AC19.

## Steps to reproduce

1. Start the game on main at `71e940f` (PR #10).
2. With the screwdriver, undo all five cover screws.
3. Drag the cover back along its rails until it comes off.
4. Drag sideways to turn the case: the set-aside cover turns with it, beside the case. Every time.

## Where seen

main at `71e940f`, on the laptop (Linux, Intel UHD 620, Godot 4.7.2 .NET), in Kieron's playtest on 14 Dec 2026.
