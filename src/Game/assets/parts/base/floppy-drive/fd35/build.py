"""The floppy drive fd35: a 3.5-inch floppy drive (steel body, grey front bezel with its disk slot, eject button and LED, rear connectors), our own drawing with no brand.
It goes in a `slot.bay_35` drive bay, and its bezel stands out in front of the body.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the drive's body (not its bezel), and its up axis (+Z in Blender, +Y in Godot) points out of the drive's front: the
way a part fitted in a drive bay comes out (docs/model-data.md, "Which way a slot faces"). The bay's point `slot.bay_35` has the same origin and turn.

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

# The drive is first drawn in a frame of its own (x across, y front to back, z up), then turned into the part's own (the last step of build_floppy).
WIDTH, HEIGHT, DEPTH = 0.1016, 0.0254, 0.145  # 4.00 in, 1.00 in, 145 mm: the body, without its bezel (README)
BEZEL_DEPTH = 0.009  # how far the bezel stands in front of the body
CENTRE = (-0.02, -0.147, 0.125)  # the body's middle in the drawing frame
OUT_OF_FRONT = math.radians(90)  # the turn about x that takes up (+Z) to out of the front (-Y): the slot point's rotation
# Where the cables plug in (change 0038), in the part's own frame, whose up axis (+Z) is out of the front, so the rear is -Z: the middle of each plug's outer face. Each point's own
# up axis (+Z) points the way its cable leaves: out of the rear, a half turn about x.
RIBBON_PLUG = (-0.012, 0.0, -0.0785)  # the 34-pin header's outer face
POWER_PLUG = (0.030, 0.0, -0.0785)  # the small power plug's outer face
OUT_OF_REAR = (math.pi, 0.0, 0.0)
SLOT_SIZE = (0.064, 0.0035)  # the disk slot's width and height
SLOT_X, SLOT_Z = -0.008, 0.0045  # its middle from the bezel's middle: left of centre, in the upper half
BUTTON_SIZE = (0.0090, 0.0045)  # the eject button
BUTTON_X, BUTTON_Z = 0.034, -0.0065  # lower right
LED_SIZE = 0.0042
LED_X, LED_Z = -0.034, -0.0065  # lower left
HOLE_PITCH, HOLE_RISE, HOLE_RADIUS, HOLE_DEPTH, HOLE_SEGMENTS = 0.060, 0.006, 0.0022, 0.001, 8  # the mounting holes in each side: spacing, height above the base
HAND_VIEW = [0.0, 0.0, 0.0]  # hand.view: the Godot-space turn in degrees the drive comes up with in the hand view (as it stands in the case)
SCREW_X, SCREW_Y = 0.044, 0.045  # a lid screw: from the body's middle across, and from it towards the front
HOLE_STAND = 0.000005  # a hole's dark disc stands this far out of the side (5 micrometres, enough to show): the drive is no wider than its bay, which the machine check measures


def build_floppy() -> bpy.types.Object:
    """The drive in the drawing frame, turned into the part's own: origin at the middle of the body, up axis out of the front."""
    d = Builder()
    cx, cy, cz = CENTRE
    front = cy - DEPTH / 2
    top = cz + HEIGHT / 2
    d.box(CENTRE, (WIDTH, DEPTH, HEIGHT), "steel", ("-z",))
    # on the lid: the circuit board over the rear half with its 34-pin header, and a raised steel plate over the front half
    d.box((cx, cy + DEPTH * 0.22, top + 0.0005), (WIDTH * 0.80, DEPTH * 0.50, 0.001), "pcb")
    d.box((cx, cy - DEPTH * 0.22, top + 0.0005), (WIDTH * 0.64, DEPTH * 0.40, 0.001), "steel_dark")
    for side in (-1, 1):
        for k in (-1, 1):
            d.cylinder_x((cx + side * (WIDTH / 2 - HOLE_DEPTH / 2 + HOLE_STAND), cy + k * HOLE_PITCH / 2, cz - HEIGHT / 2 + HOLE_RISE), HOLE_RADIUS, HOLE_DEPTH, HOLE_SEGMENTS, "case_dark")
    # the connector end: the dark 34-pin header with its gold pins, and the 4-pin power plug beside it
    rear = cy + DEPTH / 2
    d.box((cx - 0.012, rear + 0.003, cz), (0.046, 0.006, 0.012), "case_dark", ("-y",))
    d.box((cx - 0.012, rear + 0.0055, cz), (0.042, 0.001, 0.008), "gold")
    d.box((cx + 0.030, rear + 0.003, cz), (0.016, 0.006, 0.011), "silk", ("-y",))
    # the bezel: a grey plate the width of the drive, standing out in front of the body
    d.box((cx, front - BEZEL_DEPTH / 2, cz), (WIDTH, BEZEL_DEPTH, HEIGHT), "steel_dark", ("+y",))
    face = front - BEZEL_DEPTH
    # the disk slot: a dark mouth in a darker lip
    d.box((cx + SLOT_X, face - 0.0004, cz + SLOT_Z), (SLOT_SIZE[0] + 0.006, 0.0008, SLOT_SIZE[1] + 0.003), "case_dark", ("+y",))
    d.box((cx + SLOT_X, face - 0.0009, cz + SLOT_Z), (SLOT_SIZE[0], 0.0008, SLOT_SIZE[1]), "chip", ("+y",))
    # the eject button, a pale square standing out of the bezel, and the activity LED, a bright green square
    d.box((cx + BUTTON_X, face - 0.0015, cz + BUTTON_Z), (BUTTON_SIZE[0], 0.003, BUTTON_SIZE[1]), "silk", ("+y",))
    d.box((cx + LED_X, face - 0.0006, cz + LED_Z), (LED_SIZE, 0.0012, LED_SIZE), "led_green", ("+y",))
    # into the slot's frame: the inverse of the slot point's own transform (its location is the body's middle)
    slot = Matrix.Translation(Vector(CENTRE)) @ Matrix.Rotation(OUT_OF_FRONT, 4, "X")
    d.turn(slot.inverted())
    floppy = d.finish("floppy_drive", "Floppy drive")
    floppy["hand.view"] = HAND_VIEW
    # the two screws that hold the drive: on the lid at the front corners, backing out upwards (the points the game draws a screw at)
    for index, side in enumerate((-1, 1), start=1):
        add_screw_point(f"screw.fix.{index:02d}", (cx + side * SCREW_X, cy - SCREW_Y, top), (0.0, 0.0, 1.0), slot.inverted(), floppy)
    _add_connector_points(floppy)
    return floppy


def _add_connector_points(drive: bpy.types.Object) -> None:
    """The connector points of the drive's part.json (`connectors`): the named empties the game places the plugs at. Nothing here draws."""
    add_empty("connector.floppy_ribbon", RIBBON_PLUG, drive, OUT_OF_REAR)
    add_empty("connector.drive_power", POWER_PLUG, drive, OUT_OF_REAR)


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_floppy(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
