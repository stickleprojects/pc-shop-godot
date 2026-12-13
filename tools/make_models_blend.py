"""Build assets/models/models.blend from code. Run it inside Blender: it is the source of the models.

Usage: blender -b --factory-startup --python tools/make_models_blend.py -- OUT.blend

The models are original: a generic late-1980s desktop AT case and a plain workbench, made of
boxes and cylinders, with no text objects and no images. Units are metres, Z is up, and the case
faces -Y. The bench top is at z = 0, so the case stands on it with its feet at z = 0.
Materials are named after the colour ramps (case, case_dark, bench, backdrop, ui) that colour them.

This file only runs inside Blender. It came from the frozen DOS version of the game (pc-shop-dos,
13 Dec 2026): the chassis, the cover, the M3 screw and the named screw points screw.M3.01-05.
"""

from __future__ import annotations

import sys

import bmesh
import bpy
from mathutils import Vector

RAMPS = {
    "case": (0.78, 0.74, 0.62),
    "case_dark": (0.12, 0.12, 0.14),
    "bench": (0.55, 0.38, 0.22),
    "backdrop": (0.30, 0.40, 0.55),
    "ui": (1.0, 1.0, 1.0),
}


class Builder:
    """Collects boxes and cylinders into one bmesh, each with a material slot."""

    def __init__(self) -> None:
        self.bm = bmesh.new()
        self.slots: list[str] = []

    def _slot(self, ramp: str) -> int:
        if ramp not in self.slots:
            self.slots.append(ramp)
        return self.slots.index(ramp)

    def box(
        self,
        centre: tuple[float, float, float],
        size: tuple[float, float, float],
        ramp: str,
        hidden: tuple[str, ...] = (),
    ) -> None:
        """A box. `hidden` names faces that lie inside another part ("+y", "-z", ...): they are
        left out, because no view from outside can see them and each one costs drawing time."""
        geom = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = geom["verts"]
        for v in verts:
            v.co = Vector(
                (
                    centre[0] + v.co.x * size[0],
                    centre[1] + v.co.y * size[1],
                    centre[2] + v.co.z * size[2],
                )
            )
        self._paint(verts, ramp)
        self._drop_hidden(verts, hidden)

    def _drop_hidden(self, verts: list[bmesh.types.BMVert], hidden: tuple[str, ...]) -> None:
        """Delete the faces of the new part (given by its vertices) that face a hidden direction."""
        axes = {"x": 0, "y": 1, "z": 2}
        doomed = []
        for name in hidden:
            axis, sign = axes[name[1]], 1.0 if name[0] == "+" else -1.0
            faces = {f for v in verts for f in v.link_faces}
            for f in faces:
                f.normal_update()
                if f.normal[axis] * sign > 0.99:
                    doomed.append(f)
        if doomed:
            bmesh.ops.delete(self.bm, geom=list(set(doomed)), context="FACES")

    def cylinder_y(
        self,
        centre: tuple[float, float, float],
        radius: float,
        depth: float,
        segments: int,
        ramp: str,
        hidden: tuple[str, ...] = (),
    ) -> None:
        """A cylinder whose axis runs along Y (facing the front or back of the case)."""
        geom = bmesh.ops.create_cone(
            self.bm,
            cap_ends=True,
            segments=segments,
            radius1=radius,
            radius2=radius,
            depth=depth,
        )
        verts = geom["verts"]
        for v in verts:
            # create_cone has its axis on Z: turn it so the axis is Y.
            v.co = Vector((centre[0] + v.co.x, centre[1] + v.co.z, centre[2] - v.co.y))
        self._paint(verts, ramp)
        self._drop_hidden(verts, hidden)

    def _paint(self, verts: list[bmesh.types.BMVert], ramp: str) -> None:
        index = self._slot(ramp)
        faces = {f for v in verts for f in v.link_faces}
        for f in faces:
            f.material_index = index

    def finish(self, name: str) -> bpy.types.Object:
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces[:])
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces[:])
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for ramp in self.slots:
            mesh.materials.append(material(ramp))
        for poly in mesh.polygons:
            poly.use_smooth = False
        obj = bpy.data.objects.new(name, mesh)
        return obj


def material(ramp: str) -> bpy.types.Material:
    mat = bpy.data.materials.get(ramp)
    if mat is None:
        mat = bpy.data.materials.new(ramp)
        r, g, b = RAMPS[ramp]
        mat.diffuse_color = (r, g, b, 1.0)  # type: ignore[assignment]
    return mat


