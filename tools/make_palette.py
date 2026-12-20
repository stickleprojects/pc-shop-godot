#!/usr/bin/env python3
"""Writes src/Game/assets/palette/palette.gpl: our own 256-colour palette (a GIMP palette file).

Three parts:
- 16 pure greys from black to white;
- three ramps of 20 lightnesses each, in the hues of the surfaces that fill the screen: the bench's
  tan, the case's beige and the backdrop's blue. A lit surface shades smoothly from near to far, and
  with only a coarse grid of colours the nearest one flipped between hues (a tan bench banded into pink
  and grey stripes); with a ramp of its own hue the shades step in lightness only;
- 12 hues (every 30 degrees) in 15 steps (5 lightnesses x 3 saturations) for everything else.

The game's colour limit (palette mode) is this table; tools/make_palette_lut.py turns it into the
lookup texture the post-process shader reads.

Usage: tools/make_palette.py [OUT.gpl]
"""

import colorsys
import sys

HUES = 12
LIGHTNESSES = (0.22, 0.38, 0.54, 0.70, 0.86)
SATURATIONS = (0.30, 0.55, 0.85)
GREYS = 16
# (hue in degrees, saturation) of the surfaces that fill the screen, each in RAMP_STEPS lightnesses.
RAMPS = ((29, 0.34), (45, 0.24), (219, 0.47))
RAMP_STEPS = 20
RAMP_LOW, RAMP_HIGH = 0.30, 0.95


def colours() -> list[tuple[int, int, int]]:
    table = []

    def add(h: float, lightness: float, saturation: float) -> None:
        r, g, b = colorsys.hls_to_rgb(h, lightness, saturation)
        table.append((round(r * 255), round(g * 255), round(b * 255)))

    for n in range(GREYS):
        v = round(n / (GREYS - 1) * 255)
        table.append((v, v, v))
    for hue, saturation in RAMPS:
        for step in range(RAMP_STEPS):
            add(hue / 360, RAMP_LOW + (RAMP_HIGH - RAMP_LOW) * step / (RAMP_STEPS - 1), saturation)
    for h in range(HUES):
        for lightness in LIGHTNESSES:
            for saturation in SATURATIONS:
                add(h / HUES, lightness, saturation)
    return table


def main(out: str) -> None:
    table = colours()
    assert len(table) == 256 and len(set(table)) == 256, "the palette must be 256 distinct colours"
    lines = ["GIMP Palette", "Name: PC Shop", "Columns: 16", "#"]
    for r, g, b in table:
        lines.append(f"{r:3d} {g:3d} {b:3d}\t#{r:02x}{g:02x}{b:02x}")
    with open(out, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "assets/palette/palette.gpl")
