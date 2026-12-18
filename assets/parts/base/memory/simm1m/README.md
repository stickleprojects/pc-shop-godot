# Memory module simm1m

A 1 MB (1024 KB) 30-pin SIMM (single in-line memory module). Our own drawing (`build.py`), no brand. It fits a `memory-30pin` socket (the board's `slot.memory.1` to `slot.memory.4`); its `kilobytes` fact is what the start-up text adds up.

## Sizes (source)

- Board 3.5 in long (88.9 mm), 0.5 in high (12.7 mm), 1.19 to 1.35 mm thick, 30 contacts at 0.1 in, chips on one side: MSC Vertriebs GmbH, *MSC 991100J3NS 1Mx9 DRAM SIMM data sheet*, DS-1.02.01.02, Rev. 09 / 1999, package dimensions, https://zxgit.org/RomanRom2/simm30/raw/branch/master/datasheet/dram-module-1Mx4.pdf. The module is built from two 1M x 4 chips and one 1M x 1 chip (the ninth bit, parity), 20-pin SOJ packages.
- Capacities of 30-pin modules: 256 KB, 1 MB, 4 MB, 16 MB; they take 5 V: Wikipedia, *SIMM*, https://en.wikipedia.org/wiki/SIMM.
- Power: see `part.json` (the same data sheet, DC and operating characteristics).

## What makes it recognisable (stereotype)

A 30-pin memory module is a thin green card with a row of gold contacts along its lower edge and a few black chips in a row along its face, standing upright in a long black socket (source: Wikipedia, *SIMM*, above, and the data sheet's package drawing). The features drawn:

1. A thin green board, long and low.
2. A row of 30 gold contacts along the lower edge, on both faces.
3. Three black chips in a row on the front face, two long and one short.
4. Small silvery capacitors between the chips.
5. A hole at each end.
6. It stands in a long dark socket of the board, four modules side by side.

The check on pictures is in `changes/0026-real-inside/ac27/memory/`.

## Recognisable features

Each feature of the part that makes it recognisable, with the views that show it (`view_N`, as in `tools/part_views.json`), or the words "not visible to the player" (such a feature does not count towards recognition).

1. A thin green board, long and low (view_1, view_2, view_3, view_4)
2. A row of 30 gold contacts along the lower edge, on both faces. Down in the socket, so not visible to the player (not visible to the player)
3. Three black chips in a row on the front face, two long and one short (view_1, view_3, view_4)
4. Small silvery capacitors between the chips (view_1, view_3)
5. A hole at each end. Too small to make out at 640x480 from a view the player can reach (not visible to the player)
6. It stands in a long dark socket of the board, four modules side by side (view_1, view_2, view_3, view_4)

Rear or connector end: no features there.

## Credits

Made for this project: our own drawing (`build.py`), no brand, no outside model or texture. The sizes and figures above name their sources.
