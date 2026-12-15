# Adjustment 0010: A window that fits the screen and a zoomed-out start view join M2

Status: accepted
Milestones: M1, M2
Changes: exit criteria
Intent: [0014-start-view-and-window](../../../changes/0014-start-view-and-window/)

## What changes

M2 (The first customer) takes 0014-start-view-and-window: the game starts zoomed out with the whole parts box in view and lettered, and the view zooms in when the machine lands on the bench. The window also opens at a size that fits the screen, can shrink to 640×480, and the picture fills it at any size. M2's goal and exit criteria don't change.

M1's first exit criterion (The bench and the cover) no longer asks for whole multiples: the scene still renders at 640×480 with nearest-neighbour filtering, and scales to fill the window.

## Why

Watching v0.2.0 being played on 15 Dec 2026, Kieron found that the parts box is mostly out of the picture at the start, so a new player may not know it is there (issue #73). The window doesn't fit a laptop screen (issue #72), and he chose in-between scales over staying with whole numbers. He placed the change in M2 the same day.
