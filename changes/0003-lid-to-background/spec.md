# Spec: The cover goes to the background (bug)

<!-- Stage 2 (Design) for a bug. A short spec generated from bug.md: what must be true once
it's fixed, and one acceptance test per symptom. The plan's first step is the failing test. -->

Bug: ./bug.md

These replace 0001-bench-and-cover's R14 and the start of R15, and its AC18 and AC19. R13, the rest of R15 and the rest of 0001's spec still stand.

## Requirements

- R1. When the cover, with all five screws out, is dragged past the end of its rails, the eye eases out to the whole-bench zoom limit, the cover travels to a resting place in the background behind the case, given by a named point in the bench model, and the eye eases back to the distance the player had. A zoom by the player during the trip ends the eye's ease, and the player's zoom stands.
- R2. In the background the cover is no longer part of the case: turning the case leaves it still, and hovering it still names it "Cover".
- R3. Clicking the cover in the background, with the screwdriver or with no tool, brings it back the same way: eye out, the cover back to its slide-off place on the rails' line, lined up with the case as it is turned now, then eye back in. From there it slides on along its rails and is screwed down as in 0001's R15.
- R4. The cover never passes into or behind the backdrop wall, at its slide-off place or anywhere along its trip, at any angle of the case.

## Acceptance criteria

- AC1 (R1): with all five screws out, a test drags the cover past the end of its rails: the eye's distance rises to the zoom-out limit, the cover ends at the bench's background point, behind the case and fully in the 640×480 frame at that limit, and the eye's distance returns to its value before the trip. A second test zooms during the trip: the ease stops and the zoom the test set stands.
- AC2 (R2): with the cover in the background, a test turns the case: the cover's position and rotation don't change. Pointing at it names it "Cover".
- AC3 (R3): with the cover in the background, a test clicks it, once with no tool and once with the screwdriver: it returns to its slide-off place lined up with the case's current yaw, and from there dragging it onto the rails and holding on each empty hole closes the case with a tray count of 0. During the return the eye's distance rises to the zoom-out limit and then returns to its value before the click. A click on empty bench does nothing.
- AC4 (R4): at every 15° of the case's yaw, a test samples the cover's slide-off place and its whole trip to the background: the cover stays more than 0.1 m clear of the backdrop wall at the slide-off place and never crosses the wall on the way.

## Out of scope

- Only the case turns when the player turns the view: that was already true on main (`Turntable` holds only the case, and the camera never went round). What swung round was the set-aside cover, which R2 covers. `CameraTest.Turn` now also checks that the bench, backdrop and both lights stay still, as a guard, not as a fix.

- The screw drop, hover labels, the look, and the rest of 0001's behaviour are unchanged.
- Making the lid's trip time or lift configurable: they're fixed feel settings in code.