# The case's back: the panel (chassis) and the cover's lip meet at PANEL_IN..PANEL_OUT in y. The
# screws sit on the lip's outer face; the fan, sockets and slot covers sit on the panel's.
FOOT = 0.012
BASE_TOP = FOOT + 0.025  # the top of the base, where the cover's sides stand
COVER_TOP = BASE_TOP + 0.125
PANEL_IN, PANEL_OUT = 0.2025, 0.2075  # the back panel's inner and outer faces (y)
LIP_Z = 0.142  # the lip covers the back edge above this height
SCREW_Z = 0.152
SCREW_XS = (-0.24, -0.12, 0.0, 0.12, 0.24)
VIEW_CLOSED = [0.0, 60.0, 22.0, 1.60, 0.62]


def build_case() -> bpy.types.Object:
    """The chassis: base, front bezel and back panel, drawn from outside only. The cover
    (build_cover) and the screws (build_screw) are their own models.

    The inside (floor, inner walls, drive cage) is left out for now: a face that points at the eye
    but lies behind the cover is drawn and then covered, and measured on the 486DX2-66 settings
    that overdraw alone costs a quarter of the frame rate. It comes with the step that takes the
    cover off, with a way to skip it while the cover is on."""
    b = Builder()
    foot = FOOT
    b.box((0, 0, foot + 0.0125), (0.50, 0.40, 0.025), "case_dark", ("-z", "+z"))
    b.box((0, -0.2125, foot + 0.025 + 0.0625), (0.53, 0.015, 0.125), "case", ("+y",))
    # Back panel, up to the cover's lip.
    b.box(
        (0, (PANEL_IN + PANEL_OUT) / 2, (BASE_TOP + LIP_Z) / 2),
        (0.53, PANEL_OUT - PANEL_IN, LIP_Z - BASE_TOP),
        "case",
        ("+z", "-y"),
    )
    # Feet.
    for x in (-0.22, 0.22):
        for y in (-0.15, 0.15):
            b.box((x, y, foot / 2), (0.05, 0.035, foot), "case_dark", ("+z",))
    # Two 5.25 inch drive bays on the right of the front, and a 3.5 inch floppy slot.
    zc = foot + 0.025 + 0.0625
    for z in (zc + 0.03, zc - 0.03):
        b.box((0.13, -0.2225, z), (0.150, 0.006, 0.048), "case_dark", ("+y",))
        b.box((0.13, -0.2255, z), (0.138, 0.006, 0.036), "case", ("+y",))
        b.box((0.13, -0.2290, z), (0.100, 0.003, 0.004), "case_dark", ("+y",))
    b.box((-0.02, -0.2225, zc + 0.03), (0.095, 0.006, 0.030), "case_dark", ("+y",))
    b.box((-0.02, -0.2260, zc + 0.03), (0.003, 0.003, 0.020), "case_dark", ("+y",))
    # Power LED, turbo LED, keylock and a push switch on the lower front.
    b.box((-0.08, -0.2225, zc - 0.045), (0.008, 0.004, 0.005), "ui", ("+y",))
    b.box((-0.065, -0.2225, zc - 0.045), (0.008, 0.004, 0.005), "case_dark", ("+y",))
    b.cylinder_y((-0.035, -0.2235, zc - 0.045), 0.009, 0.005, 12, "case_dark", ("+y",))
    b.box((-0.0, -0.2235, zc - 0.045), (0.020, 0.007, 0.012), "case_dark", ("+y",))
    # Vents: a row of slots on the front, left side.
    for i in range(10):
        b.box(
            (-0.245 + i * 0.0095, -0.2225, zc - 0.0), (0.0035, 0.004, 0.085), "case_dark", ("+y",)
        )
    # Back: fan grille, power socket, mains switch, keyboard socket, slot covers.
    yb = PANEL_OUT
    b.cylinder_y((0.17, yb + 0.002, zc + 0.02), 0.032, 0.004, 24, "case_dark", ("-y",))
    b.cylinder_y((0.17, yb + 0.005, zc + 0.02), 0.008, 0.004, 12, "case", ("-y",))
    b.box((0.105, yb + 0.003, zc - 0.03), (0.04, 0.006, 0.026), "case_dark", ("-y",))
    b.box((0.17, yb + 0.003, zc - 0.03), (0.02, 0.006, 0.014), "case_dark", ("-y",))
    b.cylinder_y((-0.20, yb + 0.003, zc + 0.03), 0.009, 0.006, 12, "case_dark", ("-y",))
    for i in range(3):
        b.box(
            (-0.10 + i * 0.05, yb + 0.002, zc - 0.015), (0.040, 0.004, 0.080), "case_dark", ("-y",)
        )
    obj = b.finish("case_at_desktop")
    # The camera limits for the closed case: eye minimum, maximum and start in degrees, then the
    # zoom-out and zoom-in distances in metres. The zoom-in figure was set by measuring AC8's two
    # targets (test_zoom_targets in tests/host/test_render.c).
    obj["view.closed"] = VIEW_CLOSED
    return obj


