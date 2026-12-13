"""Export each top-level model of assets/models/models.blend to its own .glb for Godot.

Usage: blender -b assets/models/models.blend --python tools/export_gltf.py -- OUT_DIR

Each top-level object (the chassis, the cover, the screw, the bench) becomes OUT_DIR/<name>.glb,
with its children: the named empties (screw.M3.01 and so on) come into Godot as Node3D nodes
with those names, which the game reads as behaviour. Godot's glTF importer converts Blender's
Z-up to Godot's Y-up. The .glb files are committed, so CI never needs Blender.

This file only runs inside Blender.
"""

from __future__ import annotations

import os
import sys

import bpy


def export(out_dir: str) -> None:
    os.makedirs(out_dir, exist_ok=True)
    roots = [o for o in bpy.context.scene.objects if o.parent is None]
    for root in roots:
        bpy.ops.object.select_all(action="DESELECT")
        root.select_set(True)
        for child in root.children_recursive:
            child.select_set(True)
        path = os.path.join(out_dir, f"{root.name}.glb")
        bpy.ops.export_scene.gltf(
            filepath=path,
            export_format="GLB",
            use_selection=True,
            export_apply=True,
            export_extras=True,
        )
        print("export_gltf:", path)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b assets/models/models.blend --python tools/export_gltf.py -- OUT_DIR")
    export(args[0])
