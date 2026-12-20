"""The parts box: an open box on the bench that takes the parts taken off the machine, with the lettering PARTS on its front.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

This file only runs inside Blender. A prop is not a machine part: it has no part.json (assets/props, docs/parts.md).
"""

from __future__ import annotations

import math
import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 5, "tools"))

from models.shared import SMOOTH, TEXTURES, Builder, Pixel, export_glb, reset_scene  # noqa: E402

def _canvas(w: int, h: int, fill: Pixel) -> list[list[Pixel]]:
    return [[fill for _ in range(w)] for _ in range(h)]


def _arc(
    centre: tuple[float, float], radii: tuple[float, float], start: float, end: float, steps: int = 16
) -> list[tuple[float, float]]:
    """Points along an ellipse's arc, angles in degrees, clockwise on the page from the right (y runs down)."""
    angles = [math.radians(start + (end - start) * i / steps) for i in range(steps + 1)]
    return [(centre[0] + radii[0] * math.cos(a), centre[1] + radii[1] * math.sin(a)) for a in angles]


# The parts box's letters, drawn by us as pen strokes: the centre lines of each letter, in texels of a LETTER_WIDTH x
# LETTER_HEIGHT cell (y runs down). Many texels to a screen pixel, so the letters stay even at any size on screen.
LETTER_WIDTH, LETTER_HEIGHT, LETTER_GAP, LETTER_STROKE = 28, 42, 8, 8
_BOWL = [(4.0, 4.0), *_arc((15, 13), (9, 9), -90, 90), (4.0, 22.0)]  # the round part of P and R
LETTER_STROKES: dict[str, list[list[tuple[float, float]]]] = {
    "P": [[(4, 4), (4, 38)], _BOWL],
    "A": [[(4, 38), (14, 4), (24, 38)], [(7, 28), (21, 28)]],
    "R": [[(4, 4), (4, 38)], _BOWL, [(13, 22), (24, 38)]],
    "T": [[(4, 4), (24, 4)], [(14, 4), (14, 38)]],
    "S": [[*_arc((14, 12.5), (10, 8.5), -30, -270), *_arc((14, 29.5), (10, 8.5), -90, 150)]],
}


def _distance(x: float, y: float, a: tuple[float, float], b: tuple[float, float]) -> float:
    """How far (x, y) is from the line between a and b."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    length = dx * dx + dy * dy
    t = 0.0 if length == 0 else max(0.0, min(1.0, ((x - a[0]) * dx + (y - a[1]) * dy) / length))
    return math.hypot(x - a[0] - t * dx, y - a[1] - t * dy)


def paint_parts_label() -> list[list[Pixel]]:
    """The parts box's lettering: PARTS in dark strokes with soft edges on a pale plate. Our own
    letters and layout; no font and nothing from elsewhere. Its texture is filtered smoothly (SMOOTH)."""
    text = "PARTS"
    w, h = 200, 64  # the plate's own shape (LABEL_SIZE)
    plate, ink = (0.92, 0.90, 0.80), (0.08, 0.08, 0.12)
    img = _canvas(w, h, plate)
    left = (w - len(text) * (LETTER_WIDTH + LETTER_GAP) + LETTER_GAP) // 2
    top = (h - LETTER_HEIGHT) // 2
    for i, ch in enumerate(text):
        lines = [pair for stroke in LETTER_STROKES[ch] for pair in zip(stroke, stroke[1:])]
        x0 = left + i * (LETTER_WIDTH + LETTER_GAP)
        for y in range(LETTER_HEIGHT):
            for x in range(LETTER_WIDTH):
                away = min(_distance(x + 0.5, y + 0.5, a, b) for a, b in lines)
                cover = max(0.0, min(1.0, LETTER_STROKE / 2 - away + 0.5))  # part ink on the stroke's edge
                r, g, b_ = (p + (k - p) * cover for p, k in zip(plate, ink))
                img[top + y][x0 + x] = (r, g, b_)
    return img


# Materials that carry a pixel texture: name -> painter.
TEXTURES.update({"tex_parts_label": paint_parts_label})
SMOOTH.add("tex_parts_label")

# The parts box (0008): an open box on the bench that takes the parts taken off the machine. Its origin is the
# middle of its floor's underside, on the bench top; it is long front to back (y), like a card lying flat.
BOX_WIDTH, BOX_LENGTH, BOX_HEIGHT = 0.17, 0.27, 0.06  # outside, along x, y, z
BOX_WALL = 0.008
BOX_FLOOR = 0.006
BOX_RIM = 0.004  # the lighter strip along the top of the walls
LABEL_SIZE = (0.150, 0.002, 0.048)  # the PARTS plate on the box's front: width, thickness (it stands this proud of the wall), height
LABEL_Z = 0.028  # its centre height: between the floor line and the rim


def build_parts_box() -> tuple[bpy.types.Object, bpy.types.Object, bpy.types.Object]:
    """The parts box: four walls with a lighter rim, no lid, and the floor as its own child mesh
    (`parts_box_floor`, unlabelled, the inside's footprint) so the game can lay parts on it. Only
    the bench's own colour ramps are used."""
    b = Builder()
    half_w, half_l = BOX_WIDTH / 2, BOX_LENGTH / 2
    wall_h = BOX_HEIGHT - BOX_RIM
    for y in (-(half_l - BOX_WALL / 2), half_l - BOX_WALL / 2):  # front and back walls, full width
        b.box((0, y, wall_h / 2), (BOX_WIDTH, BOX_WALL, wall_h), "case_dark", ("-z",))
        b.box((0, y, wall_h + BOX_RIM / 2), (BOX_WIDTH, BOX_WALL, BOX_RIM), "bench", ("-z",))
    side_len = BOX_LENGTH - 2 * BOX_WALL
    for x in (-(half_w - BOX_WALL / 2), half_w - BOX_WALL / 2):  # side walls, between them
        b.box((x, 0, wall_h / 2), (BOX_WALL, side_len, wall_h), "case_dark", ("-z", "+y", "-y"))
        b.box((x, 0, wall_h + BOX_RIM / 2), (BOX_WALL, side_len, BOX_RIM), "bench", ("-z", "+y", "-y"))
    box = b.finish("parts_box", "Parts box")
    # The PARTS lettering on the front wall (the side facing -y, towards the eye): our own letters. Its mesh has no
    # label, so hovering it names the box.
    plate = Builder()
    plate.box((0, -(half_l + LABEL_SIZE[1] / 2), LABEL_Z), LABEL_SIZE, "tex_parts_label", ("+y",))
    lettering = plate.finish("parts_box_label")
    lettering.parent = box
    f = Builder()
    f.box(
        (0, 0, BOX_FLOOR / 2),
        (BOX_WIDTH - 2 * BOX_WALL, BOX_LENGTH - 2 * BOX_WALL, BOX_FLOOR),
        "case_dark",
        ("-z", "+x", "-x", "+y", "-y"),
    )
    floor = f.finish("parts_box_floor")
    floor.parent = box
    return box, floor, lettering


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    box, _floor, _lettering = build_parts_box()
    export_glb(box, os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
