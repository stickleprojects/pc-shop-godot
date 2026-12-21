"""The power supply abc1: a steel box with a mains inlet on its back and a slot for its fan on its right side, our own drawing with no brand.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the box, and its up axis (+Z in Blender, +Y in Godot) is up, the way a part fitted in the case's
`slot.power_supply` comes out (docs/model-data.md, "Which way a slot faces"): the case's point has the same origin and turn, so the box stands
where it always stood. The inlet's shroud reaches 0.009 m out of the box's back face (the C14 inlet's own length). The slot
`slot.fan` is the point on the box's right side face, at the middle of the face, whose up axis points out of the side: the fan is drawn there.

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

from models.shared import INLET_CHAMFER, INLET_SIZE, INLET_WALL, Builder, add_empty, add_screw_point, c14_outline, export_glb, reset_scene  # noqa: E402

# The box is first drawn in a frame of its own (x across, y front to back, z up), then turned so its origin is its middle (the last step of build_power_supply).
BACK_FACE, FRONT_FACE = 0.2025, 0.062  # the box's back and front faces (y) in that drawing frame: the box is 0.1405 m deep
CENTRE = (0.165, (FRONT_FACE + BACK_FACE) / 2, 0.012 + 0.025 + 0.004 + 0.0425)  # the box's middle in the drawing frame (plain sums, kept as they are so the drawing stays byte for byte)
SIZE = (0.172, BACK_FACE - FRONT_FACE, 0.085)  # the box's own size: 0.172 m wide, 0.1405 m deep, 0.085 m high
INLET_X = 0.105  # the inlet's centre on the box's back (x); its height (z) is the box's centre height
SHROUD_END = 0.2075 + 0.004  # the inlet shroud's far end (y): it reaches 0.009 m out of the box's back face
PIN_SIZE = (0.004, 0.006, 0.004)  # a male pin's width (x), length (y) and height (z)
PIN_POSITIONS = ((-0.008, 0.004), (0.008, 0.004), (0.0, -0.005))  # pins' centres from the inlet's centre (x, z): the triangle of the C14
# What makes it recognisable (README, "What makes it recognisable"): a rating label, vent slots, the fan's opening with its four screws, a mains switch, and a bundle of wires with its plugs.
TOP = CENTRE[2] + SIZE[2] / 2  # the top face (z)
FRONT = FRONT_FACE  # the front face (y)
SIDE = CENTRE[0] + SIZE[0] / 2  # the right side face (x), where the fan stands
LEFT = CENTRE[0] - SIZE[0] / 2  # the left side face (x)
SKIN = 0.0006  # how far a label, a vent slot or a plate stands out of a face
LABEL_CENTRE_X, LABEL_CENTRE_Y = -0.025, 0.010  # the rating label's middle on the top face, from the box's middle (x, y)
LABEL_SIZE = (0.075, 0.055)  # the rating label's width (x) and length (y)
LABEL_LINES, LABEL_LINE_PITCH, LABEL_LINE_WIDTH = 4, 0.011, 0.003  # the printed lines on the label: how many, their spacing (y) and their width (y)
LABEL_LINE_INSET = 0.008  # the printed lines stop this far short of the label's side edges
TOP_VENTS, TOP_VENT_X, TOP_VENT_PITCH, TOP_VENT_SIZE = 5, 0.032, 0.009, (0.004, 0.050)  # the vent slots on the top: how many, the first one's x from the middle, their spacing, width (x) and length (y)
SIDE_VENTS, SIDE_VENT_PITCH, SIDE_VENT_SIZE = 3, 0.015, (0.060, 0.004)  # the vent slots on the left face: how many, their spacing (z), length (y) and height (z)
FAN_OPENING_RADIUS = 0.037  # the round opening the fan stands over, a little wider than the fan's grille
FAN_SCREW_OFFSET, FAN_SCREW_RADIUS, FAN_SCREW_HEIGHT = 0.0358, 0.0028, 0.002  # the four fan screws: from the fan's middle on each axis (half of the 71.5 mm hole spacing of an 80 mm fan), their size
SWITCH_X = -0.050  # the mains switch's middle on the front face, from the box's middle (x)
SWITCH_HOUSING = (0.026, 0.008, 0.016)  # the switch's housing: width (x), how far it stands out (y), height (z)
SWITCH_ROCKER = (0.020, 0.005, 0.007)  # the rocker's upper half: width, how far it stands out beyond the housing, height; the lower half stands out half as far
WIRE_X = 0.030  # the wire bundle's middle on the front face, from the box's middle (x)
WIRE_COLUMNS, WIRE_PITCH, WIRE_RADIUS, WIRE_LENGTH, WIRE_SEGMENTS = 3, 0.0042, 0.0018, 0.035, 8  # the bundle: wires per row (two rows), spacing, radius, length out of the face, sides
WIRE_RAMPS = ("red", "gold", "chip", "silk", "cap_blue", "chip")  # red, yellow and black, then white, blue and black: the supply's lines
PLUG_SIZE = (0.016, 0.014, 0.012)  # the white plug on the wires' ends: width (x), length (y), height (z)
# Where the power leads plug in (change 0038): the outer face of the white plug on the wire bundle, four outlets in two rows, in the part's own frame. A point's own up axis (+Z)
# points the way its cable leaves: out of the front (-Y), a quarter turn about x.
OUTLET_PITCH = (0.012, 0.006)  # between the two columns (x) and the two rows (z) of outlets
OUT_OF_FRONT = (math.radians(90), 0.0, 0.0)
HAND_VIEW = [0.0, 0.0, 0.0]  # hand.view: the Godot-space turn in degrees the supply comes up with in the hand view (as it stands in the case)
FIX_SCREW_X, FIX_SCREW_Y = 0.078, 0.060  # the four screws that hold it, on the top face near its corners: from the box's middle (x and y), clear of the label and the vents (change 0036)
OUT_OF_SIDE = math.radians(90)  # the turn about y that takes up (+Z) to out of the right side (+x): the fan slot point's rotation


def inlet_outline(grow: float) -> list[tuple[float, float]]:
    """The shroud's outline grown (or shrunk, when negative) by `grow` on each side, at the inlet's place."""
    return c14_outline(INLET_X, CENTRE[2], INLET_SIZE[0] + 2 * grow, INLET_SIZE[1] + 2 * grow, INLET_CHAMFER + 0.4 * grow)


def _recognisable_features(p: Builder) -> None:
    """The label, the vents, the fan's opening and screws, the switch and the wires: drawn on the box so it reads as a power supply."""
    cx, cy, cz = CENTRE
    # the rating label on the top, with its printed lines
    p.box((cx + LABEL_CENTRE_X, cy + LABEL_CENTRE_Y, TOP + SKIN / 2), (LABEL_SIZE[0], LABEL_SIZE[1], SKIN), "silk", ("-z",))
    for k in range(LABEL_LINES):
        line_y = cy + LABEL_CENTRE_Y + (k - (LABEL_LINES - 1) / 2) * LABEL_LINE_PITCH
        p.box((cx + LABEL_CENTRE_X, line_y, TOP + SKIN * 1.5), (LABEL_SIZE[0] - 2 * LABEL_LINE_INSET, LABEL_LINE_WIDTH, SKIN), "chip", ("-z",))
    # vent slots: along the top by the fan's side, and across the left face
    for k in range(TOP_VENTS):
        p.box((cx + TOP_VENT_X + k * TOP_VENT_PITCH, cy, TOP + SKIN / 2), (TOP_VENT_SIZE[0], TOP_VENT_SIZE[1], SKIN), "case_dark", ("-z",))
    for k in range(SIDE_VENTS):
        p.box((LEFT - SKIN / 2, cy, cz + (k - (SIDE_VENTS - 1) / 2) * SIDE_VENT_PITCH), (SKIN, SIDE_VENT_SIZE[0], SIDE_VENT_SIZE[1]), "case_dark", ("+x",))
    # the fan's round opening on the right face, and its four screws
    p.cylinder_x((SIDE + SKIN / 2, cy, cz), FAN_OPENING_RADIUS, SKIN, 24, "case_dark", ("-x",))
    for sy in (-1, 1):
        for sz in (-1, 1):
            p.cylinder_x(
                (SIDE + FAN_SCREW_HEIGHT / 2, cy + sy * FAN_SCREW_OFFSET, cz + sz * FAN_SCREW_OFFSET), FAN_SCREW_RADIUS, FAN_SCREW_HEIGHT, 8, "steel_dark", ("-x",)
            )
    # the mains switch on the front face: a dark housing and a stepped rocker, the upper half standing further out
    house_y = FRONT - SWITCH_HOUSING[1] / 2
    p.box((cx + SWITCH_X, house_y, cz), SWITCH_HOUSING, "case_dark", ("+y",))
    front_of_house = FRONT - SWITCH_HOUSING[1]
    p.box((cx + SWITCH_X, front_of_house - SWITCH_ROCKER[1] / 2, cz + SWITCH_ROCKER[2] / 2), SWITCH_ROCKER, "steel", ("+y",))
    p.box(
        (cx + SWITCH_X, front_of_house - SWITCH_ROCKER[1] / 4, cz - SWITCH_ROCKER[2] / 2),
        (SWITCH_ROCKER[0], SWITCH_ROCKER[1] / 2, SWITCH_ROCKER[2]),
        "steel_dark",
        ("+y",),
    )
    # the bundle of wires out of the front face, ending in a plug
    for k, ramp in enumerate(WIRE_RAMPS):
        column, row = k % WIRE_COLUMNS, k // WIRE_COLUMNS
        wire_x = cx + WIRE_X + (column - (WIRE_COLUMNS - 1) / 2) * WIRE_PITCH
        wire_z = cz + (row - 0.5) * WIRE_PITCH
        p.cylinder_y((wire_x, FRONT - WIRE_LENGTH / 2, wire_z), WIRE_RADIUS, WIRE_LENGTH, WIRE_SEGMENTS, ramp, ("+y",))
    p.box((cx + WIRE_X, FRONT - WIRE_LENGTH - PLUG_SIZE[1] / 2, cz), PLUG_SIZE, "silk")


