"""TEST LIBRARY (never shipped): the motherboard mb-blue, a smaller blue plate with the same one ISA socket. Its nodes are named differently from the shipped board's, and its model's label differs from its name in part.json, so the swap test shows that neither the names nor the label are what the game depends on.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the plate, and its up axis (+Z in Blender, +Y in Godot) is up: the way a part fitted in the case's
`slot.motherboard` comes out (docs/model-data.md, "Which way a slot faces"). The case's point has the same origin and no turn, so the plate
stands where it always stood. The socket is its own labelled part, and the slot `slot.isa.1` is the point on its top, where a card's origin
goes (the card's lower edge stands a little way down in the socket): its up axis is up, the way the card comes out.

This file only runs inside Blender.
"""

from __future__ import annotations

import os
import sys

import bpy
from mathutils import Matrix, Vector

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 7, "tools"))

from models.shared import Builder, add_empty, export_glb, reset_scene  # noqa: E402

# The plate is first drawn in the frame it stands in, in the case (x across, y front to back, z up), as it was when the case's model held it.
# These are the case's own numbers (the case's build.py).
BASE_TOP = 0.012 + 0.025  # the top of the case's base, where the plate stands
THICK = 0.004
CENTRE = (0.0, 0.02, BASE_TOP + THICK / 2)  # the plate's middle: the slot.motherboard point, and this part's origin
SIZE = (0.40, 0.34, THICK)  # it ends short of the back panel's inner face
TOP = BASE_TOP + THICK
ISA_X = -0.018  # the socket's x: the card's board stands here
ISA_Y = 0.095  # the socket's centre along y
ISA_LENGTH = 0.19
ISA_WIDTH = 0.010  # wide enough to read as a socket beside the board's 1.6 mm edge
ISA_HEIGHT = 0.008
CARD_SEAT = 0.004  # how far the card's lower edge stands down inside the socket: it is seated, not resting on top
CARD_ORIGIN_Z = TOP + ISA_HEIGHT - CARD_SEAT  # where the card's origin goes


def build_motherboard() -> bpy.types.Object:
    """The plate and its socket, moved from the case's frame into the part's own: origin at the middle of the plate, up axis up."""
    into_part = Matrix.Translation(Vector(CENTRE)).inverted()
    plate = Builder()
    plate.box(CENTRE, SIZE, "cap_blue", ("-z",))
    plate.turn(into_part)
    board = plate.finish("blue_board", "Label in the model")
    # The one ISA socket, a long pale socket running front to back. It is pale, not dark, so that it shows against the board and in the card's shadow
    # (Kieron, playtest 15 Dec: "no ISA slot is visible").
    socket = Builder()
    socket.box((ISA_X, ISA_Y, TOP + ISA_HEIGHT / 2), (ISA_WIDTH, ISA_LENGTH, ISA_HEIGHT), "case", ("-z",))
    socket.turn(into_part)
    socket.finish("expansion_socket", "ISA slot").parent = board
    # the card's slot: the socket's top less the seat, not turned (up is up)
    add_empty("slot.isa.1", (ISA_X - CENTRE[0], ISA_Y - CENTRE[1], CARD_ORIGIN_Z - CENTRE[2]), board)
    # the processor's and the memory modules' points, bare: this test board draws nothing for them, they stand on its plate
    add_empty("slot.cpu", (-0.12 - CENTRE[0], 0.05 - CENTRE[1], TOP - CENTRE[2]), board)
    for i in range(4):
        add_empty(f"slot.memory.{i + 1}", (-0.15 - CENTRE[0], -0.14 + i * 0.02 - CENTRE[1], TOP - CENTRE[2]), board)
    return board


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_motherboard(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
