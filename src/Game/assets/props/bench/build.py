"""The workbench, the plain wall behind it (`backdrop`) and the named places the game puts things at (`place.*`, `case_origin`).

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

This file only runs inside Blender. A prop is not a machine part: it has no part.json (assets/props, docs/parts.md).
"""

from __future__ import annotations

import math
import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 3, "tools"))

from models.shared import Builder, add_empty, export_glb, reset_scene  # noqa: E402

# The case's numbers the cover's resting place is worked out from (assets/parts/base/case/at-desktop/build.py has the same ones).
FOOT = 0.012
BASE_TOP = FOOT + 0.025  # the top of the base, where the cover's sides stand
COVER_TOP = BASE_TOP + 0.125
PANEL_IN, PANEL_OUT = 0.2025, 0.2075  # the back panel's inner and outer faces (y)

MONITOR_X, MONITOR_Y = -0.10, 0.57  # place.monitor: the foot's middle on the bench top, behind the case and a little to its left (far enough in that the ticket panel does not cover the screen's left edge, and with it the POST prompt, at the start view)
MONITOR_SCALE = 1.45  # the monitor's size: a big tube, so its POST text is legible at the game's frame size from the start view
MONITOR_YAW = math.radians(13)  # turned a little to the right, to face the eye (which is in front of the case's axis)
LOOSE_CARD_X, LOOSE_CARD_Y = 0.62, -0.22  # place.loose_card: where the card's origin lies, flat
PARTS_BOX_X, PARTS_BOX_Y = 0.775, 0.15  # place.parts_box: right of and behind the rest card, clear of the cover's sweep (0.68 m from the axis), and wholly in frame at the whole-bench zoom (moved back from (0.79, -0.06), whose right edge was 34 px out of the frame)
CARD_BOARD_THICK = 0.0016
CABLE_PLACE = (-0.42, -0.26)  # place.power_cable: the C13 plug's end, on the bench to the left of the case, outside the case's turning circle (0.34 m) and inside the bench's front edge (y = -0.40), and in view at the start; the cable runs back from it along +y, its coil to the right of it

COVER_TRAVEL = 0.42  # how far the cover slides back along its rails to come off (metres)
# Where the cover rests once it is out of the way (Kieron, playtest 14 Dec): in the background, standing on
# its back edge and leaning against the wall behind the bench with its ribbed top towards the eye, to the
# right of the case and clear of it however the case is turned. COVER_BACKGROUND is the cover origin's
# place and tilt (degrees about x) for that: the lowest corner is on the bench top and the highest touches the wall.
COVER_LEAN = 80.0  # about x: 90 would stand it upright, less leans its top back against the wall
COVER_BACKGROUND_X = 0.58
# The backdrop's front face. It has to clear the cover's slide-off place at any yaw: the cover's far
# corner is sqrt(0.265^2 + (PANEL_OUT + COVER_TRAVEL)^2) = 0.68 m from the turntable's axis, so the wall
# is 0.85 m behind it (0.17 m of margin). The bench top runs back to the wall, so the cover can stand on it.
BACKDROP_FRONT = 0.85
WALL_Y = BACKDROP_FRONT - 0.01  # the cover stops 1 cm short of the wall


def cover_background() -> tuple[tuple[float, float, float], tuple[float, float, float]]:
    """The cover origin's location and rotation_euler (radians) at its place in the background."""
    lean = math.radians(COVER_LEAN)
    back, front = PANEL_OUT, -0.205  # the cover's ends along y (the lip's outer face, the bezel's back)
    ys = []
    zs = []
    for y in (front, back):
        for z in (BASE_TOP, COVER_TOP):
            ys.append(y * math.cos(lean) - z * math.sin(lean))
            zs.append(y * math.sin(lean) + z * math.cos(lean))
    return (COVER_BACKGROUND_X, WALL_Y - max(ys), -min(zs)), (lean, 0.0, 0.0)


def build_bench() -> tuple[bpy.types.Object, bpy.types.Object]:
    """The workbench, and the plain wall behind it (its own child mesh, `backdrop`)."""
    b = Builder()
    top = 0.04
    # The top runs from the front edge (y = -0.40) back to the backdrop, so the cover can stand on it.
    front, back = -0.40, BACKDROP_FRONT
    mid, depth = (front + back) / 2, back - front
    b.box((0, mid, -top / 2), (1.80, depth, top), "bench")
    for x in (-0.84, 0.84):
        for y in (front + 0.06, back - 0.06):
            b.box((x, y, -top - 0.36), (0.06, 0.06, 0.72), "case_dark")
    b.box((0, back - 0.06, -top - 0.08), (1.62, 0.04, 0.12), "bench")  # back rail
    b.box((0, front + 0.06, -top - 0.08), (1.62, 0.04, 0.12), "bench")  # front rail
    b.box((0, mid, -0.60), (1.70, depth - 0.10, 0.03), "bench")  # lower shelf
    # A drawer under the top, on the right.
    b.box((0.45, -0.372, -top - 0.075), (0.60, 0.016, 0.11), "case_dark")
    b.box((0.45, -0.384, -top - 0.075), (0.12, 0.008, 0.015), "case")
    w = Builder()
    # Wide and tall enough that the eye never sees past its edges, at the whole-bench zoom, at any elevation.
    w.box((0, BACKDROP_FRONT + 0.01, 0.40), (4.00, 0.02, 2.40), "backdrop", ("+y",))
    return b.finish("bench"), w.finish("backdrop")


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    bench, backdrop = build_bench()
    backdrop.parent = bench
    # The named places the game puts things at, all children of the bench. Where the cover's origin goes, and how it is turned, when it rests in the background.
    where, tilt = cover_background()
    add_empty("case_origin", (0.0, 0.0, 0.0), bench)
    add_empty("place.cover_background", where, bench, tilt)
    # The monitor stands behind the case and a little to its left, clear of it at any yaw (the case's far corner is
    # 0.34 m from the axis) and on the side away from the cover's background place, where the eye at the start
    # view sees its whole screen above the case (so its POST text can be read); the empty's scale sizes it.
    monitor_place = add_empty("place.monitor", (MONITOR_X, MONITOR_Y, 0.0), bench, (0.0, 0.0, MONITOR_YAW))
    monitor_place.scale = (MONITOR_SCALE, MONITOR_SCALE, MONITOR_SCALE)
    # A loose card lies flat on the bench at the front right, board down and chips and bracket flange up
    # (rotated a quarter turn about y), clear of the case at any yaw and of the cover's place at the back. It is
    # the bench's one rest place: a card taken out of the machine goes to the parts box (0008).
    add_empty("place.loose_card", (LOOSE_CARD_X, LOOSE_CARD_Y, CARD_BOARD_THICK / 2), bench, (0.0, -math.pi / 2, 0.0))
    add_empty("place.power_cable", (CABLE_PLACE[0], CABLE_PLACE[1], 0.0), bench)
    add_empty("place.parts_box", (PARTS_BOX_X, PARTS_BOX_Y, 0.0), bench)
    export_glb(bench, os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
