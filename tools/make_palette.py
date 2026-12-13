#!/usr/bin/env python3
"""Writes assets/palette/palette.gpl: our own 256-colour palette (a GIMP palette file).

16 neutrals from black to white, then 15 hues, each in 16 steps (4 lightnesses x 4 saturations), so
every hue has a few shades to light a surface with. The game's colour limit (palette mode) is this
table; tools/make_palette_lut.py turns it into the lookup texture the post-process shader reads.

Usage: tools/make_palette.py [OUT.gpl]
"""

import colorsys
import sys

HUES = 15
LIGHTNESSES = (0.22, 0.40, 0.58, 0.78)
SATURATIONS = (0.30, 0.50, 0.70, 0.90)
NEUTRALS = 16


def colours() -> list[tuple[int, int, int]]:
    table = []
    for n in range(NEUTRALS):
        # A slightly warm grey ramp: the case is beige, and pure greys look cold beside it.
        v = n / (NEUTRALS - 1)
        r, g, b = v, v * 0.98, v * 0.93 if n < NEUTRALS - 1 else v
        table.append((round(r * 255), round(g * 255), round(b * 255)))
    for h in range(HUES):
        for lightness in LIGHTNESSES:
            for saturation in SATURATIONS:
                r, g, b = colorsys.hls_to_rgb(h / HUES, lightness, saturation)
                table.append((round(r * 255), round(g * 255), round(b * 255)))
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
