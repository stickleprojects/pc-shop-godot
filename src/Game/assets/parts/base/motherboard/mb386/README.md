# Motherboard mb386

A 386-class AT motherboard: a CPU socket, four 30-pin memory sockets, a row of six ISA expansion sockets, support chips and the connectors a board of its time has. Our own drawing (`build.py`), no brand. Its slots (`part.json`): `slot.cpu` (takes `cpu-socket`), `slot.memory.1` to `slot.memory.4` (take `memory-30pin`), `slot.isa.1` to `slot.isa.6` (take `isa`).

## Sizes (source)

- Plate drawn 0.44 m x 0.36 m x 0.004 m; everything that stands on it is a piece of its own (a labelled node listed in `part.json`), so the board's own box is the plate alone and the machine check compares each raised thing with what is round it (the sockets hold the slots). A full-size AT board is 13.8 x 12 in (351 x 305 mm) and a Baby AT board at most 13 in long and 8.5 in wide: Wikipedia, *AT (form factor)*, https://en.wikipedia.org/wiki/AT_(form_factor). Our plate is larger than the real one because the case it stands in is drawn larger, so that every part reads at 640x480 (a stated difference, not a copy).
- ISA sockets sit on 0.8 in (20.3 mm) centres: Intel, *ISA Bus Specification and Application Notes*, 12 September 1989, section 12.2, https://people.osmocom.org/laforge/tmp/Intel_ISA_Spec2.01_Sep89.pdf. Six sockets are drawn (the original PC/AT had eight: Wikipedia, *Industry Standard Architecture*, https://en.wikipedia.org/wiki/Industry_Standard_Architecture).
- Power connectors: two six-pin connectors, P8 and P9, side by side: Wikipedia, *AT (form factor)*, as above.
- The memory sockets are 0.092 m long for a 88.9 mm module (see `base/memory/simm1m`); the CPU pad is 0.036 m square for the 27.4 mm lead span of the processor (see `base/cpu/c386`).
- The board has no power figures (Kieron, 17 Dec 2026).

## What makes it recognisable (stereotype)

A PC motherboard is a green printed circuit board covered in sockets, black chips and connectors (source: Wikipedia, *Motherboard*, https://en.wikipedia.org/wiki/Motherboard: it holds the CPU, memory and the expansion slots, with the connectors for the keyboard and the power supply). The features drawn:

1. A green board with a large square processor socket and its chip.
2. Four long black memory sockets side by side, with their modules standing in them.
3. A row of six long pale expansion sockets (the ISA row), the graphics card in the first.
4. Several black chips with pin rows: two ROM chips, a larger square chip, a column of smaller chips.
5. A blue barrel battery in a dark holder.
6. A round keyboard connector on the back edge.
7. Two white power connectors with gold pins, and a four-pin speaker header.
8. Blue and dark capacitors and a metal crystal can.

The check on pictures is in `changes/0026-real-inside/ac27/motherboard/`.

## Recognisable features

Each feature of the part that makes it recognisable, with the views that show it (`view_N`, as in `tools/part_views.json`), or the words "not visible to the player" (such a feature does not count towards recognition).

1. A green board with a large square processor socket and its chip (view_1, view_3)
2. Four long black memory sockets side by side, with their modules standing in them (view_1, view_3)
3. A row of six long pale expansion sockets (the ISA row), the graphics card in the first (view_1, view_3, view_4)
4. Several black chips with pin rows: two ROM chips, a larger square chip, a column of smaller chips (view_1, view_3, view_4)
5. A blue barrel battery in a dark holder (view_3, view_4)
6. A round keyboard connector on the back edge (view_2)
7. Two white power connectors with gold pins, and a four-pin speaker header (view_3, view_4)
8. Blue and dark capacitors and a metal crystal can (view_1, view_3)

## Credits

Made for this project: our own drawing (`build.py`), no brand, no outside model or texture. The sizes and figures above name their sources.
