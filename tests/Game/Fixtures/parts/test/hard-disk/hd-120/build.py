"""TEST LIBRARY (never shipped): the hard disk hd-120, a gold disk with a red label strip in the same cage, holding 120 megabytes. Its node is named differently from the shipped disk's, and its model's label differs from its name in part.json.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the disk, and its up axis (+Z in Blender, +Y in Godot) points out of the front of the case: the way a
part fitted in a drive bay comes out (docs/model-data.md, "Which way a slot faces"). The case's point `slot.bay_525_upper` has the same
origin and turn, so the disk stands where it always stood. The cage's side plates reach down to the motherboard, so this part is a 5.25-inch
drive (`fits` is `drive-5.25` in part.json) even though the disk in it is a 3.5-inch one.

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
CAGE_X, CAGE_WIDTH = 0.13, 0.150  # the disk's cage is a 5.25-inch one: as wide as the bay covers on the front (0017, Kieron, 16 Dec 2026), on the same x
DISK_CENTRE = (CAGE_X, -0.10, 0.125)  # a 3.5-inch disk held in the cage, front right behind the bays, high so it shows over the bezel
DISK_SIZE = (0.100, 0.146, 0.034)
DISK_BOTTOM = DISK_CENTRE[2] - DISK_SIZE[2] / 2
CAGE_FLOOR = 0.041  # the top of the case's motherboard (z), where the cage's side plates stand
BRACKET_RAIL = 0.008  # the cage's two side plates, at the bay's left and right edges, from the motherboard up to the disk's underside
CAGE_LIP, CAGE_LIP_THICK = 0.014, 0.003  # the lip folded in along each side plate's top edge
CAGE_RAIL_FRACTION, CAGE_RAIL_HEIGHT = 0.8, 0.012  # the side rail between plate and disk: its length as a fraction of the disk's, and its height
CAGE_SCREWS, CAGE_SCREW_PITCH, CAGE_SCREW_RADIUS, CAGE_SCREW_HEIGHT = 3, 0.040, 0.0045, 0.003  # screw heads on each plate's outer face: how many, their spacing, size
CAGE_SHELF = 0.003  # the plate across the cage under the disk that carries it
CAGE_SCREW_SEGMENTS = 8
OUT_OF_FRONT = math.radians(90)  # the turn about x that takes the case's up (+Z) to out of the front (-Y): the slot point's rotation


def build_hard_disk() -> bpy.types.Object:
    """The disk and its cage, turned from the case's frame into the part's own: origin at the middle of the disk, up axis out of the front."""
    d = Builder()
    dx, dy, dz = DISK_CENTRE
    d.box(DISK_CENTRE, DISK_SIZE, "gold", ("-z",))
    # the disk's label strip and its connector end, so the top reads as a drive and not a block
    d.box((dx, dy, dz + DISK_SIZE[2] / 2 + 0.0005), (0.070, 0.090, 0.001), "red")
    d.box((dx, dy + DISK_SIZE[1] / 2 + 0.003, dz), (0.060, 0.006, 0.014), "gold", ("-y",))
    rail_h = DISK_BOTTOM - CAGE_FLOOR
    d.box((CAGE_X, dy, DISK_BOTTOM - CAGE_SHELF / 2), (CAGE_WIDTH, DISK_SIZE[1], CAGE_SHELF), "steel_dark", ("-z",))
    plate_out = CAGE_WIDTH / 2 - CAGE_SCREW_HEIGHT  # the plates' outer face: the screw heads on it reach the cage's full width
    plate_x = plate_out - BRACKET_RAIL / 2
    for sx in (-1, 1):
        # a side plate from the motherboard to the top of the disk, with an inward lip along its top edge
        plate_h = rail_h + DISK_SIZE[2]
        d.box((CAGE_X + sx * plate_x, dy, CAGE_FLOOR + plate_h / 2), (BRACKET_RAIL, DISK_SIZE[1], plate_h), "steel_dark", ("-z",))
        d.box(
            (CAGE_X + sx * (plate_out - BRACKET_RAIL - CAGE_LIP / 2), dy, DISK_BOTTOM + DISK_SIZE[2] - CAGE_LIP_THICK / 2),
            (CAGE_LIP, DISK_SIZE[1], CAGE_LIP_THICK),
            "steel_dark",
        )
        # the side rail: the strip that carries the smaller disk, between the plate and the disk's side
        rail_w = plate_out - BRACKET_RAIL - DISK_SIZE[0] / 2
        d.box(
            (CAGE_X + sx * (DISK_SIZE[0] / 2 + rail_w / 2), dy, dz),
            (rail_w, DISK_SIZE[1] * CAGE_RAIL_FRACTION, CAGE_RAIL_HEIGHT),
            "steel",
        )
        # screw heads: on the plate's outer face, and on the lip's top
        for k in range(CAGE_SCREWS):
            sy = dy + (k - (CAGE_SCREWS - 1) / 2) * CAGE_SCREW_PITCH
            d.cylinder_x(
                (CAGE_X + sx * (plate_out + CAGE_SCREW_HEIGHT / 2), sy, dz), CAGE_SCREW_RADIUS, CAGE_SCREW_HEIGHT, CAGE_SCREW_SEGMENTS, "steel"
            )
            d.cylinder_z(
                (CAGE_X + sx * (plate_out - BRACKET_RAIL - CAGE_LIP / 2), sy, DISK_BOTTOM + DISK_SIZE[2] + CAGE_SCREW_HEIGHT / 2),
                CAGE_SCREW_RADIUS,
                CAGE_SCREW_HEIGHT,
                CAGE_SCREW_SEGMENTS,
                "steel",
            )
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
