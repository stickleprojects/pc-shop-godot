"""The M3 pan-head screw, our own drawing: its axis is +Y and its origin the underside of the head.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb

This file only runs inside Blender. A prop is not a machine part: it has no part.json (assets/props, docs/parts.md).
"""

from __future__ import annotations

import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 3, "tools"))

from models.shared import TEXTURES, Builder, Pixel, export_glb, reset_scene  # noqa: E402

def _canvas(w: int, h: int, fill: Pixel) -> list[list[Pixel]]:
    return [[fill for _ in range(w)] for _ in range(h)]


def paint_screw_head() -> list[list[Pixel]]:
    """A pale head with a dark cross slot."""
    img = _canvas(16, 16, (0.92, 0.92, 0.92))
    for i in range(3, 13):
        for t in (7, 8):
            img[i][t] = (0.12, 0.12, 0.14)
            img[t][i] = (0.12, 0.12, 0.14)
    return img


# Materials that carry a pixel texture: name -> painter.
TEXTURES.update({"tex_screw_head": paint_screw_head})


def build_screw() -> bpy.types.Object:
    """One M3 pan-head screw whose axis is +Y. Its origin is the underside of the head: the head
    stands 3 mm out of the surface and the 8 mm shank runs into it along -Y, so as the screw turns
    and backs out the shank comes into view (playtest, 14 Dec 2026: the first version had no shank).
    The shank is a core cylinder with a helical thread (pitch 1 mm, a little coarser than a real
    M3 so the turns read at 640x480) and a rounded tip. The head's top carries a painted cross."""
    b = Builder()
    shank = 0.008
    # The head: a 6-sided pan, its underside (against the surface) left out.
    b.cylinder_y((0, 0.0015, 0), 0.005, 0.003, 6, "tex_screw_head", ("-y",))
    # The cross slot, two flat strips just proud of the head's top.
    for size in ((0.007, 0.0004, 0.001), (0.001, 0.0004, 0.007)):
        b.box((0, 0.0032, 0), size, "case_dark", ("-y", "+x", "-x", "+z", "-z"))
    # The shank's core, closed at the tip and open at the head.
    b.cylinder_y((0, -shank / 2, 0), 0.0019, shank, 12, "steel_dark", ("+y",))
    b.thread_y(0.0, shank - 0.001, 0.0019, 0.0027, 0.001, "steel")
    return b.finish("screw_m3", "Screw")


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    export_glb(build_screw(), os.path.join(out_dir, "model.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
