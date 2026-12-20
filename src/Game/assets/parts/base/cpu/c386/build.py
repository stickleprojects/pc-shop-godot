"""The CPU c386: a 32-bit processor in a square flat pack, with its pin-1 mark, label and rows of leads on all four sides, our own drawing with no brand.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the chip's underside, and its up axis (+Z in Blender, +Y in Godot) is up: the way a part fitted in the
motherboard's `slot.cpu` comes out (docs/model-data.md, "Which way a slot faces"). The point has the same origin and no turn. The sizes are in
README.md (the Intel386 DX 132-lead flat pack: a 24.1 mm square body, leads out to 27.4 mm).

This file only runs inside Blender.
"""

from __future__ import annotations

import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 7, "tools"))

from models.shared import Builder, export_glb, reset_scene  # noqa: E402

BODY = 0.0241  # the body's side (D1, E1)
BODY_HEIGHT = 0.0034  # from the standoff to the top of the body (the package is 4.2 mm high with the standoff)
STANDOFF = 0.0008  # the body stands this far above the board (A1)
LEAD_REACH = 0.0274  # lead tip to lead tip (D, E)
LEADS_PER_SIDE = 33  # a 132-lead flat pack: 33 leads on each side
LEAD_WIDTH, LEAD_THICK = 0.0004, 0.0004
BUMPER = 0.0038  # the corner bumpers
LABEL = (0.016, 0.007)  # the pale maker's label on top, and its dark print
PIN_ONE = 0.0030  # the pin-1 corner's dot


def build_cpu() -> bpy.types.Object:
    """The body with its label and pin-1 dot, the four rows of leads and the corner bumpers."""
    d = Builder()
    half = BODY / 2
    d.box((0, 0, STANDOFF + BODY_HEIGHT / 2), (BODY, BODY, BODY_HEIGHT), "chip")
    top = STANDOFF + BODY_HEIGHT
    d.box((0, -0.003, top + 0.0002), (LABEL[0], LABEL[1], 0.0004), "silk", ("-z",))
    d.box((0, -0.003, top + 0.0006), (LABEL[0] * 0.8, LABEL[1] * 0.3, 0.0003), "case_dark", ("-z",))
    d.box((-half + 0.0035, -half + 0.0035, top + 0.0003), (PIN_ONE, PIN_ONE, 0.0004), "silk", ("-z",))
    pitch = BODY * 0.9 / LEADS_PER_SIDE
    out = (LEAD_REACH - BODY) / 2  # how far a lead sticks out of the body
    for i in range(LEADS_PER_SIDE):
        along = (i - (LEADS_PER_SIDE - 1) / 2) * pitch
        for side in (-1, 1):
            # a lead leaves the body at mid-height, then bends down to the board: a flat strip out, a short foot down
            d.box((side * (half + out / 2), along, STANDOFF + 0.0012), (out, LEAD_WIDTH, LEAD_THICK), "steel", ("-z",))
            d.box((side * (half + out - LEAD_THICK / 2), along, STANDOFF / 2 + 0.0004), (LEAD_THICK, LEAD_WIDTH, STANDOFF + 0.0008), "steel", ("-z",))
            d.box((along, side * (half + out / 2), STANDOFF + 0.0012), (LEAD_WIDTH, out, LEAD_THICK), "steel", ("-z",))
            d.box((along, side * (half + out - LEAD_THICK / 2), STANDOFF / 2 + 0.0004), (LEAD_WIDTH, LEAD_THICK, STANDOFF + 0.0008), "steel", ("-z",))
    for sx in (-1, 1):
        for sy in (-1, 1):
            d.box((sx * (half + BUMPER / 2 - 0.0006), sy * (half + BUMPER / 2 - 0.0006), STANDOFF + BODY_HEIGHT / 2), (BUMPER, BUMPER, BODY_HEIGHT * 0.8), "chip", ("-z",))
    return d.finish("cpu", "CPU")


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_cpu(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
