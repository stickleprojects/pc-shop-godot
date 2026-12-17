"""The graphics card vga16: an ISA VGA card with a green board, a large black graphics chip, memory chips, a maker sticker and a steel bracket, our own drawing with no brand.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

The model's origin is the middle of the board's lower edge, and its up axis (+Z in Blender, +Y in Godot) is up: the way a part fitted in the
motherboard's `slot.isa.1` comes out (docs/model-data.md, "Which way a slot faces"). The point has the same origin and no turn, so the card
stands where it always stood. The bracket's screw is the point `screw.bracket`, a child of the card, which is not a slot. The card's facts
(its price and kind) are in part.json.

This file only runs inside Blender.
"""

from __future__ import annotations

import math
import os
import random
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 5, "tools"))

from models.shared import TEXTURES, Builder, Pixel, add_empty, export_glb  # noqa: E402

# The case's own numbers (tools/make_models_blend.py, and the case's build.py): the card is first drawn in the frame it stands in, in the case.
FOOT = 0.012
BASE_TOP = FOOT + 0.025
LIP_Z = 0.142  # the lip over the case's back edge
PANEL_OUT = 0.2075  # the back panel's outer face (y)
MOTHERBOARD_TOP = BASE_TOP + 0.004
ISA_Y = 0.095  # the slot's centre along y
ISA_HEIGHT = 0.008
ISA_TOP = MOTHERBOARD_TOP + ISA_HEIGHT
CARD_SEAT = 0.004  # how far the card's lower edge stands down inside the slot: it is seated, not resting on top
CARD_ORIGIN_Z = ISA_TOP - CARD_SEAT  # the slot point's height: where the card's origin goes


def _canvas(w: int, h: int, fill: Pixel) -> list[list[Pixel]]:
    return [[fill for _ in range(w)] for _ in range(h)]


BADGE_GLYPHS = {
    "3": ("###", "..#", "###", "..#", "###"),
    "8": ("###", "#.#", "###", "#.#", "###"),
    "6": ("###", "#..", "###", "#.#", "###"),
    "A": ("###", "#.#", "###", "#.#", "#.#"),
    "T": ("###", ".#.", ".#.", ".#.", ".#."),
    " ": ("...", "...", "...", "...", "..."),
    "Z": ("###", "..#", ".#.", "#..", "###"),
    "E": ("###", "#..", "###", "#..", "###"),
    "L": ("#..", "#..", "#..", "#..", "###"),
    "R": ("##.", "#.#", "##.", "#.#", "#.#"),
}


def paint_card_sticker() -> list[list[Pixel]]:
    """The VGA card's maker sticker: the invented maker name ZELTRA (no real brand) in dark pixel
    letters on a pale label with a dark border and a red bar under it."""
    text = "ZELTRA"
    w, h = len(text) * 4 + 3, 11
    img = _canvas(w, h, (0.90, 0.88, 0.76))
    ink = (0.10, 0.10, 0.14)
    for x in range(w):
        img[0][x] = img[h - 1][x] = ink
    for y in range(h):
        img[y][0] = img[y][w - 1] = ink
    for i, ch in enumerate(text):
        for row, bits in enumerate(BADGE_GLYPHS[ch]):
            for col, bit in enumerate(bits):
                if bit == "#":
                    img[2 + row][2 + i * 4 + col] = ink
    for x in range(2, w - 2):
        img[8][x] = (0.75, 0.15, 0.12)
    return img


# The VGA card's own frame: its origin is the middle of the board's lower edge, the board stands in
# the (y, z) plane, the bracket plate stands at the back and its flange reaches +x. The bracket fills
# the slot cover opening at x = 0 (the case's third slot cover).
CARD_BOARD_BACK = PANEL_OUT - ISA_Y  # the board's back end, where the bracket plate meets the panel
CARD_BOARD_FRONT = -ISA_Y  # the board's front end, at the motherboard's front side of the slot
CARD_BOARD_HEIGHT = 0.085
CARD_BOARD_THICK = 0.0016
CARD_BRACKET_WIDTH = 0.040  # the slot cover opening's width
CARD_BRACKET_Z0 = 0.0445 - CARD_ORIGIN_Z  # the bracket's bottom, level with the slot cover's
CARD_BRACKET_Z1 = LIP_Z - 0.004 - CARD_ORIGIN_Z  # its top, just under the cover's lip
CARD_BRACKET_FACE = CARD_BOARD_BACK + 0.0065  # the bracket's outer face, a little proud of the slot cover's
CARD_BRACKET_THICK = 0.006
CARD_SCREW_Z = 0.080  # the bracket screw's height above the card origin, near the bracket's top