def build_cover() -> bpy.types.Object:
    """The U-shaped cover: a top and two sides, and a lip over the back panel's top edge that the
    screws go through. Open at the front (the bezel), the bottom and the back. Like the chassis it
    has its outside only (see build_case)."""
    b = Builder()
    wall = 0.006
    length = PANEL_IN + 0.205  # from the bezel's back (y = -0.205) to the panel's inner face
    mid = (PANEL_IN - 0.205) / 2
    b.box(
        (0, mid, COVER_TOP - wall / 2),
        (0.53 - 2 * wall, length, wall),
        "case",
        ("-y", "+y", "+x", "-x", "-z"),
    )
    for x, inner in ((-0.265 + wall / 2, "+x"), (0.265 - wall / 2, "-x")):
        b.box(
            (x, mid, (BASE_TOP + COVER_TOP) / 2),
            (wall, length, COVER_TOP - BASE_TOP),
            "case",
            ("-y", "+y", "-z", inner),
        )
    # The lip over the back edge, with the screws on it.
    b.box(
        (0, (PANEL_IN + PANEL_OUT) / 2, (LIP_Z + COVER_TOP) / 2),
        (0.53, PANEL_OUT - PANEL_IN, COVER_TOP - LIP_Z),
        "case",
        ("-z", "-y"),
    )
    return b.finish("cover")


def build_screw() -> bpy.types.Object:
    """One M3 pan-head screw whose axis is +Y. Its origin is the underside of the head: the head
    stands 3 mm out of the surface. There is no shank: it would sit inside the panel, where it is
    never seen (Kieron, 13 Dec 2026; M4 brings a fuller screw back for the backing-out
    animation)."""
    b = Builder()
    # The head: a 6-sided pan, its underside (against the surface) left out.
    b.cylinder_y((0, 0.0015, 0), 0.005, 0.003, 6, "ui", ("-y",))
    # The cross slot, two flat strips just proud of the head's top.
    for size in ((0.007, 0.0004, 0.001), (0.001, 0.0004, 0.007)):
        b.box((0, 0.0032, 0), size, "case_dark", ("-y", "+x", "-x", "+z", "-z"))
    return b.finish("screw_m3")


def build_bench() -> bpy.types.Object:
    b = Builder()
    top = 0.04
    b.box((0, 0, -top / 2), (1.80, 0.80, top), "bench")
    for x in (-0.84, 0.84):
        for y in (-0.34, 0.34):
            b.box((x, y, -top - 0.36), (0.06, 0.06, 0.72), "case_dark")
    b.box((0, 0.34, -top - 0.08), (1.62, 0.04, 0.12), "bench")  # back rail
    b.box((0, -0.34, -top - 0.08), (1.62, 0.04, 0.12), "bench")  # front rail
    b.box((0, 0, -0.60), (1.70, 0.70, 0.03), "bench")  # lower shelf
    # A drawer under the top, on the right.
    b.box((0.45, -0.372, -top - 0.075), (0.60, 0.016, 0.11), "case_dark")
    b.box((0.45, -0.384, -top - 0.075), (0.12, 0.008, 0.015), "case")
    return b.finish("bench")


def add_empty(
    name: str, location: tuple[float, float, float], parent: bpy.types.Object
) -> bpy.types.Object:
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_type = "PLAIN_AXES"
    empty.parent = parent
    empty.location = location
    return empty


def main(out: str) -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    models = bpy.data.collections.new("models")
    scene = bpy.context.scene
    assert scene is not None
    scene.collection.children.link(models)
    zc = 0.012 + 0.025 + 0.0625
    case = build_case()
    cover = build_cover()
    screw = build_screw()
    bench = build_bench()
    for obj in (case, cover, screw, bench):
        models.objects.link(obj)
    points = {
        "bay_upper": (0.13, -0.23, zc + 0.03),
        "bay_lower": (0.13, -0.23, zc - 0.03),
        "floppy": (-0.02, -0.23, zc + 0.03),
        "psu_fan": (0.17, 0.21, zc + 0.02),
    }
    for name, loc in points.items():
        models.objects.link(add_empty(name, loc, case))
    # The cover's screws: one point per screw on the lip's outer face (the screw model's origin
    # goes there). The game finds them by these names, `screw.M3.<nn>`, and nothing else.
    for n, x in enumerate(SCREW_XS, start=1):
        models.objects.link(add_empty(f"screw.M3.{n:02d}", (x, PANEL_OUT, SCREW_Z), case))
    models.objects.link(add_empty("case_origin", (0.0, 0.0, 0.0), bench))
    bpy.ops.wm.save_as_mainfile(filepath=out, compress=False)
    tris = {
        o.name: len(o.data.polygons)  # type: ignore[union-attr]
        for o in models.objects
        if o.type == "MESH"
    }
    print("make_models_blend:", out, tris)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --python tools/make_models_blend.py -- OUT.blend")
    main(args[0])
