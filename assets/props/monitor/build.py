"""The small colour monitor, our own design: it faces -Y and its origin is the middle of its foot on the bench.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

This file only runs inside Blender. A prop is not a machine part: it has no part.json (assets/props, docs/parts.md).
"""

from __future__ import annotations

import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 3, "tools"))

from models.shared import Builder, export_glb, reset_scene  # noqa: E402

MONITOR_LIGHT = ((0.13, -0.061, 0.075), (0.016, 0.002, 0.010))  # the monitor's lamp: centre and size, before MONITOR_SCALE


def build_monitor() -> tuple[bpy.types.Object, bpy.types.Object, bpy.types.Object]:
    """A small colour monitor of our own design: a bezel and a tapered back, a neck and a foot, and
    the `screen` mesh (its own child, flat, one UV map over the whole face so the game can put a
    live texture on it). It faces -Y like the case; its origin is the middle of its foot on the bench."""
    b = Builder()
    b.box((0, 0.02, 0.012), (0.24, 0.20, 0.024), "case_dark")  # the foot
    b.box((0, 0.02, 0.045), (0.08, 0.08, 0.042), "case")  # the neck
    b.box((0, -0.03, 0.2), (0.36, 0.06, 0.30), "case")  # the bezel and front of the tube
    b.box((0, 0.10, 0.2), (0.28, 0.20, 0.23), "case")  # the tapered back, drawn as a smaller block
    monitor = b.finish("monitor", "Monitor")
    # The lamp is its own mesh so the game can light it (PowerLights); the ramp is only what it looks like unlit.
    lamp = Builder()
    lamp.box(MONITOR_LIGHT[0], MONITOR_LIGHT[1], "red", ("+y",))
    monitor_light = lamp.finish("monitor_light", "Monitor light")
    monitor_light.parent = monitor
    s = Builder()
    s.box((0, -0.0615, 0.2), (0.28, 0.001, 0.21), "glass", ("+y", "+x", "-x", "+z", "-z"))
    screen = s.finish("screen", "Screen")
    screen.parent = monitor
    return monitor, screen, monitor_light


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    monitor, _screen, _light = build_monitor()
    export_glb(monitor, os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