# The VGA card's parts, in its own frame (x up off the board's top face, y along the board, z up the board).
GPU_Y, GPU_Z, GPU_SIZE, GPU_THICK = -0.030, 0.048, 0.030, 0.0035  # the large graphics chip
MEMORY_YS = (0.014, 0.034, 0.054)  # the memory chips' centres along y, in two rows
MEMORY_ZS = (0.064, 0.032)
MEMORY_SIZE = (0.016, 0.010, 0.0025)  # along y, along z, standing off the board
FINGERS = 18  # gold edge-connector fingers on each face, in two runs with the ISA gap between
FINGER_REACH = 0.010  # how far up the board the fingers run from its lower edge
STICKER_Y, STICKER_Z = -0.062, 0.076
# The names shown while the card is held (label.close); each memory chip is named "Memory chip".
CLOSE_LABELS = {
    "gpu_chip": "Graphics chip",
    "edge_fingers": "Gold contacts",
    "card_bracket": "Bracket",
    "video_connector": "Video connector",
    "maker_sticker": "Maker's sticker",
}
# hand.view: the Godot-space turn (degrees about x, y, z) the card comes up with, a quarter turn about the upright axis.
CARD_HAND_VIEW = [0.0, -90.0, 0.0]

# The dead card's burn, in units of a hundred and sixteenth of the chip's width, so its parts keep their proportions.
BURN_UNIT = GPU_SIZE / 116
BURN_CENTRE = (9.0, 9.0)  # of the crater from the chip's middle, to the right (+y) and up (+z), in units: off-centre
BURN_STEP = 0.00002  # how far each flat layer of the burn stands above the one under it (m)
SOOT_STEP = 0.00005
SOOT_BASE = 0.00005  # the lowest soot step stands this far above the board, under the silkscreen lines' tops


def _blob(
    seed: int, centre: tuple[float, float], radius: float, ragged: float, points: int, squash: tuple[float, float] = (1.0, 1.0)
) -> list[tuple[float, float]]:
    """An irregular, ragged closed outline round `centre` (y, z in metres): `points` corners, each at the radius plus or
    minus `ragged` of it, from a fixed seed so every run draws the same."""
    rng = random.Random(seed)
    out = []
    for i in range(points):
        angle = 2 * math.pi * i / points
        r = radius * (1 + rng.uniform(-ragged, ragged))
        out.append((centre[0] + squash[0] * r * math.cos(angle), centre[1] + squash[1] * r * math.sin(angle)))
    return out


def _crack(path: list[tuple[float, float]], width: float) -> list[tuple[float, float]]:
    """A thin ribbon along a line of (y, z) points, as one outline: down one side and back up the other."""
    left, right = [], []
    for i, (y, z) in enumerate(path):
        ay, az = path[max(i - 1, 0)]
        by, bz = path[min(i + 1, len(path) - 1)]
        dy, dz = by - ay, bz - az
        n = math.hypot(dy, dz)
        ny, nz = -dz / n * width / 2, dy / n * width / 2
        left.append((y + ny, z + nz))
        right.append((y - ny, z - nz))
    return left + right[::-1]


