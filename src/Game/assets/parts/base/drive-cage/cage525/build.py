"""The drive cage cage525: a plain 5.25-inch mounting frame (two side plates, a plate under the drive, rails and screw heads), our own drawing with no brand.
First drawing (change 0026, M1).

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the drive it holds, and its up axis (+Z in Blender, +Y in Godot) points out of the front of the case: the way a
part fitted in a drive bay comes out (docs/model-data.md, "Which way a slot faces"). The case's point `slot.bay_525_upper` has the same origin and
turn, so the cage stands where the disk and its frame always stood. Its own slot `slot.drive_35` is at the origin, turned the same way, so the
3.5-inch disk goes where it always stood. The side plates run down 0.067 m below the disk's underside (the cage's own plate height), so the cage is a 5.25-inch part (`fits` is `drive-5.25`).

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

from models.shared import Builder, add_empty, add_screw_point, export_glb, reset_scene  # noqa: E402

# The disk is first drawn in the frame it stands in, in the case (x across, y front to back, z up), as it was when the case's model held it.
CAGE_X, CAGE_WIDTH = 0.13, 0.150  # the disk's cage is a 5.25-inch one: as wide as the bay covers on the front (0017, Kieron, 16 Dec 2026), on the same x
DISK_CENTRE = (CAGE_X, -0.10, 0.125)  # a 3.5-inch disk held in the cage, front right behind the bays, high so it shows over the bezel
DISK_SIZE = (0.100, 0.146, 0.034)
DISK_BOTTOM = DISK_CENTRE[2] - DISK_SIZE[2] / 2
PLATE_BASE = 0.041  # the z the cage's side plates start at, in the frame the cage is drawn in: the cage's own plate height (they run 0.067 m below the disk's underside), not a measure of anything else in the case
BRACKET_RAIL = 0.008  # the cage's two side plates, at the bay's left and right edges, from their base up to the disk's underside
CAGE_LIP, CAGE_LIP_THICK = 0.014, 0.003  # the lip folded in along each side plate's top edge
CAGE_RAIL_FRACTION, CAGE_RAIL_HEIGHT = 0.8, 0.012  # the side rail between plate and disk: its length as a fraction of the disk's, and its height
CAGE_SCREWS, CAGE_SCREW_PITCH, CAGE_SCREW_RADIUS, CAGE_SCREW_HEIGHT = 3, 0.040, 0.0045, 0.003  # screw heads on each plate's outer face: how many, their spacing, size
CAGE_STRAP_DEPTH = 0.010  # the cross strap at each end of the cage: its length along the cage
CAGE_SLOT_PITCH, CAGE_SLOT_LENGTH, CAGE_SLOT_HEIGHT, CAGE_SLOT_RISE = 0.020, 0.030, 0.010, 0.020  # the vent slots in each plate: spacing from the middle, length, height, how far under the disk's underside
CAGE_SHELF = 0.003  # the plate across the cage under the disk that carries it
CAGE_SCREW_SEGMENTS = 8
HAND_VIEW = [0.0, 0.0, 0.0]  # hand.view: the Godot-space turn in degrees the cage comes up with in the hand view (as it stands in the case)
FIRST_HEAD = 0  # the head nearest the front on each plate and each lip is not drawn: a real screw is drawn there (change 0036)
OUT_OF_FRONT = math.radians(90)  # the turn about x that takes the case's up (+Z) to out of the front (-Y): the slot point's rotation



def build_drive_cage() -> bpy.types.Object:
    """The cage's shelf, side plates, lips, rails and screw heads, turned from the case's frame into the part's own: origin at the middle of the drive."""
    d = Builder()
    _, dy, dz = DISK_CENTRE
    rail_h = DISK_BOTTOM - PLATE_BASE
    d.box((CAGE_X, dy, DISK_BOTTOM - CAGE_SHELF / 2), (CAGE_WIDTH, DISK_SIZE[1], CAGE_SHELF), "steel_dark", ("-z",))
    plate_out = CAGE_WIDTH / 2 - CAGE_SCREW_HEIGHT  # the plates' outer face: the screw heads on it reach the cage's full width
    plate_x = plate_out - BRACKET_RAIL / 2
    for sx in (-1, 1):
        # a side plate from the plates' base to the top of the disk, with an inward lip along its top edge
        plate_h = rail_h + DISK_SIZE[2]
        d.box((CAGE_X + sx * plate_x, dy, PLATE_BASE + plate_h / 2), (BRACKET_RAIL, DISK_SIZE[1], plate_h), "steel_dark", ("-z",))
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
        # the long vent slots punched in the plate, between the screw rows, dark so the plate reads as pressed sheet steel
        for k in (-1, 1):
            d.box(
                (CAGE_X + sx * (plate_out + 0.0002), dy + k * CAGE_SLOT_PITCH, DISK_BOTTOM - CAGE_SLOT_RISE),
                (0.0006, CAGE_SLOT_LENGTH, CAGE_SLOT_HEIGHT),
                "case_dark",
            )
        # screw heads: on the plate's outer face, and on the lip's top
        for k in range(CAGE_SCREWS):
            sy = dy + (k - (CAGE_SCREWS - 1) / 2) * CAGE_SCREW_PITCH
            if k == FIRST_HEAD:
                continue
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
    # a cross strap over the top at each end joins the two plates, so the frame reads as a cage and not as two loose plates
    for end in (-1, 1):
        d.box(
            (CAGE_X, dy + end * (DISK_SIZE[1] / 2 - CAGE_STRAP_DEPTH / 2), DISK_BOTTOM + DISK_SIZE[2] + CAGE_LIP_THICK / 2),
            (CAGE_WIDTH - 2 * CAGE_SCREW_HEIGHT, CAGE_STRAP_DEPTH, CAGE_LIP_THICK),
            "steel_dark",
        )
    # into the slot's frame: the inverse of the slot point's own transform (its location is the drive's middle)
    slot = Matrix.Translation(Vector(DISK_CENTRE)) @ Matrix.Rotation(OUT_OF_FRONT, 4, "X")
    d.turn(slot.inverted())
    cage = d.finish("drive_cage", "Drive cage")
    cage["hand.view"] = HAND_VIEW
    # the 3.5-inch drive's slot: the middle of the drive it holds, its up axis out of the front like the cage's own
    add_empty("slot.drive_35", (0.0, 0.0, 0.0), cage)
    # the screws that hold the cage to the case (one on each side plate) and the disk (one on each lip): the points the game draws a screw at, each backing out the way it goes in
    front = dy + (FIRST_HEAD - (CAGE_SCREWS - 1) / 2) * CAGE_SCREW_PITCH
    for index, sx in enumerate((-1, 1), start=1):
        add_screw_point(f"screw.fix.{index:02d}", (CAGE_X + sx * plate_out, front, dz), (sx, 0.0, 0.0), slot.inverted(), cage)
        lip_x = CAGE_X + sx * (plate_out - BRACKET_RAIL - CAGE_LIP / 2)
        add_screw_point(f"screw.disk.{index:02d}", (lip_x, front, DISK_BOTTOM + DISK_SIZE[2]), (0.0, 0.0, 1.0), slot.inverted(), cage)
    return cage


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_drive_cage(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
