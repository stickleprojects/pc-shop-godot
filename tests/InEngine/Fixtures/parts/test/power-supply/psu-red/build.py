"""TEST LIBRARY (never shipped): the power supply psu-red, a red box of the same size with the same inlet and the same slot for its fan. Its node is named differently from the shipped supply's, and its model's label differs from its name in part.json.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the box, and its up axis (+Z in Blender, +Y in Godot) is up, the way a part fitted in the case's
`slot.power_supply` comes out (docs/model-data.md, "Which way a slot faces"): the case's point has the same origin and turn, so the box stands
where it always stood. Its back face is against the case's back panel, and the inlet's shroud reaches out through the panel's hole. The slot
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

from models.shared import INLET_CHAMFER, INLET_SIZE, INLET_WALL, Builder, add_empty, c14_outline, export_glb, reset_scene  # noqa: E402

# The box is first drawn in the frame it stands in, in the case (x across, y front to back, z up), as it was when the case's model held it.
# These are the case's own numbers (the case's build.py): its back panel and its motherboard.
PANEL_IN, PANEL_OUT = 0.2025, 0.2075  # the back panel's inner and outer faces (y)
MOTHERBOARD_TOP = 0.012 + 0.025 + 0.004  # the top of the case's motherboard (z): the box stands this far up, and a little more
PSU_FRONT_Y = 0.062
CENTRE = (0.165, (PSU_FRONT_Y + PANEL_IN) / 2, MOTHERBOARD_TOP + 0.0425)  # a metal box at the back right, snug against the panel
SIZE = (0.172, PANEL_IN - PSU_FRONT_Y, 0.085)  # so its back face is exactly on the panel's inner face
INLET_X = 0.105  # the inlet's centre on the box's back (x); its height (z) is the box's centre height
SHROUD_OUT = 0.004  # how far the shroud stands out from the panel's outer face
PIN_SIZE = (0.004, 0.006, 0.004)  # a male pin's width (x), length (y) and height (z)
PIN_POSITIONS = ((-0.008, 0.004), (0.008, 0.004), (0.0, -0.005))  # pins' centres from the inlet's centre (x, z): the triangle of the C14
OUT_OF_SIDE = math.radians(90)  # the turn about y that takes up (+Z) to out of the right side (+x): the fan slot point's rotation


def inlet_outline(grow: float) -> list[tuple[float, float]]:
    """The shroud's outline grown (or shrunk, when negative) by `grow` on each side, at the inlet's place."""
    return c14_outline(INLET_X, CENTRE[2], INLET_SIZE[0] + 2 * grow, INLET_SIZE[1] + 2 * grow, INLET_CHAMFER + 0.4 * grow)


def build_power_supply() -> bpy.types.Object:
    """The box and its inlet, turned from the case's frame into the part's own: origin at the middle of the box, up axis up."""
    p = Builder()
    p.box(CENTRE, SIZE, "red", ("-z", "+y"))
    # The C14 inlet on its back, through the panel's hole: the shroud (open at its outer end) and three male pins inside it.
    p.prism_y(inlet_outline(0.0), PANEL_IN, PANEL_OUT + SHROUD_OUT, "steel_dark", inner=inlet_outline(-INLET_WALL))
    for pin_x, pin_z in PIN_POSITIONS:
        p.box((INLET_X + pin_x, PANEL_IN + PIN_SIZE[1] / 2, CENTRE[2] + pin_z), PIN_SIZE, "gold", ("-y",))
    # into the slot's frame: the inverse of the slot point's own transform (its location is the box's middle, and it is not turned)
    p.turn(Matrix.Translation(Vector(CENTRE)).inverted())
    psu = p.finish("supply_unit", "Label in the model")
    # the fan's slot: the middle of the right side face, its up axis out of the side
    add_empty("slot.fan", (SIZE[0] / 2, 0.0, 0.0), psu, (0.0, OUT_OF_SIDE, 0.0))
    add_empty("point.mains", (INLET_X - CENTRE[0], PANEL_OUT + SHROUD_OUT - CENTRE[1], 0.0), psu)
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