def burn_shapes(chip_top: float, board_top: float) -> tuple[Builder, Builder]:
    """The burn of the dead card, as two meshes of flat layers (no thickness, so no outline is drawn between steps). On the
    chip: a ragged ring of brown, a darker ring inside it, a black crater, all off-centre, and dark cracks running from the
    crater to the chip's edge. On the board round the chip: soot in three flat steps, darkest nearest the chip. Each layer
    stands a fraction of a millimetre above the one under it."""
    u = BURN_UNIT
    cy, cz = GPU_Y + BURN_CENTRE[0] * u, GPU_Z + BURN_CENTRE[1] * u
    burn = Builder()
    for k, (ramp, radius, ragged) in enumerate(
        (("scorch_edge", 40, 0.16), ("scorch_ring", 33, 0.18), ("scorch_char", 26, 0.20), ("scorch", 17, 0.25))
    ):
        burn.flat(_blob(11 + k, (cy, cz), radius * u, ragged, 26), chip_top + BURN_STEP * (k + 1), ramp)
    # cracks: from the crater across the chip, each ending at the chip's edge (y and z in units from the crater)
    for path in (
        [(0, 0), (-22, -14), (-38, -12), (-58, -30)],
        [(0, 0), (12, -24), (8, -42), (20, -62)],
        [(0, 0), (22, 14), (36, 30)],
    ):
        burn.flat(_crack([(cy + a * u, cz + b * u) for a, b in path], 3.2 * u), chip_top + BURN_STEP * 5, "scorch")
    soot = Builder()
    for k, (ramp, radius) in enumerate((("soot_1", 98), ("soot_2", 84), ("soot_3", 70))):
        soot.flat(_blob(5 + k, (cy, cz + 6 * u), radius * u, 0.13, 30), board_top + SOOT_BASE + SOOT_STEP * (k + 1), ramp)
    return burn, soot


