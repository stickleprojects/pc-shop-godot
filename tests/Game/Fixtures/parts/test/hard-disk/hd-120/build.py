"""TEST LIBRARY (never shipped): the hard disk hd-120, a gold disk with a red label strip, holding 120 megabytes. Its node is named differently from the shipped disk's, and its model's label differs from its name in part.json.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the disk, and its up axis (+Z in Blender, +Y in Godot) points out of the front of the case: the way a
part fitted in a drive bay comes out (docs/model-data.md, "Which way a slot faces"). The case's point `slot.bay_525_upper` has the same
origin and turn, so the disk stands where it always stood. It is a 3.5-inch disk (`fits` is
`drive-3.5` in part.json) that goes in the shipped drive cage's slot.

This file only runs inside Blender.
"""

from __future__ import annotations

import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 7, "tools"))

from models.shared import Builder, export_glb, reset_scene  # noqa: E402

# The disk is first drawn in the frame it stands in, in the case (x across, y front to back, z up), as it was when the case's model held it.
CAGE_X = 0.13  # the cage's middle (x), where the disk stands
DISK_CENTRE = (CAGE_X, -0.10, 0.125)  # a 3.5-inch disk held in the cage, front right behind the bays, high so it shows over the bezel
DISK_SIZE = (0.100, 0.146, 0.034)
OUT_OF_FRONT = math.radians(90)  # the turn about x that takes the case's up (+Z) to out of the front (-Y): the slot point's rotation


def build_hard_disk() -> bpy.types.Object:
    """The disk, turned from the case's frame into the part's own: origin at the middle of the disk, up axis out of the front."""
    d = Builder()
    dx, dy, dz = DISK_CENTRE
    d.box(DISK_CENTRE, DISK_SIZE, "gold", ("-z",))
    # the disk's label strip and its connector end, so the top reads as a drive and not a block
    d.box((dx, dy, dz + DISK_SIZE[2] / 2 + 0.0005), (0.070, 0.090, 0.001), "red")
    d.box((dx, dy + DISK_SIZE[1] / 2 + 0.003, dz), (0.060, 0.006, 0.014), "gold", ("-y",))
    # into the slot's frame: the inverse of the slot point's own transform (its location is the disk's middle)
    slot = Matrix.Translation(Vector(DISK_CENTRE)) @ Matrix.Rotation(OUT_OF_FRONT, 4, "X")
    d.turn(slot.inverted())
    return d.finish("disk_drive", "Label in the model")


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_hard_disk(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
