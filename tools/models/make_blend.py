"""Draws every part and prop into one Blender file, for looking at them together: the models' source is each folder's build.py, and the
file is a view of them, never committed (`make blend` writes build/models.blend; *.blend is ignored).

Usage: blender -b --factory-startup --python tools/models/make_blend.py -- OUT.blend DIR [DIR...]

Each DIR is a folder of parts (src/Game/assets/parts) or props (src/Game/assets/props); every build.py found under it is run, into one scene. The objects of each
come into a collection named by the part's id (`base/hard-disk/hd40`) or the prop (`props/bench`), and the models are laid out in a row along x,
a little apart, so none hides another.

This file only runs inside Blender.
"""

from __future__ import annotations

import os
import runpy
import sys
import tempfile

import bpy

GAP = 0.3  # metres between one model and the next in the row


def _row_width(roots: list[bpy.types.Object]) -> float:
    """How wide the model is along x: the widest of its objects and their children, by their bounding boxes in the world."""
    xs: list[float] = []
    for root in roots:
        for obj in (root, *root.children_recursive):
            if obj.type == "MESH":
                xs.extend((obj.matrix_world @ v.co).x for v in obj.data.vertices)  # type: ignore[union-attr]
    return (max(xs) - min(xs)) if xs else 0.0


def build_all(dirs: list[str], out: str) -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    assert scene is not None
    os.environ["PCSHOP_KEEP_SCENE"] = "1"  # each build.py draws into the scene it finds, and does not empty it first
    x = 0.0
    names: list[str] = []
    with tempfile.TemporaryDirectory() as tmp:  # a build.py also exports its .glb files; they go here and are thrown away
        for parts in dirs:
            prefix = "props/" if os.path.basename(os.path.normpath(parts)) == "props" else ""
            scripts = sorted(os.path.join(root, "build.py") for root, _dirs, files in os.walk(parts) if "build.py" in files)
            for script in scripts:
                ident = prefix + os.path.relpath(os.path.dirname(script), parts).replace(os.sep, "/")
                before = set(bpy.data.objects)
                collections_before = set(bpy.data.collections)
                sys.argv = [script, "--", os.path.join(tmp, ident)]
                runpy.run_path(script, run_name="__main__")
                made = [o for o in bpy.data.objects if o not in before]
                roots = [o for o in made if o.parent is None]
                collection = bpy.data.collections.new(ident)
                scene.collection.children.link(collection)
                for obj in made:
                    for old in list(obj.users_collection):
                        old.objects.unlink(obj)
                    collection.objects.link(obj)
                for old in [c for c in bpy.data.collections if c not in collections_before and c is not collection]:
                    bpy.data.collections.remove(old)  # the one export_glb made for the model, now empty
                bpy.context.view_layer.update()  # type: ignore[union-attr]
                for root in roots:
                    root.location.x += x
                bpy.context.view_layer.update()  # type: ignore[union-attr]
                x += _row_width(roots) + GAP
                names.append(ident)
    bpy.ops.wm.save_as_mainfile(filepath=out, compress=False)
    print("make_blend:", out, ", ".join(names))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) < 2:
        sys.exit("usage: blender -b --factory-startup --python tools/models/make_blend.py -- OUT.blend DIR [DIR...]")
    build_all(args[1:], args[0])