def build_vga_card() -> tuple[bpy.types.Object, bpy.types.Object, list[bpy.types.Object]]:
    """The ISA VGA card: a green board with a large black graphics chip, six black memory chips, a
    small crystal can, a few capacitors, silkscreen lines and gold edge-connector fingers, a maker
    sticker (our own invented maker name, no real brand), and a steel bracket plate at its back with
    a video connector (our own plain socket shape) and a flange reaching over the panel's top for the
    bracket screw. The origin is the middle of the board's lower edge, which stands in the ISA slot
    (slot.isa.1); the bracket fills the slot cover opening at the back, so it shows with the cover on.
    Named parts, children of the card: `gpu_chip`, `edge_fingers`, `maker_sticker`, `video_connector`, six `memory_chip_N` and
    `scorch` (a burnt patch, a child of `gpu_chip`, which the game shows on the dead card only) and its child `scorch_soot` (the soot on the board round the chip). The card carries `hand.view`,
    and its parts carry `label.close` (the names shown in the hand view). Returns the card and the
    empty `screw.bracket` (its child)."""
    b = Builder()
    length = CARD_BOARD_BACK - CARD_BOARD_FRONT
    mid = (CARD_BOARD_BACK + CARD_BOARD_FRONT) / 2
    b.box((0, mid, CARD_BOARD_HEIGHT / 2), (CARD_BOARD_THICK, length, CARD_BOARD_HEIGHT), "pcb")
    top = CARD_BOARD_THICK / 2
    # Memory chips: black packages in two rows, each with a pin-1 dot of silkscreen white, each its own mesh (named in the hand view).
    memory_chips = []
    for y in MEMORY_YS:
        for z in MEMORY_ZS:
            m = Builder()
            m.box((top + MEMORY_SIZE[2] / 2, y, z), (MEMORY_SIZE[2], MEMORY_SIZE[0], MEMORY_SIZE[1]), "chip", ("-x",))
            m.box((top + MEMORY_SIZE[2] + 0.0001, y - 0.006, z + 0.003), (0.0002, 0.0014, 0.0014), "silk", ("-x",))
            memory_chips.append(m.finish(f"memory_chip_{len(memory_chips) + 1}"))
    # The crystal can: a small steel box with a dark top, and four capacitors standing on the board.
    b.box((top + 0.002, 0.074, 0.070), (0.004, 0.011, 0.005), "steel", ("-x",))
    for y, z in ((-0.075, 0.020), (-0.060, 0.020), (0.020, 0.012), (0.040, 0.012)):
        b.cylinder_x((top + 0.004, y, z), 0.0035, 0.008, 10, "cap_blue", ("-x",))
    # Silkscreen: thin white outlines round the graphics chip and the memory block, and a line along the bracket end.
    sx = top + 0.0001
    half = GPU_SIZE / 2 + 0.004
    for dy, dz, sy, sz in (
        (-half, 0, 0.0004, 2 * half),
        (half, 0, 0.0004, 2 * half),
        (0, -half, 2 * half, 0.0004),
        (0, half, 2 * half, 0.0004),
    ):
        b.box((sx, GPU_Y + dy, GPU_Z + dz), (0.0002, sy, sz), "silk", ("-x",))
    for z in (0.044, 0.078):
        b.box((sx, 0.034, z), (0.0002, 0.062, 0.0004), "silk", ("-x",))
    b.box((sx, 0.088, 0.045), (0.0002, 0.0004, 0.060), "silk", ("-x",))
    # The bracket is its own mesh (the hover outline boxes each mesh, so the card's board does not claim the panel round it).
    br = Builder()
    # The bracket plate, from the bottom of the opening to just under the cover's lip.
    bx = CARD_BRACKET_WIDTH / 2 - CARD_BOARD_THICK
    bz = (CARD_BRACKET_Z0 + CARD_BRACKET_Z1) / 2
    br.box(
        (bx, CARD_BRACKET_FACE - CARD_BRACKET_THICK / 2, bz),
        (CARD_BRACKET_WIDTH, CARD_BRACKET_THICK, CARD_BRACKET_Z1 - CARD_BRACKET_Z0),
        "steel",
    )
    # The video connector, its own mesh: a dark shell on the bracket's outer face, with a lighter hood round it.
    vc = Builder()
    vc.box((bx, CARD_BRACKET_FACE + 0.004, 0.030), (0.028, 0.008, 0.013), "steel_dark", ("-y",))
    vc.box((bx, CARD_BRACKET_FACE + 0.0085, 0.030), (0.022, 0.001, 0.008), "case_dark", ("-y",))
    card = b.finish("vga_card", "VGA card")

    parts = [br.finish("card_bracket"), vc.finish("video_connector"), *memory_chips]
    g = Builder()
    g.box((top + GPU_THICK / 2, GPU_Y, GPU_Z), (GPU_THICK, GPU_SIZE, GPU_SIZE), "chip", ("-x",))
    gpu_chip = g.finish("gpu_chip")
    parts.append(gpu_chip)
    f = Builder()
    pitch = 0.0042
    for run_start in (-0.080, 0.002):
        for n in range(FINGERS // 2):
            y = run_start + n * pitch
            for side in (1, -1):
                f.box((side * (top + 0.0001), y, FINGER_REACH / 2), (0.0002, 0.0026, FINGER_REACH), "gold", ("-x" if side > 0 else "+x",))
    parts.append(f.finish("edge_fingers"))
    st = Builder()
    st.box((top + 0.0002, STICKER_Y, STICKER_Z), (0.0004, 0.026, 0.0075), "tex_card_sticker", ("-x",))
    parts.append(st.finish("maker_sticker"))
    # The burnt patch (`scorch`, on the chip) and the soot round it (`scorch_soot`, on the board, a child of `scorch`): see burn_shapes.
    burn, soot = burn_shapes(top + GPU_THICK, top)
    scorch = burn.finish("scorch")
    scorch_soot = soot.finish("scorch_soot")
    for part in parts:
        part.parent = card
    scorch.parent = gpu_chip
    scorch_soot.parent = scorch
    parts.append(scorch)
    parts.append(scorch_soot)
    # What the hand view names (label.close, never "burnt" or "dead"; the scorch patch is named by the graphics chip it is on),
    # and the card's own mark: it is viewable, and comes up with its chip side (+x here) facing the player.
    for part in parts:
        if part.name in CLOSE_LABELS:
            part["label.close"] = CLOSE_LABELS[part.name]
        elif part.name.startswith("memory_chip_"):
            part["label.close"] = "Memory chip"
    card["hand.view"] = CARD_HAND_VIEW
    screw = add_empty("screw.bracket", (bx, CARD_BRACKET_FACE, CARD_SCREW_Z), card)
    return card, screw, parts


def main(out_dir: str) -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(out_dir, exist_ok=True)
    TEXTURES["tex_card_sticker"] = paint_card_sticker
    card, _screw, _parts = build_vga_card()
    export_glb(card, os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
