"""The memory module simm1m: a 30-pin 1 MB module, a thin green board with three black chips along it and a row of gold contacts on its lower edge, our own drawing with no brand.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the board's lower edge, and its up axis (+Z in Blender, +Y in Godot) is up: the way a part fitted in the
motherboard's `slot.memory.N` comes out (docs/model-data.md, "Which way a slot faces"). The board's long side runs along x, its chips are on the
-y face (the front, as the module stands in its socket). The point has the same origin and no turn. The sizes are in README.md.

This file only runs inside Blender.
"""

from __future__ import annotations

import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 5, "tools"))

from models.shared import Builder, export_glb, reset_scene  # noqa: E402

LENGTH, HEIGHT, THICK = 0.0889, 0.0127, 0.00135  # 3.5 in, 0.5 in, 1.35 mm (the data sheet's package drawing)
CONTACTS, CONTACT_PITCH, CONTACT_WIDTH, CONTACT_HEIGHT = 30, 0.00254, 0.0016, 0.0042  # 30 gold contacts at 0.1 in on each face
CHIP_HEIGHT, CHIP_DEPTH, CHIP_RISE = 0.0085, 0.0032, 0.0040  # the chips' height, how far they stand off the board, and how far above the lower edge they start
BIG_CHIP, SMALL_CHIP = 0.0172, 0.0098  # two 1M x 4 chips and one 1M x 1 chip
CHIP_X = (-0.028, -0.004, 0.026)  # their middles along x
HOLE = 0.003  # the mounting hole at each end
CAP = (0.0035, 0.0012, 0.0045)  # the small decoupling capacitors between the chips


def build_memory() -> bpy.types.Object:
    """The board, its contacts on both faces, three chips and capacitors on the front, and a hole at each end."""
    d = Builder()
    d.box((0, 0, HEIGHT / 2), (LENGTH, THICK, HEIGHT), "pcb")
    for face in (-1, 1):
        for i in range(CONTACTS):
            x = (i - (CONTACTS - 1) / 2) * CONTACT_PITCH
            d.box((x, face * (THICK / 2 + 0.0001), CONTACT_HEIGHT / 2), (CONTACT_WIDTH, 0.0004, CONTACT_HEIGHT), "gold", ("-z",))
    widths = (BIG_CHIP, BIG_CHIP, SMALL_CHIP)
    for x, w in zip(CHIP_X, widths):
        d.box((x, -(THICK / 2 + CHIP_DEPTH / 2), CHIP_RISE + CHIP_HEIGHT / 2), (w, CHIP_DEPTH, CHIP_HEIGHT), "chip", ("-z",))
    for x in (-0.016, 0.0128):
        d.box((x, -(THICK / 2 + CAP[1] / 2), CHIP_RISE + CAP[2] / 2 + 0.002), CAP, "steel", ("-z",))
    for sx in (-1, 1):
        d.cylinder_y((sx * (LENGTH / 2 - 0.0035), 0, HEIGHT - 0.0035), HOLE / 2, THICK * 1.05, 8, "case_dark")
    return d.finish("memory", "Memory module")


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_memory(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
