# Power supply abc1

An AT-style power supply: a steel box with a mains inlet at the back and a fan on its side, standing at the back right of the case. Our own drawing (`build.py`), no brand. It takes a fan in `slot.fan`, and supplies +5 V, +12 V, -5 V and -12 V (`part.json`).

## Sizes (source)

- Box drawn 0.172 m x 0.1405 m x 0.085 m (`build.py`), so that its back face is on the case's back panel. The case, not a standard, sets the size; the AT power supply is a steel box with the mains inlet at the back (Wikipedia, *Power supply unit (computer)*, https://en.wikipedia.org/wiki/Power_supply_unit_(computer)).
- Power: see `part.json` (IBM 5150 Hardware Reference Manual and IBM 5170 Technical Reference).

## What makes it recognisable (stereotype)

A computer power supply is a metal box with a mains socket, a fan, a rating label, a mains switch (the IBM PC, XT and AT supplies had a line-voltage switch) and a bundle of wires that ends in plugs (source: Wikipedia, *Power supply unit (computer)*, https://en.wikipedia.org/wiki/Power_supply_unit_(computer): the fan, the "line-voltage power switch", the labelled ratings, the wires and connectors to the board). The features drawn:

1. A pale steel box, plain and square-cornered, standing at the back right.
2. A rating label on the top: a pale rectangle with printed lines.
3. Rows of dark vent slots: along the top near the fan, and across the left face.
4. A round opening on the right face for the fan, with a screw at each of its four corners (the fan is a part of its own, in `slot.fan`).
5. A mains switch on the front face: a dark housing with a stepped rocker.
6. A bundle of coloured wires (red, yellow, black, white, blue) out of the front face, ending in a white plug.
7. The mains inlet on the back, with its three pins (seen from behind through the hole in the case's back panel).

The check on pictures is in `changes/0026-real-inside/ac27/power_supply/`.

## Credits

Made for this project: our own drawing (`build.py`), no brand, no outside model or texture. The sizes and figures above name their sources.
