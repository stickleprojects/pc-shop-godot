"""The mains cable, our own drawing: coiled and lying on the bench (a C13 plug, a flat coil and a three-pin plug), and plugged into the back of the machine
(the same C13 plug in the power supply's inlet, the cable sagging to the bench and running off through it).

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb (coiled) and OUT_DIR/plugged.glb (plugged in)

This file only runs inside Blender. A prop is not a machine part: it has no part.json (assets/props, docs/parts.md).
"""

from __future__ import annotations

import math
import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 5, "tools"))

from models.shared import INLET_CHAMFER, INLET_SIZE, INLET_WALL, Builder, c14_outline, export_glb, reset_scene  # noqa: E402

C13_FIT = 0.002  # the C13 plug's insert is this much smaller than the shroud's inside, each side
C13_BODY_GROW = 0.001  # the plug's moulded body is this much bigger than the shroud's outside, each side
C13_INSERT_LENGTH = 0.017
C13_BODY_LENGTH = 0.030
CABLE_RADIUS = 0.0065
# The flexible run is a coil lying on the bench (0017, Kieron, 16 Dec 2026: "cable needs to be coiled"): a straight tail out of the C13 plug,
# a flat helix of COIL_TURNS loops of radius COIL_RADIUS that climbs COIL_PITCH a turn, and a straight tail on to the mains plug.
COIL_RADIUS = 0.05
COIL_TURNS = 2
COIL_PITCH = 0.011
COIL_STEPS = 24  # straight pieces to a turn
TAIL_IN = 0.05  # from the C13 plug's body to where the coil starts (the coil's lowest point is level with the plug's end)
TAIL_OUT = 0.075  # from where the coil ends to the mains plug's body, so the plug stands clear of the loops
CABLE_SIDES = 10  # sides of the cable's cross-section
MAINS_PLUG_SIZE = (0.050, 0.036, 0.050)  # the three-pin plug's body (x, y, z); it stands on the bench, pins towards +y, cable entering at -y
MAINS_PIN_LENGTH = 0.017
# The plugged cable, in the frame of the inlet's point (its origin at the shroud's outer end): the case stands on the bench, so the bench is this far below it
# (the height of the power supply's middle, from the case's build.py and the supply's inlet at that height).
INLET_HEIGHT = 0.106
SAG_START = 0.012  # the straight run out of the plug's body before the cable starts down
SAG_LENGTH = 0.060  # how far along +y the cable comes down to the bench in
SAG_STEPS = 16
TURN_RADIUS = 0.045  # the quarter turn on the bench, towards the middle of the back (-x)
TURN_STEPS = 10
DIVE_LENGTH = 0.012  # the end goes down into the bench, as through a cable hole
MAINS_PINS = (  # a pin's centre (x, z from the body's centre) and size (x, z): the earth pin above, line and neutral below
    ((0.0, 0.014), (0.004, 0.007)),
    ((-0.0095, -0.008), (0.006, 0.004)),
    ((0.0095, -0.008), (0.006, 0.004)),
)


def build_power_cable() -> bpy.types.Object:
    """The mains cable, lying on the bench (z = 0), in its own frame: the C13 plug's insert end at the origin, the plug pointing along -y
    and the cable going off along +y, across, and on to a UK three-pin plug at the far end whose pins point along +y."""
    p = Builder()
    zc = INLET_SIZE[1] / 2 + C13_BODY_GROW  # the plug's centre height, so its body stands on the bench
    insert = c14_outline(0.0, zc, INLET_SIZE[0] - 2 * (INLET_WALL + C13_FIT), INLET_SIZE[1] - 2 * (INLET_WALL + C13_FIT), INLET_CHAMFER)
    p.prism_y(insert, -C13_INSERT_LENGTH, 0.0, "steel_dark")
    body = c14_outline(0.0, zc, INLET_SIZE[0] + 2 * C13_BODY_GROW, INLET_SIZE[1] + 2 * C13_BODY_GROW, INLET_CHAMFER)
    p.prism_y(body, 0.0, C13_BODY_LENGTH, "steel_dark")
    r = CABLE_RADIUS
    start = (0.0, C13_BODY_LENGTH)
    cy = start[1] + TAIL_IN
    p.cylinder_between((start[0], start[1], r), (0.0, cy, r), r, CABLE_SIDES, "steel_dark")
    # the helix: round a centre COIL_RADIUS to the right of the tail, starting at its left-most point and heading +y
    steps = COIL_TURNS * COIL_STEPS
    last = (0.0, cy, r)
    for k in range(1, steps + 1):
        t = 2 * math.pi * k / COIL_STEPS
        point = (COIL_RADIUS - COIL_RADIUS * math.cos(t), cy + COIL_RADIUS * math.sin(t), r + COIL_PITCH * k / COIL_STEPS)
        p.cylinder_between(last, point, r, CABLE_SIDES, "steel_dark")
        last = point
    end = (0.0, cy + TAIL_OUT, last[2])
    p.cylinder_between(last, end, r, CABLE_SIDES, "steel_dark")
    sx, sy, sz = MAINS_PLUG_SIZE
    py = end[1] + sy / 2
    p.box((end[0], py, sz / 2), MAINS_PLUG_SIZE, "case", ("-z",))
    for (px, pz), (w, h) in MAINS_PINS:
        p.box((end[0] + px, py + sy / 2 + MAINS_PIN_LENGTH / 2, sz / 2 + pz), (w, MAINS_PIN_LENGTH, h), "steel")
    return p.finish("power_cable", "Power cable")


def build_plugged_cable() -> bpy.types.Object:
    """The plug in the inlet (its insert going in along -y), and the cable from it down to the bench, round a quarter turn and down into it."""
    p = Builder()
    insert = c14_outline(0.0, 0.0, INLET_SIZE[0] - 2 * (INLET_WALL + C13_FIT), INLET_SIZE[1] - 2 * (INLET_WALL + C13_FIT), INLET_CHAMFER)
    p.prism_y(insert, -C13_INSERT_LENGTH, 0.0, "steel_dark")
    p.prism_y(c14_outline(0.0, 0.0, INLET_SIZE[0] + 2 * C13_BODY_GROW, INLET_SIZE[1] + 2 * C13_BODY_GROW, INLET_CHAMFER), 0.0, C13_BODY_LENGTH, "steel_dark")
    r = CABLE_RADIUS
    floor = r - INLET_HEIGHT  # the cable's middle when it lies on the bench
    last = (0.0, C13_BODY_LENGTH, 0.0)
    start = (0.0, C13_BODY_LENGTH + SAG_START, 0.0)
    path = [start]
    for k in range(1, SAG_STEPS + 1):
        t = k / SAG_STEPS
        path.append((0.0, start[1] + SAG_LENGTH * t, floor * t * t * (3 - 2 * t)))
    end_y = start[1] + SAG_LENGTH
    for k in range(1, TURN_STEPS + 1):
        angle = math.pi / 2 * k / TURN_STEPS
        path.append((-TURN_RADIUS * (1 - math.cos(angle)), end_y + TURN_RADIUS * math.sin(angle), floor))
    path.append((path[-1][0] - DIVE_LENGTH, path[-1][1], floor - DIVE_LENGTH))
    for point in path:
        p.cylinder_between(last, point, r, CABLE_SIDES, "steel_dark")
        last = point
    return p.finish("power_cable_plugged", "Power cable")


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_power_cable(), os.path.join(out_dir, "model.glb"))
    reset_scene()
    export_glb(build_plugged_cable(), os.path.join(out_dir, "plugged.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
