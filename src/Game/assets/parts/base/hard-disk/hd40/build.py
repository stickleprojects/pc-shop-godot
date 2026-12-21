"""The hard disk hd40: a 3.5-inch disk (steel body, label strip, connector end), our own drawing with no brand. It goes in the slot of the drive cage
(`base/drive-cage/cage525`, change 0026), which has the frame, the plates and the screws.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the disk, and its up axis (+Z in Blender, +Y in Godot) points out of the disk's front: the way a
part fitted in a drive bay comes out (docs/model-data.md, "Which way a slot faces"). The cage's point `slot.drive_35` has the same origin and
turn, so the disk stands where it always stood.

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

from models.shared import Builder, add_empty, export_glb, reset_scene  # noqa: E402

# The disk is first drawn in a frame of its own (x across, y front to back, z up), then turned into the part's own (the last step of build_hard_disk).
DISK_CENTRE = (0.13, -0.10, 0.125)  # the disk's middle in the drawing frame
DISK_SIZE = (0.100, 0.146, 0.034)
HAND_VIEW = [0.0, 0.0, 0.0]  # hand.view: the Godot-space turn in degrees the disk comes up with in the hand view (as it stands in the cage)
LABEL_SIZE = (0.070, 0.090)  # the paper label on the lid: width and length
HOLE_PITCH, HOLE_RISE, HOLE_RADIUS, HOLE_DEPTH, HOLE_SEGMENTS = 0.040, 0.006, 0.0025, 0.001, 8  # the side mounting holes: spacing, height above the base, size
OUT_OF_FRONT = math.radians(90)  # the turn about x that takes up (+Z) to out of the front (-Y): the slot point's rotation
# Where the cables plug in (change 0038), in the part's own frame, whose up axis (+Z) is out of the front, so the rear is -Z: the middle of each plug's outer face. Each point's own
# up axis (+Z) points the way its cable leaves: out of the rear, a half turn about x.
RIBBON_PLUG = (-0.012, 0.0, -0.079)  # the 40-pin data header's outer face
POWER_PLUG = (0.034, 0.0, -0.079)  # the 4-pin power plug's outer face
OUT_OF_REAR = (math.pi, 0.0, 0.0)


def build_hard_disk() -> bpy.types.Object:
    """The disk, turned from the drawing frame into the part's own: origin at the middle of the disk, up axis out of the front."""
    d = Builder()
    dx, dy, dz = DISK_CENTRE
    d.box(DISK_CENTRE, DISK_SIZE, "steel", ("-z",))
    # the paper label on the lid, with a dark band of print across it, so the top reads as a drive and not a block
    top = dz + DISK_SIZE[2] / 2
    d.box((dx, dy, top + 0.0005), (LABEL_SIZE[0], LABEL_SIZE[1], 0.001), "silk")
    d.box((dx, dy + LABEL_SIZE[1] / 4, top + 0.0011), (LABEL_SIZE[0] * 0.8, LABEL_SIZE[1] * 0.12, 0.0005), "case_dark")
    # the mounting holes in each side, three along the length, at the base's lower edge
    for side in (-1, 1):
        for k in (-1, 0, 1):
            d.cylinder_x((dx + side * DISK_SIZE[0] / 2, dy + k * HOLE_PITCH, dz - DISK_SIZE[2] / 2 + HOLE_RISE), HOLE_RADIUS, HOLE_DEPTH, HOLE_SEGMENTS, "case_dark")
    # the connector end: the 40-pin data header (a dark housing with its rows of gold pins) and the 4-pin power plug beside it
    rear = dy + DISK_SIZE[1] / 2
    d.box((dx - 0.012, rear + 0.003, dz), (0.050, 0.006, 0.014), "case_dark", ("-y",))
    d.box((dx - 0.012, rear + 0.0055, dz), (0.046, 0.001, 0.010), "gold")
    d.box((dx + 0.034, rear + 0.003, dz), (0.016, 0.006, 0.012), "silk", ("-y",))
    # into the slot's frame: the inverse of the slot point's own transform (its location is the disk's middle)
    slot = Matrix.Translation(Vector(DISK_CENTRE)) @ Matrix.Rotation(OUT_OF_FRONT, 4, "X")
    d.turn(slot.inverted())
    disk = d.finish("hard_disk", "Hard disk")
    disk["hand.view"] = HAND_VIEW
    _add_connector_points(disk)
    return disk


def _add_connector_points(disk: bpy.types.Object) -> None:
    """The connector points of the disk's part.json (`connectors`): the named empties the game places the plugs at. Nothing here draws."""
    add_empty("connector.disk_ribbon", RIBBON_PLUG, disk, OUT_OF_REAR)
    add_empty("connector.drive_power", POWER_PLUG, disk, OUT_OF_REAR)


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_hard_disk(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
