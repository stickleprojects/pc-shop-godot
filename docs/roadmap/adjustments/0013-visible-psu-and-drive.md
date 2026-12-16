# Adjustment 0013: A visible power supply and hard disk, and the first stage of the PC model join M2

Status: accepted
Milestones: M2, M3, M4
Changes: scope
Intent: [0017-visible-psu-and-drive](../../../changes/0017-visible-psu-and-drive/)

## What changes

- M2 (The first customer) takes 0017-visible-psu-and-drive: a power supply with its fan and a hard disk to look at inside the case, and blank covers on the empty drive bays. A card that isn't screwed in boots, and "Card secure" catches it. M2's goal and exit criteria don't change.
- M3 (Inside the machine) keeps the hands-on power supply, the drive cage and the hands-on drives. Only a power supply and a hard disk to look at move forward.
- M4 (Power and diagnosis) keeps the fault model. Only the first stage of [the PC architecture](../../pc-architecture.md) moves forward: ordered power-on checks, and a fault that belongs to its part. Power per rail, shorts, more faults and the measuring tools stay in M4.

## Why

Kieron's playtest on 15 Dec 2026 found a fan that can be heard but not seen, and a start-up text that reports a disk that can't be seen. On 16 Dec 2026 he agreed the PC model, and that its first small stage comes with this change.
