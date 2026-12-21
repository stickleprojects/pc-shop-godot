"""The drive controller card dc16: a short 16-bit ISA card that runs the floppy and hard drives, with a 40-pin and a 34-pin cable header, a square controller chip,
jumper blocks, gold edge fingers and a steel bracket, our own drawing with no brand.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the board's lower edge, and its up axis (+Z in Blender, +Y in Godot) is up: the way a part fitted in the
motherboard's `slot.isa.3` comes out (docs/model-data.md, "Which way a slot faces"). The point has the same origin and no turn. It is drawn in the
frame of the graphics card (vga16): the board stands in the (y, z) plane, the bracket plate at the back, the parts on the +x face. The sizes are in README.md.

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

BOARD_BACK = 0.1125  # the board's back end (y), where the bracket plate stands: the same as the graphics card's (vga16)
BOARD_LENGTH = 0.165  # a short card (6.5 in), about three quarters of the longest ISA card
BOARD_FRONT = BOARD_BACK - BOARD_LENGTH
BOARD_HEIGHT = 0.085
BOARD_THICK = 0.0016
BRACKET_X0, BRACKET_X1 = 0.0005, 0.0195  # the bracket's sides from the board's plane: one slot wide (0.8 in pitch), one slot wide too, so two cards' brackets sit side by side
BRACKET_Z0 = -0.0005  # the bracket's bottom (z): 0.0005 m below the board's lower edge
BRACKET_Z1 = 0.093  # its top: 0.008 m above the board's top edge
BRACKET_FACE = BOARD_BACK + 0.0065  # the bracket's outer face, 0.0065 m beyond the board's back end
BRACKET_THICK = 0.006
FINGERS = 18  # gold edge fingers on each face, in two runs with the ISA gap between
FINGER_REACH = 0.010
FINGER_PITCH = 0.0042
# Where the ribbons plug in (change 0038): the middle of each header's outer face. A point's own up axis (+Z) points the way its cable leaves: out of the card's component face, +x,
# a quarter turn about y.
DISK_HEADER = (0.0098, -0.012, 0.075)
FLOPPY_HEADER = (0.0098, 0.030, 0.052)
OUT_OF_FACE = (0.0, math.pi / 2, 0.0)

SCREW_Z = 0.080  # the bracket screw's height above the card origin, near the bracket's top: the same as the graphics card's (vga16)


# hand.view: the Godot-space turn (degrees about x, y, z) the card comes up with.
CARD_HAND_VIEW = [0.0, -90.0, 0.0]


def build_controller() -> bpy.types.Object:
    """The board with its fingers, two cable headers, the controller chip, small chips, jumpers and capacitors, and the bracket."""
    b = Builder()
    mid = (BOARD_BACK + BOARD_FRONT) / 2
    b.box((0, mid, BOARD_HEIGHT / 2), (BOARD_THICK, BOARD_LENGTH, BOARD_HEIGHT), "pcb")
    top = BOARD_THICK / 2
    # gold edge fingers on both faces, two runs with the gap between
    for run_start in (-0.060, 0.002):
        for n in range(FINGERS // 2):
            y = run_start + n * FINGER_PITCH
            for side in (1, -1):
                b.box((side * (top + 0.0001), y, FINGER_REACH / 2), (0.0002, 0.0026, FINGER_REACH), "gold", ("-x" if side > 0 else "+x",))
    # the 40-pin hard disk header along the top edge: a long dark housing, two rows of pins
    b.box((top + 0.0045, -0.012, 0.075), (0.009, 0.052, 0.0095), "case_dark", ("-x",))
    b.box((top + 0.0092, -0.012, 0.075), (0.0006, 0.046, 0.0055), "gold")
    # the 34-pin floppy header, shorter, below it
    b.box((top + 0.0045, 0.030, 0.052), (0.009, 0.044, 0.0095), "case_dark", ("-x",))
    b.box((top + 0.0092, 0.030, 0.052), (0.0006, 0.038, 0.0055), "gold")
    # the square controller chip with its pin-1 dot, and two long chips and a crystal can
    b.box((top + 0.0020, -0.040, 0.036), (0.004, 0.026, 0.026), "chip", ("-x",))
    b.box((top + 0.0041, -0.049, 0.045), (0.0002, 0.0025, 0.0025), "silk")
    for y, z in ((0.008, 0.024), (0.050, 0.026)):
        b.box((top + 0.0015, y, z), (0.003, 0.030, 0.010), "chip", ("-x",))
    b.box((top + 0.002, 0.070, 0.036), (0.004, 0.011, 0.005), "steel", ("-x",))
    # jumper blocks: three rows of pins, each with a small pale cap on two of them
    for k in range(3):
        y = 0.004 + k * 0.012
        b.box((top + 0.0020, y, 0.012 + 0.0), (0.004, 0.008, 0.0045), "case_dark", ("-x",))
        b.box((top + 0.0044, y + 0.0015, 0.012), (0.0016, 0.0035, 0.004), "silk")
    for y, z in ((-0.055, 0.016), (-0.040, 0.016), (0.035, 0.014)):
        b.cylinder_x((top + 0.004, y, z), 0.0030, 0.008, 10, "cap_blue", ("-x",))
    # silkscreen: a line along the bracket end
    b.box((top + 0.0001, 0.088 - 0.0, 0.045), (0.0002, 0.0004, 0.060), "silk", ("-x",))
    # the bracket: a plain steel plate, with the bracket screw's point `screw.bracket` on its outer face (the card is taken out with its screw)
    bx = (BRACKET_X0 + BRACKET_X1) / 2
    bz = (BRACKET_Z0 + BRACKET_Z1) / 2
    br = Builder()
    br.box((bx, BRACKET_FACE - BRACKET_THICK / 2, bz), (BRACKET_X1 - BRACKET_X0, BRACKET_THICK, BRACKET_Z1 - BRACKET_Z0), "steel")
    card = b.finish("drive_controller_card", "Drive controller card")
    bracket = br.finish("controller_bracket")
    bracket.parent = card
    _add_connector_points(card)
    add_empty("screw.bracket", (bx, BRACKET_FACE, SCREW_Z), card)
    # viewable in the hand view (a part taken from the bin's list comes up there), chip side (+x) to the player, a quarter turn about the upright axis like the graphics card
    card["hand.view"] = CARD_HAND_VIEW
    card["label.close"] = "Drive controller card"
    return card


def _add_connector_points(card: bpy.types.Object) -> None:
    """The connector points of the card's part.json (`connectors`): the named empties the game places the plugs at. Nothing here draws."""
    add_empty("connector.disk_ribbon", DISK_HEADER, card, OUT_OF_FACE)
    add_empty("connector.floppy_ribbon", FLOPPY_HEADER, card, OUT_OF_FACE)


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_controller(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
