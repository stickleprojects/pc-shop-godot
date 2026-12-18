# AC27, drive controller card (dc16): fresh sonnet agent, 4 pictures

Marked part: node `drive_controller_card` (see mapping.txt). The card stands on edge towards the front, so its parts face the right of the case and show only from a turned, raised view; the four pictures are all of that kind (`PART_PICTURES_VIEWS=side`, turn -45 to -70 degrees, tilted 30 to 45 degrees). A first try with the level views and one with the views from above showed the card edge-on and were not shown to an agent.

- view 1: "an expansion card in an ISA slot (a multi-I/O or controller card)" (medium)
- view 2: "a multi-I/O or disk controller card in an ISA slot" (medium)
- view 3: "an ISA controller or multi-I/O card" (medium-high)
- view 4: "same" (medium-high)
- overall: "a short ISA add-in card, most likely a floppy/hard-disk controller or multi-I/O card"; features seen: green PCB, 3 to 4 black chips, a pin header or connector row along the top edge, a bracket at the rear edge, the edge connector seated in an ISA slot. It could not tell a floppy controller from a multi-I/O card at this resolution.

Result: right kind in 4 of 4, no wrong name. Pass in round 1.
