"""The motherboard mb386: a green AT board with a CPU socket, four memory sockets, a row of six ISA sockets, chips and connectors, our own drawing with no brand.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the plate, and its up axis (+Z in Blender, +Y in Godot) is up: the way a part fitted in the case's
`slot.motherboard` comes out (docs/model-data.md, "Which way a slot faces"). The case's point has the same origin and no turn, so the plate
stands where it always stood. Everything that stands above the plate is a labelled node of its own (a piece, listed in `part.json`): the row of six ISA sockets (`isa_slot`),
the processor socket, the row of four memory sockets (`memory_sockets`), the chips, the crystal, the capacitors, the battery, the connectors and
the speaker header; the board's own mesh is the plate alone. A slot is the point on its socket's top, where a part's origin goes (a card's lower edge
stands a little way down in the socket; its up axis is up, the way the card comes out): `slot.isa.1` to `slot.isa.6`, `slot.cpu`, and
`slot.memory.1` to `slot.memory.4` (a module stands in its socket with its long side along x).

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

# The plate is first drawn in the frame it stands in, in the case (x across, y front to back, z up), as it was when the case's model held it.
# These are the case's own numbers (the case's build.py).
BASE_TOP = 0.012 + 0.025  # the top of the case's base, where the plate stands
THICK = 0.004
CENTRE = (0.0, 0.02, BASE_TOP + THICK / 2)  # the plate's middle: the slot.motherboard point, and this part's origin
SIZE = (0.44, 0.36, THICK)  # it ends short of the back panel's inner face
TOP = BASE_TOP + THICK
ISA_X = -0.018  # the socket's x: the card's board stands here
ISA_Y = 0.095  # the socket's centre along y
ISA_LENGTH = 0.19
ISA_WIDTH = 0.010  # wide enough to read as a socket beside the board's 1.6 mm edge
ISA_HEIGHT = 0.008
CARD_SEAT = 0.004  # how far the card's lower edge stands down inside the socket: it is seated, not resting on top
CARD_ORIGIN_Z = TOP + ISA_HEIGHT - CARD_SEAT  # where the card's origin goes
ISA_COUNT = 6
ISA_PITCH = 0.020  # 0.8 in between ISA sockets (Intel ISA Bus Specification 2.01, section 12.2); the other sockets stand on the +x side of the first, the card's side

# The processor socket: a square dark pad that the chip stands on. Its slot point is on its top, where the chip's underside goes.
CPU_CENTRE = (-0.07, 0.10)  # towards the back, where the front panel does not hide it from a player's usual views
CPU_PAD = 0.036
CPU_PAD_HEIGHT = 0.004

# The four memory sockets, long dark sockets side by side along y, each holding a module that stands upright with its long side along x.
MEMORY_COUNT = 4
MEMORY_X = -0.15  # the sockets' common middle along x
MEMORY_Y0 = -0.14  # the front socket's middle along y
MEMORY_PITCH = 0.020
MEMORY_SOCKET = (0.092, 0.008, 0.010)  # a module is 88.9 mm long (the memory part's README): the socket is a little longer
MEMORY_SEAT = 0.003  # how far the module's lower edge stands down in its socket
HAND_VIEW = [0.0, 0.0, 0.0]  # hand.view: the Godot-space turn in degrees the board comes up with in the hand view (as it stands in the case)
# The six screws that hold the board to the case (change 0036), on the plate's edges where nothing stands: x and y in the frame the plate is drawn in, each backing out upwards.
FIX_SCREWS = ((-0.205, -0.145), (0.205, -0.145), (0.205, 0.185), (-0.205, 0.0), (0.0, -0.145), (0.10, 0.195))


def _chip_dip(b: Builder, centre: tuple[float, float], size: tuple[float, float], label: bool = True) -> None:
    """A dual in-line chip lying along x on the board: a black body with a pale label strip on top and a row of pins down each long side."""
    x, y = centre
    sx, sy = size
    b.box((x, y, TOP + 0.003), (sx, sy, 0.006), "chip", ("-z",))
    if label:
        b.box((x, y, TOP + 0.0062), (sx * 0.7, sy * 0.45, 0.0004), "silk", ("-z",))
    for side in (-1, 1):
        b.box((x, y + side * (sy / 2 + 0.0008), TOP + 0.0015), (sx * 0.92, 0.0016, 0.003), "steel", ("-z",))


def _chip_square(b: Builder, centre: tuple[float, float], size: float, height: float = 0.004) -> None:
    """A square flat-pack chip: a black body with a pale pin-1 dot and a row of pins out of each of its four sides."""
    x, y = centre
    b.box((x, y, TOP + height / 2 + 0.0008), (size, size, height), "chip", ("-z",))
    b.box((x - size * 0.3, y - size * 0.3, TOP + height + 0.0012), (0.0025, 0.0025, 0.0005), "silk", ("-z",))
    for side in (-1, 1):
        b.box((x + side * (size / 2 + 0.0015), y, TOP + 0.0016), (0.003, size * 0.9, 0.0012), "steel", ("-z",))
        b.box((x, y + side * (size / 2 + 0.0015), TOP + 0.0016), (size * 0.9, 0.003, 0.0012), "steel", ("-z",))


def _isa_sockets(b: Builder) -> None:
    """The row of six ISA sockets, long pale sockets running front to back, each on the +x side of the one before."""
    for i in range(ISA_COUNT):
        b.box((ISA_X + i * ISA_PITCH, ISA_Y, TOP + ISA_HEIGHT / 2), (ISA_WIDTH, ISA_LENGTH, ISA_HEIGHT), "case", ("-z",))


def _cpu_socket(b: Builder) -> None:
    b.box((CPU_CENTRE[0], CPU_CENTRE[1], TOP + CPU_PAD_HEIGHT / 2), (CPU_PAD, CPU_PAD, CPU_PAD_HEIGHT), "steel", ("-z",))


def _memory_sockets(b: Builder) -> None:
    """The four memory sockets, side by side."""
    for i in range(MEMORY_COUNT):
        b.box((MEMORY_X, MEMORY_Y0 + i * MEMORY_PITCH, TOP + MEMORY_SOCKET[2] / 2), MEMORY_SOCKET, "case_dark", ("-z",))


def _rom_chips(b: Builder) -> None:
    """The two ROMs behind the CPU."""
    _chip_dip(b, (-0.12, 0.13), (0.050, 0.015))
    _chip_dip(b, (-0.12, 0.155), (0.050, 0.015))


def _large_chip(b: Builder) -> None:
    _chip_square(b, (-0.07, -0.03), 0.030)


def _chip_column(b: Builder) -> None:
    """A column of smaller chips beside the ISA row, towards the back, where the drive cage (which stands over the board's front right) does not reach."""
    for i in range(4):
        _chip_dip(b, (0.14, 0.01 + i * 0.03), (0.026, 0.010))


def _crystal(b: Builder) -> None:
    b.box((-0.07, 0.02, TOP + 0.003), (0.012, 0.006, 0.006), "steel", ("-z",))


def _capacitors(b: Builder, places: list[tuple[float, float]], first: int) -> None:
    for i, (cx, cy) in enumerate(places):
        b.cylinder_z((cx, cy, TOP + 0.005), 0.0045, 0.010, 8, "cap_blue" if (first + i) % 2 == 0 else "steel_dark")


def _capacitors_centre(b: Builder) -> None:
    _capacitors(b, [(-0.04, -0.05), (-0.02, -0.05), (-0.04, -0.07), (-0.02, -0.07)], 0)


def _capacitors_side(b: Builder) -> None:
    _capacitors(b, [(-0.19, 0.05), (-0.19, 0.075)], 4)


def _battery(b: Builder) -> None:
    """A blue barrel lying across the board, in a dark holder, at the back left, in view from above (under the supply it could not be seen)."""
    b.box((-0.18, 0.15, TOP + 0.0045), (0.060, 0.018, 0.009), "case_dark", ("-z",))
    b.cylinder_x((-0.18, 0.15, TOP + 0.0135), 0.0075, 0.050, 10, "cap_blue")


def _keyboard_connector(b: Builder) -> None:
    """A round steel DIN socket on the back edge, at the back left where the case's keyboard socket is."""
    b.cylinder_y((-0.19, 0.185, TOP + 0.010), 0.011, 0.024, 10, "steel")
    b.cylinder_y((-0.19, 0.1855, TOP + 0.010), 0.0075, 0.024, 8, "case_dark")


POWER_BLOCK_HEIGHT = 0.014  # how high the two white power blocks stand above the plate (_power_connectors)
POWER_BLOCK_X = 0.205  # the middle of the two blocks, along the right edge
POWER_BLOCK_WIDTH = 0.012  # across a block (x)


def _power_connectors(b: Builder) -> None:
    """Two white blocks side by side along the right edge, with their pins."""
    for i in range(2):
        b.box((POWER_BLOCK_X, 0.00 + i * 0.045, TOP + POWER_BLOCK_HEIGHT / 2), (POWER_BLOCK_WIDTH, 0.040, POWER_BLOCK_HEIGHT), "silk", ("-z",))
        for j in range(6):
            b.box((0.205, -0.015 + i * 0.045 + j * 0.006, TOP + 0.0145), (0.003, 0.003, 0.003), "gold", ("-z",))


def _speaker_header(b: Builder) -> None:
    """Four gold pins in a white block on the right edge, short of the drive cage."""
    b.box((0.19, -0.01, TOP + 0.004), (0.010, 0.026, 0.008), "silk", ("-z",))
    for j in range(4):
        b.box((0.19, -0.0185 + j * 0.0085, TOP + 0.0095), (0.0025, 0.0025, 0.004), "gold", ("-z",))


# Everything on the plate that stands above it is a piece of its own (a labelled node, `pieces` in part.json), so that the board's own box is its plate
# alone and the machine check compares each raised thing with what is round it: node, label, how it is drawn. The three rows of sockets (one piece each, so
# that a card's wide bracket does not run into the socket beside its own) hold the slots. The ISA sockets are pale, not dark, so that they show against the
# board and in the card's shadow (Kieron, playtest 15 Dec: "no ISA slot is visible").
DETAILS = [
    ("isa_slot", "ISA slot", _isa_sockets),
    ("memory_sockets", "Memory sockets", _memory_sockets),
    ("cpu_socket", "CPU socket", _cpu_socket),
    ("rom_chips", "ROM chips", _rom_chips),
    ("large_chip", "Support chip", _large_chip),
    ("chip_column", "Support chips", _chip_column),
    ("crystal", "Crystal", _crystal),
    ("capacitors_centre", "Capacitors", _capacitors_centre),
    ("capacitors_side", "More capacitors", _capacitors_side),
    ("battery", "Battery", _battery),
    ("keyboard_connector", "Keyboard connector", _keyboard_connector),
    ("power_connectors", "Power connectors", _power_connectors),
    ("speaker_header", "Speaker header", _speaker_header),
]


# The turn about y that takes up (+Z) to the board's inside (-X): the plug goes into the side of its block, facing the board's middle. The blocks stand under the power supply's
# edge, so a plug facing up would meet the supply's underside (the second block lies wholly under it).
INTO_THE_BOARD = (0.0, -math.pi / 2, 0.0)


def _add_connector_points(board: bpy.types.Object) -> None:
    """The connector points of the board's part.json (`connectors`): the named empties the game places the plugs at, in the middle of the inner side of each of the two power blocks
    (`_power_connectors`), turned to face the board's middle (the cable leaves sideways: the blocks stand under the power supply). Nothing here draws."""
    for name, row in (("connector.p8", 0), ("connector.p9", 1)):
        add_empty(name, (POWER_BLOCK_X - POWER_BLOCK_WIDTH / 2 - CENTRE[0], row * 0.045 - CENTRE[1], TOP + POWER_BLOCK_HEIGHT / 2 - CENTRE[2]), board, INTO_THE_BOARD)


def build_motherboard() -> bpy.types.Object:
    """The plate and its pieces, moved from the case's frame into the part's own: origin at the middle of the plate, up axis up."""
    into_part = Matrix.Translation(Vector(CENTRE)).inverted()
    plate = Builder()
    plate.box(CENTRE, SIZE, "pcb", ("-z",))
    plate.turn(into_part)
    board = plate.finish("motherboard", "Motherboard")
    board["hand.view"] = HAND_VIEW

    def piece(node: str, label: str, draw) -> None:
        builder = Builder()
        draw(builder)
        builder.turn(into_part)
        builder.finish(node, label).parent = board

    for node, label, draw in DETAILS:
        piece(node, label, draw)
    # the slots: points on the sockets' tops (the card's lower edge stands a little way down in the socket), not turned (up is up)
    for i in range(ISA_COUNT):
        add_empty(f"slot.isa.{i + 1}", (ISA_X + i * ISA_PITCH - CENTRE[0], ISA_Y - CENTRE[1], CARD_ORIGIN_Z - CENTRE[2]), board)
    add_empty("slot.cpu", (CPU_CENTRE[0] - CENTRE[0], CPU_CENTRE[1] - CENTRE[1], TOP + CPU_PAD_HEIGHT - CENTRE[2]), board)
    for i in range(MEMORY_COUNT):
        z = TOP + MEMORY_SOCKET[2] - MEMORY_SEAT - CENTRE[2]
        add_empty(f"slot.memory.{i + 1}", (MEMORY_X - CENTRE[0], MEMORY_Y0 + i * MEMORY_PITCH - CENTRE[1], z), board)
    _add_connector_points(board)
    for index, (x, y) in enumerate(FIX_SCREWS, start=1):
        add_screw_point(f"screw.fix.{index:02d}", (x, y, TOP), (0.0, 0.0, 1.0), into_part, board)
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
