#!/usr/bin/env python3
"""Draw the screwdriver's and the held plug's mouse cursors and the empty hand's button icon, with the Python standard library only.

    tools/make_cursors.py            # writes src/Game/assets/ui/cursor_screwdriver.png, cursor_plug.png and icon_hand.png

Both are pixel art drawn here from a few lines and boxes (nothing sampled from, or modelled on, another
game's art): a 16 by 16 picture, every pixel doubled for the cursor (32 by 32, so it is as crisp on the
window as the scene is), left at 16 by 16 for the button. A black outline is added round the drawing. A run
always makes the same files.

The cursor's hot spot is the screwdriver's tip, and the held plug's front corner at the same pixel: TIP below,
in the doubled picture's pixels, is what the game passes to Input.SetCustomMouseCursor.
"""

from __future__ import annotations

import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "src" / "Game" / "assets" / "ui"
SIZE = 16
DOUBLE = 2

Pixels = list[list[tuple[int, int, int, int]]]

CLEAR = (0, 0, 0, 0)
BLACK = (10, 10, 16, 255)
STEEL = (190, 198, 208, 255)
RED = (200, 60, 40, 255)
RED_LIGHT = (232, 110, 80, 255)
SKIN = (238, 190, 140, 255)
SKIN_SHADE = (205, 150, 105, 255)
PLUG_WHITE = (232, 232, 218, 255)
PLUG_SHADE = (180, 180, 168, 255)
LEAD = (60, 60, 64, 255)
GOLD = (220, 180, 60, 255)

# The screwdriver's tip: where its shaft meets the corner of the picture, in the 16 by 16 picture.
TIP_X, TIP_Y = 1, 14


def blank() -> Pixels:
    return [[CLEAR] * SIZE for _ in range(SIZE)]


def put(img: Pixels, x: int, y: int, colour: tuple[int, int, int, int]) -> None:
    if 0 <= x < SIZE and 0 <= y < SIZE:
        img[y][x] = colour


def outline(img: Pixels) -> None:
    """Black on every clear pixel that touches a drawn one (sides and corners)."""
    drawn = [[p[3] != 0 for p in row] for row in img]
    for y in range(SIZE):
        for x in range(SIZE):
            if drawn[y][x]:
                continue
            if any(
                0 <= x + dx < SIZE and 0 <= y + dy < SIZE and drawn[y + dy][x + dx]
                for dx in (-1, 0, 1)
                for dy in (-1, 0, 1)
            ):
                img[y][x] = BLACK


def screwdriver() -> Pixels:
    """A flat-blade screwdriver lying on the diagonal: the blade's tip at the bottom left, the red handle at the top right."""
    img = blank()
    # the shaft, one pixel wide, from the tip up and to the right
    for i in range(8):
        put(img, TIP_X + i, TIP_Y - i, STEEL)
    # the tip is a little wider: the flat blade
    put(img, TIP_X + 1, TIP_Y, STEEL)
    put(img, TIP_X, TIP_Y - 1, STEEL)
    # the handle, three pixels thick along the diagonal, with a lighter edge
    for i in range(8, 13):
        x, y = TIP_X + i, TIP_Y - i
        put(img, x, y, RED)
        put(img, x + 1, y, RED)
        put(img, x, y + 1, RED)
        put(img, x - 1, y, RED_LIGHT)
        put(img, x, y - 1, RED_LIGHT)
    outline(img)
    return img


def hand() -> Pixels:
    """An open hand, palm towards the eye: four fingers up, a thumb out to the left."""
    img = blank()
    for x0, top in ((3, 3), (6, 1), (9, 1), (12, 2)):  # four fingers, two pixels wide with a pixel between
        for x in (x0, x0 + 1):
            for y in range(top, 8):
                put(img, x, y, SKIN)
    for x in range(3, 14):  # the palm
        for y in range(8, 14):
            put(img, x, y, SKIN)
    for i in range(4):  # the thumb, sloping out to the left
        put(img, 2 - i // 2, 11 - i, SKIN)
        put(img, 3 - i // 2, 11 - i, SKIN)
    for x in range(3, 14):  # a shaded heel of the palm
        put(img, x, 13, SKIN_SHADE)
    outline(img)
    return img


def plug() -> Pixels:
    """A cable's plug held by its lead (change 0038): a pale square housing at the bottom left, its front corner at the tip with a row of gold pins, the dark lead rising to the top right."""
    img = blank()
    # the lead, two pixels thick along the diagonal, from the housing's back corner up and to the right
    for i in range(5, 14):
        put(img, TIP_X + i, TIP_Y - i, LEAD)
        put(img, TIP_X + i + 1, TIP_Y - i, LEAD)
    # the housing, five pixels square, with a shaded back edge
    for x in range(TIP_X, TIP_X + 5):
        for y in range(TIP_Y - 4, TIP_Y + 1):
            put(img, x, y, PLUG_WHITE)
    for i in range(5):
        put(img, TIP_X + 4, TIP_Y - i, PLUG_SHADE)
        put(img, TIP_X + i, TIP_Y - 4, PLUG_SHADE)
    # the pins along the front edge and the front corner
    for i in range(0, 4, 2):
        put(img, TIP_X, TIP_Y - i, GOLD)
        put(img, TIP_X + i, TIP_Y, GOLD)
    outline(img)
    return img


def scaled(img: Pixels, factor: int) -> Pixels:
    out: Pixels = []
    for row in img:
        wide = [p for p in row for _ in range(factor)]
        out.extend([list(wide) for _ in range(factor)])
    return out


def png(img: Pixels) -> bytes:
    """An 8-bit RGBA PNG (no filter on any row)."""
    height, width = len(img), len(img[0])
    raw = b"".join(b"\x00" + bytes(c for p in row for c in p) for row in img)

    def chunk(kind: bytes, data: bytes) -> bytes:
        body = kind + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    return (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(raw, 9))
        + chunk(b"IEND", b"")
    )


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "cursor_screwdriver.png").write_bytes(png(scaled(screwdriver(), DOUBLE)))
    (OUT / "cursor_plug.png").write_bytes(png(scaled(plug(), DOUBLE)))
    (OUT / "icon_hand.png").write_bytes(png(hand()))
    print("make_cursors: wrote", OUT / "cursor_screwdriver.png", OUT / "cursor_plug.png", "and", OUT / "icon_hand.png")


if __name__ == "__main__":
    main()
