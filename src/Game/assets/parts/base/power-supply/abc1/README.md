# Power supply abc1

An AT-style power supply: a steel box with a mains inlet at the back and a fan on its side, for the back right of a case. Our own drawing (`build.py`), no brand. It takes a fan in `slot.fan`, and supplies +5 V, +12 V, -5 V and -12 V (`part.json`).

## Sizes (source)

- Box drawn 0.172 m x 0.1405 m x 0.085 m (`build.py`). Our own size, not a standard's; the AT power supply is a steel box with the mains inlet at the back (Wikipedia, *Power supply unit (computer)*, https://en.wikipedia.org/wiki/Power_supply_unit_(computer)).
- Power: see `part.json` (IBM 5150 Hardware Reference Manual and IBM 5170 Technical Reference).

## What makes it recognisable (stereotype)

A computer power supply is a metal box with a mains socket, a fan, a rating label, a mains switch (the IBM PC, XT and AT supplies had a line-voltage switch) and a bundle of wires that ends in plugs (source: Wikipedia, *Power supply unit (computer)*, https://en.wikipedia.org/wiki/Power_supply_unit_(computer): the fan, the "line-voltage power switch", the labelled ratings, the wires and connectors to the board). The features drawn:

1. A pale steel box, plain and square-cornered, standing at the back right.
2. A rating label on the top: a pale rectangle with printed lines.
3. Rows of dark vent slots: along the top near the fan, and across the left face.
4. A round opening on the right face for the fan, with a screw at each of its four corners (the fan is a part of its own, in `slot.fan`).
5. A mains switch on the front face: a dark housing with a stepped rocker.
6. A bundle of coloured wires (red, yellow, black, white, blue) out of the front face, ending in a white plug.
7. The mains inlet on the back, with its three pins (its shroud reaches 0.009 m out of the back face).

The check on pictures is in `changes/0026-real-inside/ac27/power_supply/`.

## Recognisable features

Each feature of the part that makes it recognisable, with the views that show it (`view_N`, as in `tools/part_views.json`), or the words "not visible to the player" (such a feature does not count towards recognition).

1. A pale steel box, plain and square-cornered, standing at the back right (view_2, view_3)
2. A rating label on the top: a pale rectangle with printed lines (view_3)
3. Rows of dark vent slots: along the top near the fan, and across the left face (view_1, view_3, view_4)
4. A round opening on the right face for the fan, with a screw at each of its four corners (view_1, view_4)
5. A mains switch on the front face: a dark housing with a stepped rocker (view_1, view_3)
6. A bundle of coloured wires out of the front face, ending in a white plug (view_1, view_3)
7. The mains inlet on the back, with its three pins (view_2)

## Credits

Made for this project: our own drawing (`build.py`), no brand, no outside model or texture. The sizes and figures above name their sources.
