"""TEST LIBRARY (never shipped): the fan fan-twin, a small square fan with a slot of its own, `slot.fan_rear`, the name of the second fan slot of the power supply psu-twin, and a screw point, `screw.M3.01`, named like the case's cover screws' points (a part's own screw point must not become a cover screw).

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of its face on the power supply, and its up axis points out of the power supply's right side, the way a part fitted in a `slot.fan` comes out.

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

SIZE = (0.004, 0.05, 0.05)
OUT_OF_SIDE = math.radians(90)  # the turn about y that takes up (+Z) to out of the right side (+x)


def build_fan() -> bpy.types.Object:
    """A thin square plate, origin at its middle, with a slot on its outer face."""
    f = Builder()
    f.box((0.0, 0.0, 0.0), SIZE, "gold", ("-x",))
    fan = f.finish("twin_fan_unit", "Label in the model")
    add_empty("slot.fan_rear", (SIZE[0] / 2, 0.0, 0.0), fan, (0.0, OUT_OF_SIDE, 0.0))
    add_empty("screw.M3.01", (0.0, 0.0, 0.0), fan)
    return fan


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_fan(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
