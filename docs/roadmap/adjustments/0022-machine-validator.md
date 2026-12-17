# Adjustment 0022: A machine that can check itself, before the real inside

Status: accepted
Milestones: M3
Changes: scope
Intent: [0027-machine-validator](../../../changes/0027-machine-validator/)

## What changes

M3 gains a change between a folder for each part (0019) and the real inside (0026). A machine can be asked whether it is put together properly: whether its parts have room, its slots can be used and its power adds up. A command asks this of every job we ship.

M3's goal and exit criteria don't change, and its other steps keep their order. Everything that acts on power in the game stays in M4.

## Why

The real inside adds many parts at once, and today nothing notices two parts in the same place. The product owner (Kieron) agreed on 17 Dec 2026 that this comes before any new parts, and confirmed the same day that it comes before the real inside.
