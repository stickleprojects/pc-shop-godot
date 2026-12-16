# Adjustment 0015: A folder for each part, before the real inside

Status: accepted
Milestones: M3, M4
Changes: scope
Intent: [0019-part-folders](../../../changes/0019-part-folders/)

## What changes

- **M3 gains a change between its first two steps,** the hand view and the real inside ([adjustment 0014](0014-agree-m3-scope.md)). It gives each part its own folder, with its model's Python and its facts, and makes the motherboard, the power supply, its fan and the hard disk models of their own, placed through slots that the case, the power supply and the board list.
- **Two later steps build on those slots.** The real inside adds memory, the CPU and their sockets. Taking parts out and refitting them adds dragging a part to a slot, lighting up the slots it fits, refusing the wrong ones with a reason, and checking that it has room.
- **The slot and power facts of these parts are written down in M3 instead of M4.** M4 (Power and diagnosis) still brings everything that acts on them.

M3's goal and exit criteria don't change, and its other steps keep their order.

## Why

Every later step of M3 adds parts. All the models share one script and one binary file that git can't merge, so changes to different parts have to wait for each other, as 0018 waited for 0017. Splitting them up first means new parts go straight into folders of their own. The product owner (Kieron) agreed this on 16 Dec 2026.
