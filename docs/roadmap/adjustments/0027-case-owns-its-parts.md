# Adjustment 0027: The case owns what is inside it joins M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0032-case-owns-its-parts](../../../changes/0032-case-owns-its-parts/)

## What changes

M3 (Inside the machine) takes 0032-case-owns-its-parts: the case owns its cover, screws and what is inside it, the power supply supplies the power and the player plugs the mains cable in, and a motherboard owns the ISA connector and POST. M3's goal and exit criteria don't change.

## Why

On 20 Dec 2026, reviewing the code, Kieron found that no part of the core owns the case, and that the machine starts with no mains. M3's exit criterion that whatever holds a part in place has to come off first, with a refusal that shows its reason, needs that owner (Kieron, 20 Dec 2026).
