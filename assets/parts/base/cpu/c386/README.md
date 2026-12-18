# CPU c386

A 32-bit processor in a square plastic flat pack with leads on all four sides, of the 80386 class. Our own drawing (`build.py`), no brand. It fits a `cpu-socket` (the board's `slot.cpu`).

## Sizes (source)

- Body 24.1 mm square (0.0241 m), 4.2 mm high with its standoff, leads out to 27.4 mm tip to tip (0.0274 m), 132 leads at 0.025 in pitch, 33 on each side: Intel, *Intel386 DX Microprocessor (PQFP Supplement)*, order number 241267-003, January 1994, Table 2.1 (132 lead plastic quad flat pack), https://datasheets.chipdb.org/Intel/x86/386/datashts/24126703.PDF.
- Power: see `part.json` (the same data sheet, DC characteristics, ICC at 25 MHz: typical 240 mA, maximum 320 mA, at +5 V).

## What makes it recognisable (stereotype)

A processor is the biggest and most prominent chip on the board: a square black package with the maker's label on top and a pin-1 mark in one corner, with a row of leads on each side (source: the Intel data sheet above, package outline and its pin-1 corner; Wikipedia, *Intel 80386*, https://en.wikipedia.org/wiki/Intel_80386, which shows the package). The features drawn:

1. A square black body, the biggest chip on the board.
2. A pale label on top with a dark print band.
3. A pale pin-1 dot in one corner.
4. A row of 33 thin metal leads out of each of the four sides.
5. A bumper at each corner.
6. It stands on a pale metal square socket pad of the board, towards the back of the board where it shows from the front.

The check on pictures is in `changes/0026-real-inside/ac27/cpu/`.

## Recognisable features

Each feature of the part that makes it recognisable, with the views that show it (`view_N`, as in `tools/part_views.json`), or the words "not visible to the player" (such a feature does not count towards recognition).

1. A square black body, the biggest chip on the board (view_1, view_2, view_3, view_4)
2. A pale label on top with a dark print band (view_1, view_3, view_4)
3. A pale pin-1 dot in one corner (view_3)
4. A row of 33 thin metal leads out of each of the four sides (view_1, view_4)
5. A bumper at each corner. Too small to make out at 640x480 from a view the player can reach (not visible to the player)
6. It stands on a pale metal square socket pad of the board, towards the back of the board (view_2, view_3)

Rear or connector end: no features there.

## Credits

Made for this project: our own drawing (`build.py`), no brand, no outside model or texture. The sizes and figures above name their sources.