def build_power_supply() -> bpy.types.Object:
    """The box and its inlet, turned from the drawing frame into the part's own: origin at the middle of the box, up axis up."""
    p = Builder()
    p.box(CENTRE, SIZE, "steel", ("-z", "+y"))
    # The C14 inlet on its back: the shroud (open at its outer end) and three male pins inside it.
    p.prism_y(inlet_outline(0.0), BACK_FACE, SHROUD_END, "steel_dark", inner=inlet_outline(-INLET_WALL))
    for pin_x, pin_z in PIN_POSITIONS:
        p.box((INLET_X + pin_x, BACK_FACE + PIN_SIZE[1] / 2, CENTRE[2] + pin_z), PIN_SIZE, "gold", ("-y",))
    _recognisable_features(p)
    # into the slot's frame: the inverse of the slot point's own transform (its location is the box's middle, and it is not turned)
    into_part = Matrix.Translation(Vector(CENTRE)).inverted()
    p.turn(into_part)
    psu = p.finish("power_supply", "Power supply")
    psu["hand.view"] = HAND_VIEW
    # the fan's slot: the middle of the right side face, its up axis out of the side
    add_empty("slot.fan", (SIZE[0] / 2, 0.0, 0.0), psu, (0.0, OUT_OF_SIDE, 0.0))
    # where the mains cable's plug goes: the middle of the shroud's outer end (the plugged cable's own origin)
    add_empty("point.mains", (INLET_X - CENTRE[0], SHROUD_END - CENTRE[1], 0.0), psu)
    _add_connector_points(psu)
    # the screws that hold the supply: the points the game draws a screw at, on the top face, each backing out upwards
    for index, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1)), start=1):
        add_screw_point(f"screw.fix.{index:02d}", (CENTRE[0] + sx * FIX_SCREW_X, CENTRE[1] + sy * FIX_SCREW_Y, TOP), (0.0, 0.0, 1.0), into_part, psu)
    return psu


def _add_connector_points(psu: bpy.types.Object) -> None:
    """The connector points of the supply's part.json (`connectors`): the named empties the game places the leads' plugs at. Nothing here draws."""
    face = FRONT - WIRE_LENGTH - PLUG_SIZE[1] - CENTRE[1]  # the plug's outer face (y), from the box's middle
    for name, (column, row) in (("connector.p8", (-1, 1)), ("connector.p9", (1, 1)), ("connector.drive_power_1", (-1, -1)), ("connector.drive_power_2", (1, -1))):
        add_empty(name, (WIRE_X + column * OUTLET_PITCH[0] / 2, face, row * OUTLET_PITCH[1] / 2), psu, OUT_OF_FRONT)


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_power_supply(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
