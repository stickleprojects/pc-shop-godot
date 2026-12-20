"""TEST LIBRARY (never shipped): the fan fan-gold, a gold grille with a red blade bar, louder than the shipped fan. Its node is named differently from the shipped fan's, and its model's label differs from its name in part.json.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the grille's face on the power supply, and its up axis (+Z in Blender, +Y in Godot) points out of the
power supply's right side: the way a part fitted in the power supply's `slot.fan` comes out (docs/model-data.md, "Which way a slot faces").
The power supply's point has the same origin and turn, so the fan stands where it always stood, seen through the round hole in the cover's wall.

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

# The fan is first drawn in the frame it stands in, in the case, with the power supply's box at CENTRE (the power supply's own numbers,
# tests/InEngine/Fixtures/parts/test/power-supply/psu-red/build.py).
PANEL_IN = 0.2025  # the case's back panel's inner face (y)
PSU_FRONT_Y = 0.062
MOTHERBOARD_TOP = 0.012 + 0.025 + 0.004
CENTRE = (0.165, (PSU_FRONT_Y + PANEL_IN) / 2, MOTHERBOARD_TOP + 0.0425)  # the power supply's middle
SIDE_X = CENTRE[0] + 0.172 / 2  # the power supply's side face that looks at the cover's right wall (+x)
FAN_RADIUS = 0.034
GRILLE_THICK = 0.003
BLADE_LENGTH, BLADE_WIDTH, BLADE_THICK = 0.056, 0.012, 0.002  # two crossed bars, flat on the grille, all inside the cover's wall
HUB_RADIUS, HUB_THICK, HUB_SEGMENTS = 0.009, 0.004, 12
GRILLE_SEGMENTS = 16
OUT_OF_SIDE = math.radians(90)  # the turn about y that takes up (+Z) to out of the right side (+x): the slot point's rotation


def build_fan() -> bpy.types.Object:
    """The grille, the blades and the hub, turned from the case's frame into the part's own: up axis out of the side."""
    _, py, pz = CENTRE
    f = Builder()
    fx = SIDE_X + 0.0015
    f.cylinder_x((fx, py, pz), FAN_RADIUS, GRILLE_THICK, GRILLE_SEGMENTS, "gold", ("-x",))
    f.box((fx + 0.002, py, pz), (BLADE_THICK, BLADE_LENGTH, BLADE_WIDTH), "red")
    f.box((fx + 0.002, py, pz), (BLADE_THICK, BLADE_WIDTH, BLADE_LENGTH), "case_dark")
    f.cylinder_x((fx + 0.0035, py, pz), HUB_RADIUS, HUB_THICK, HUB_SEGMENTS, "steel")
    # into the slot's frame: the inverse of the slot point's own transform (its location is the middle of the power supply's side face)
    slot = Matrix.Translation(Vector((SIDE_X, py, pz))) @ Matrix.Rotation(OUT_OF_SIDE, 4, "Y")
    f.turn(slot.inverted())
    return f.finish("fan_unit", "Label in the model")


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_fan(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
