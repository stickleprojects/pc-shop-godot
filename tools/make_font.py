#!/usr/bin/env python3
"""Writes the label font (src/Game/assets/fonts/label.png and label.fnt, a BMFont text pair Godot imports).

The glyphs are the ASCII range (and the pound sign) of Terminus Font 14 (bold), an 8x14 pixel font by Dimitar Toshkov
Zhekov, under the SIL Open Font License 1.1; see src/Game/assets/fonts/README.md. It is read from the
system's fonts-terminus-otb package (/usr/share/fonts/opentype/terminus/ter-u14b_unicode.otb) or
the path given as the first argument. The result is a derivative of it, named "Shop Label" so the
Reserved Font Name is not used.

Run: python3 tools/make_font.py [path/to/ter-u14b_unicode.otb]
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

SOURCE = "/usr/share/fonts/opentype/terminus/ter-u14b_unicode.otb"
CELL_W, CELL_H = 8, 14
COLUMNS = 16
FIRST, LAST = 32, 126
# Beyond ASCII: the pound sign, which the game writes its money with.
EXTRA = (0xA3,)
OUT = Path(__file__).resolve().parent.parent / "src" / "Game" / "assets" / "fonts"


def main() -> None:
    source = sys.argv[1] if len(sys.argv) > 1 else SOURCE
    font = ImageFont.truetype(source, CELL_H)
    codes = [*range(FIRST, LAST + 1), *EXTRA]
    count = len(codes)
    rows = (count + COLUMNS - 1) // COLUMNS
    atlas = Image.new("RGBA", (COLUMNS * CELL_W, rows * CELL_H), (255, 255, 255, 0))
    lines = [
        f'info face="Shop Label" size={CELL_H} bold=0 italic=0 charset="" unicode=1 stretchH=100 smooth=0 aa=1 padding=0,0,0,0 spacing=0,0',
        f"common lineHeight={CELL_H} base=11 scaleW={atlas.width} scaleH={atlas.height} pages=1 packed=0",
        'page id=0 file="label.png"',
        f"chars count={count}",
    ]
    for n, code in enumerate(codes):
        glyph = Image.new("L", (CELL_W, CELL_H), 0)
        ImageDraw.Draw(glyph).text((0, 0), chr(code), font=font, fill=255)
        cx, cy = (n % COLUMNS) * CELL_W, (n // COLUMNS) * CELL_H
        for y in range(CELL_H):
            for x in range(CELL_W):
                if glyph.getpixel((x, y)) > 127:
                    atlas.putpixel((cx + x, cy + y), (255, 255, 255, 255))
        lines.append(
            f"char id={code} x={cx} y={cy} width={CELL_W} height={CELL_H} xoffset=0 yoffset=0 xadvance={CELL_W} page=0 chnl=15"
        )
    OUT.mkdir(parents=True, exist_ok=True)
    atlas.save(OUT / "label.png")
    (OUT / "label.fnt").write_text("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
