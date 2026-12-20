"""TEST LIBRARY (never shipped): the power supply psu-twin, a box with two fan slots, `slot.fan` and `slot.fan_rear`. The fan fan-twin has a slot of its own with the second one's name, so a job that
fits fan-twin in the first slot and another fan in the second shows that each slot is found among its own part's points and not among the parts already hanging under it (0019 review).

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

This file only runs inside Blender.
"""

from __future__ import annotations

import math
import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 7, "tools"))

from models.shared import Builder, add_empty, export_glb, reset_scene  # noqa: E402

SIZE = (0.172, 0.14, 0.085)
OUT_OF_SIDE = math.radians(90)  # the turn about y that takes up (+Z) to out of the right side (+x): the fan slots' rotation
MAINS_POINT = (-0.06, 0.07925, 0.0)  # the shipped supply's inlet, from the box's middle: this box has none of its own


def build_power_supply() -> bpy.types.Object:
    """A plain box, origin at its middle, with its two fan slots on its right side face, one each side of the middle."""
    p = Builder()
    p.box((0.0, 0.0, 0.0), SIZE, "red", ("-z", "+y"))
    psu = p.finish("twin_supply_unit", "Label in the model")
    add_empty("slot.fan", (SIZE[0] / 2, -0.03, 0.0), psu, (0.0, OUT_OF_SIDE, 0.0))
    add_empty("slot.fan_rear", (SIZE[0] / 2, 0.03, 0.0), psu, (0.0, OUT_OF_SIDE, 0.0))
    add_empty("point.mains", MAINS_POINT, psu)  # where the plugged cable goes, at the case's inlet
    return psu


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_power_supply(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
