# Adjustment 0025: A stricter recognisable-parts check joins M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0030-recognisable-parts](../../../changes/0030-recognisable-parts/)

## What changes

M3 (Inside the machine) takes 0030-recognisable-parts, process tooling for the parts: the written protocol for checking that a part is recognisable, with recorded prompts, views chosen per feature, a mark on the part alone and a negative control, and a re-check of 0026's eight parts. M3's goal and exit criteria don't change; it is how the exit criterion "each recognisable at 640×480" is judged.

## Why

Kieron challenged 0026's check on #132 ("there is no way you can tell this is a hdd"). It sits in M3 because 0026 and 0028 belong there and 0028 must not build on the old method.
