#!/usr/bin/env python3
"""Writes src/Game/assets/palette/palette_lut.png from src/Game/assets/palette/palette.gpl.

The post-process shader (src/Game/shaders/retro_post.gdshader) snaps each screen colour to the nearest palette
colour with one texture read. The lookup is a 1024x32 image: 32 slices of 32x32, slice = blue step,
x within the slice = red step, y = green step, each step being a 5-bit channel value. A texel holds
the nearest palette colour to that colour (distance in luma and chroma, chroma counting double).

Usage: tools/make_palette_lut.py [PALETTE.gpl [OUT.png]]
"""

import struct
import sys
import zlib

import numpy as np

STEPS = 32
CHROMA_WEIGHT = 2.0  # chroma errors count double luma errors in the squared distance


def read_gpl(path: str) -> np.ndarray:
    colours = []
    with open(path, encoding="utf-8") as f:
        for line in f:
            parts = line.split()
            if len(parts) >= 3 and all(p.isdigit() for p in parts[:3]):
                colours.append([int(p) for p in parts[:3]])
    table = np.array(colours, dtype=np.float64)
    assert 0 < len(table) <= 256, "a palette has 1 to 256 colours"
    return table


def _luma_chroma(rgb: np.ndarray) -> np.ndarray:
    y = rgb @ np.array([0.299, 0.587, 0.114])
    return np.stack([y, (rgb[..., 2] - y) * 0.564, (rgb[..., 0] - y) * 0.713], axis=-1)


def _distance(a: np.ndarray, b: np.ndarray) -> np.ndarray:
    diff = _luma_chroma(a) - _luma_chroma(b)
    return diff[..., 0] ** 2 + CHROMA_WEIGHT * (diff[..., 1] ** 2 + diff[..., 2] ** 2)


def build_lut(palette: np.ndarray) -> np.ndarray:
    steps = np.arange(STEPS) * 255.0 / (STEPS - 1)
    b, g, r = np.meshgrid(steps, steps, steps, indexing="ij")  # [blue, green, red]
    wanted = np.stack([r, g, b], axis=-1).reshape(-1, 3)
    # Distance in luma and chroma, chroma counting more: a surface that falls between two shades
    # keeps its hue and jumps in lightness, instead of jumping to another hue (a tan floor to pink).
    nearest = np.argmin((_distance(wanted[:, None, :], palette[None, :, :])), axis=1)
    picked = palette[nearest].reshape(STEPS, STEPS, STEPS, 3)  # [blue, green, red, rgb]
    # slices side by side along x: [green, blue * STEPS + red]
    return np.transpose(picked, (1, 0, 2, 3)).reshape(STEPS, STEPS * STEPS, 3).astype(np.uint8)


def write_png(path: str, pixels: np.ndarray) -> None:
    height, width, _ = pixels.shape
    raw = b"".join(b"\x00" + pixels[y].tobytes() for y in range(height))

    def chunk(kind: bytes, data: bytes) -> bytes:
        body = kind + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(raw, 9)))
        f.write(chunk(b"IEND", b""))


if __name__ == "__main__":
    source = sys.argv[1] if len(sys.argv) > 1 else "assets/palette/palette.gpl"
    target = sys.argv[2] if len(sys.argv) > 2 else "assets/palette/palette_lut.png"
    write_png(target, build_lut(read_gpl(source)))
