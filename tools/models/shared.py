"""Drawing code shared by every model: the colour ramps, the Builder that collects boxes and cylinders into one mesh, and the materials.

Used by the build.py of every part (src/Game/assets/parts/) and prop (src/Game/assets/props/). It only runs inside Blender
(it needs bpy and bmesh). Units are metres, Z is up, and a model faces -Y. A model that carries pixel textures registers them in TEXTURES
(name to a painter that returns rows of RGB pixels, top row first) and in SMOOTH (if filtered smoothly) before it builds.
"""

from __future__ import annotations

import math
import os
from collections.abc import Callable

import bmesh
import bpy
from mathutils import Matrix, Vector

RAMPS = {
    "case": (0.78, 0.74, 0.62),
    "case_dark": (0.12, 0.12, 0.14),
    "bench": (0.55, 0.38, 0.22),
    "backdrop": (0.30, 0.40, 0.55),
    "ui": (1.0, 1.0, 1.0),
    "steel": (0.74, 0.76, 0.80),
    "steel_dark": (0.40, 0.42, 0.47),
    "red": (0.80, 0.10, 0.08),
    "pcb": (0.12, 0.42, 0.24),
    "glass": (0.04, 0.06, 0.05),
    "chip": (0.045, 0.045, 0.05),
    "gold": (0.86, 0.68, 0.20),
    "silk": (0.90, 0.90, 0.84),
    "led_green": (0.20, 0.85, 0.30),
    "cap_blue": (0.10, 0.17, 0.46),
    "scorch_edge": (0.22, 0.10, 0.06),
    "scorch_ring": (0.46, 0.25, 0.13),
    "scorch_char": (0.10, 0.05, 0.03),
    "scorch": (0.012, 0.008, 0.006),
    "soot_1": (0.060, 0.21, 0.09),
    "soot_2": (0.022, 0.067, 0.030),
    "soot_3": (0.006, 0.006, 0.006),
}




Pixel = tuple[float, float, float]

CABLE_JOINT_OVERLAP = 1.12  # each straight piece of the helix is this much longer than its span, so the bends show no gap

# The textures a model has painted: material name to the painter that draws it; the models fill this in before they build.
TEXTURES: dict[str, Callable[[], list[list[Pixel]]]] = {}

# Textures filtered smoothly instead of nearest-neighbour: fine lettering that is drawn much smaller than its texture.
SMOOTH: set[str] = set()


class Builder:
    """Collects boxes and cylinders into one bmesh, each with a material slot."""

    def __init__(self) -> None:
        self.bm = bmesh.new()
        self.bm.loops.layers.uv.verify()
        self.slots: list[str] = []
        self.flats: set[bmesh.types.BMFace] = set()  # flat polygons: their normals are set by hand, not worked out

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
        # calc_uvs: each face maps the whole texture (without it every UV is (0, 1) and a textured
        # part draws as one flat colour).
        geom = bmesh.ops.create_cube(self.bm, size=1.0, calc_uvs=True)
        verts = geom["verts"]
        for v in verts:
            v.co = Vector(
                (
                    centre[0] + v.co.x * size[0],
                    centre[1] + v.co.y * size[1],
                    centre[2] + v.co.z * size[2],
                )
            )
        self._orient_uvs(verts)
        self._paint(verts, ramp)
        self._drop_hidden(verts, hidden)

    def flat(self, points: list[tuple[float, float]], x: float, ramp: str) -> None:
        """A flat one-sided polygon facing +x at height `x`, its corners (y, z) in order round a simple outline. It has no
        thickness: two of them a fraction of a millimetre apart read as two flat steps, and no outline is drawn between them."""
        verts = [self.bm.verts.new((x, y, z)) for y, z in points]
        face = self.bm.faces.new(verts)
        face.normal_update()
        if face.normal.x < 0:
            face.normal_flip()
        self.flats.add(face)
        self._paint(verts, ramp)

    def _orient_uvs(self, verts: list[bmesh.types.BMVert]) -> None:
        """Map each face's texture upright, as a person standing outside the face sees it: u runs to
        their right and v up (the top of the image up on the sides, and towards +y on the top face).
        create_cube's own UVs turn each face a different way."""
        uv = self.bm.loops.layers.uv.verify()
        # per face normal axis and sign: which coordinate is u (with its sign), which is v
        axes = {
            (1, -1): (0, 1.0, 2),  # front (-y): u = +x, v = z
            (1, 1): (0, -1.0, 2),  # back (+y): u = -x, v = z
            (0, 1): (1, 1.0, 2),  # right (+x): u = +y, v = z
            (0, -1): (1, -1.0, 2),  # left (-x): u = -y, v = z
            (2, 1): (0, 1.0, 1),  # top (+z): u = +x, v = y
            (2, -1): (0, 1.0, 1),  # bottom (-z): nobody sees it
        }
        for f in {f for v in verts for f in v.link_faces}:
            f.normal_update()
            axis = max(range(3), key=lambda a: abs(f.normal[a]))
            sign = 1 if f.normal[axis] > 0 else -1
            ua, usign, va = axes[(axis, sign)]
            us = [usign * loop.vert.co[ua] for loop in f.loops]
            vs = [loop.vert.co[va] for loop in f.loops]
            for loop, u, v in zip(f.loops, us, vs):
                loop[uv].uv = (
                    (u - min(us)) / max(max(us) - min(us), 1e-9),
                    (v - min(vs)) / max(max(vs) - min(vs), 1e-9),
                )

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

    def wall_with_hole(
        self,
        axis: str,
        xs: tuple[float, float],
        ys: tuple[float, float],
        zs: tuple[float, float],
        hole: list[tuple[float, float]],
        ramp: str,
    ) -> None:
        """A wall slab (a closed solid) across `axis` ("x": the hole's plane is y, z; "y": it is x, z) between xs[0] and xs[1],
        with a hole through it, the convex polygon `hole` (points in the two other coordinates, in that order, with the wall's centre of the hole inside it); `xs` is the wall's extent along the axis and `ys`, `zs` its extent in the other two (for a y wall, `ys` is its x extent). Its two big faces are cut into one polygon per edge of the hole, so no boolean is needed."""
        (y0, y1), (z0, z1) = ys, zs

        def place(a: float, u: float, v: float) -> tuple[float, float, float]:
            return (a, u, v) if axis == "x" else (u, a, v)

        def face(ring: list) -> None:
            # swapping x and y mirrors the solid, so a y wall's faces are wound the other way round
            made.append(self.bm.faces.new(ring if axis == "x" else list(reversed(ring))))

        tau = 2 * math.pi
        made: list = []
        cy = sum(p[0] for p in hole) / len(hole)
        cz = sum(p[1] for p in hole) / len(hole)
        points = sorted(hole, key=lambda p: math.atan2(p[1] - cz, p[0] - cy) % tau)
        segments = len(points)
        ray_angles = [math.atan2(p[1] - cz, p[0] - cy) % tau for p in points]

        def hit(angle: float) -> tuple[float, float]:
            dy, dz = math.cos(angle), math.sin(angle)
            ts = []
            if dy > 1e-12:
                ts.append((y1 - cy) / dy)
            if dy < -1e-12:
                ts.append((y0 - cy) / dy)
            if dz > 1e-12:
                ts.append((z1 - cz) / dz)
            if dz < -1e-12:
                ts.append((z0 - cz) / dz)
            t = min(ts)
            return (cy + dy * t, cz + dz * t)

        # The outer boundary, round from ray to ray with the rectangle's corners put in where they fall.
        outer: list[tuple[float, tuple[float, float], int | None]] = [(a, hit(a), i) for i, a in enumerate(ray_angles)]
        for yc in (y0, y1):
            for zc_ in (z0, z1):
                outer.append((math.atan2(zc_ - cz, yc - cy) % tau, (yc, zc_), None))
        outer.sort(key=lambda o: o[0])
        faces_of_side: list[tuple[list, list]] = []
        for x in xs:
            inner_v = [
                self.bm.verts.new(place(x, p[0], p[1])) for p in points
            ]
            outer_v = [self.bm.verts.new(place(x, o[1][0], o[1][1])) for o in outer]
            faces_of_side.append((inner_v, outer_v))
        for side, (inner_v, outer_v) in enumerate(faces_of_side):
            # One polygon per hole segment: the segment's two inner points, then the outer points between the two rays.
            ray_pos = [k for k, o in enumerate(outer) if o[2] is not None]
            for i in range(segments):
                j = (i + 1) % segments
                a, b = ray_pos[i], ray_pos[j]
                run = [outer_v[(a + n) % len(outer_v)] for n in range(((b - a) % len(outer_v)) + 1)]
                ring = [inner_v[i], inner_v[j], *reversed(run)]
                face(ring if side == 0 else list(reversed(ring)))
        (in0, out0), (in1, out1) = faces_of_side
        for i in range(segments):
            j = (i + 1) % segments
            made.append(self.bm.faces.new([in0[i], in0[j], in1[j], in1[i]]))
        for k in range(len(out0)):
            m = (k + 1) % len(out0)
            made.append(self.bm.faces.new([out0[k], out0[m], out1[m], out1[k]]))
        verts = [v for side in faces_of_side for part in side for v in part]
        self._paint(verts, ramp)

    def prism_y(
        self,
        outline: list[tuple[float, float]],
        y0: float,
        y1: float,
        ramp: str,
        inner: list[tuple[float, float]] | None = None,
    ) -> None:
        """A convex outline (x, z points) extruded along y from y0 to y1; with `inner` (a smaller outline, same point count) it is a
        ring, open through. Normals are put right when the part is finished."""
        n = len(outline)
        new = [[self.bm.verts.new((x, y, z)) for x, z in outline] for y in (y0, y1)]
        faces = []
        for i in range(n):
            j = (i + 1) % n
            faces.append(self.bm.faces.new([new[0][i], new[0][j], new[1][j], new[1][i]]))
        if inner is None:
            faces.append(self.bm.faces.new(new[0]))
            faces.append(self.bm.faces.new(new[1]))
        else:
            hole = [[self.bm.verts.new((x, y, z)) for x, z in inner] for y in (y0, y1)]
            for i in range(n):
                j = (i + 1) % n
                faces.append(self.bm.faces.new([hole[0][i], hole[0][j], hole[1][j], hole[1][i]]))
                for k in (0, 1):
                    faces.append(self.bm.faces.new([new[k][i], new[k][j], hole[k][j], hole[k][i]]))
        self._paint([v for ring in new for v in ring], ramp)
        if inner is not None:
            self._paint([v for ring in hole for v in ring], ramp)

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
            calc_uvs=True,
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

    def cylinder_x(
        self,
        centre: tuple[float, float, float],
        radius: float,
        depth: float,
        segments: int,
        ramp: str,
        hidden: tuple[str, ...] = (),
    ) -> None:
        """A cylinder whose axis runs along X (standing up off a board that lies in the y-z plane)."""
        geom = bmesh.ops.create_cone(
            self.bm,
            cap_ends=True,
            calc_uvs=True,
            segments=segments,
            radius1=radius,
            radius2=radius,
            depth=depth,
        )
        verts = geom["verts"]
        for v in verts:
            # create_cone has its axis on Z: turn it so the axis is X.
            v.co = Vector((centre[0] + v.co.z, centre[1] + v.co.y, centre[2] - v.co.x))
        self._paint(verts, ramp)
        self._drop_hidden(verts, hidden)

    def cylinder_between(
        self,
        start: tuple[float, float, float],
        end: tuple[float, float, float],
        radius: float,
        segments: int,
        ramp: str,
    ) -> None:
        """A cylinder from `start` to `end`, at any angle (a run of a curved cable)."""
        a, b = Vector(start), Vector(end)
        geom = bmesh.ops.create_cone(
            self.bm,
            cap_ends=True,
            calc_uvs=True,
            segments=segments,
            radius1=radius,
            radius2=radius,
            depth=(b - a).length * CABLE_JOINT_OVERLAP,
        )
        verts = geom["verts"]
        turn = Vector((0.0, 0.0, 1.0)).rotation_difference(b - a)
        middle = (a + b) / 2
        for v in verts:
            v.co = middle + turn @ v.co
        self._paint(verts, ramp)

    def cylinder_z(
        self,
        centre: tuple[float, float, float],
        radius: float,
        depth: float,
        segments: int,
        ramp: str,
        hidden: tuple[str, ...] = (),
    ) -> None:
        """A cylinder whose axis runs along Z (a disc lying on a top face, facing up)."""
        geom = bmesh.ops.create_cone(
            self.bm,
            cap_ends=True,
            calc_uvs=True,
            segments=segments,
            radius1=radius,
            radius2=radius,
            depth=depth,
        )
        verts = geom["verts"]
        for v in verts:
            v.co = Vector((centre[0] + v.co.x, centre[1] + v.co.y, centre[2] + v.co.z))
        self._paint(verts, ramp)
        self._drop_hidden(verts, hidden)

    def thread_y(
        self,
        y_top: float,
        length: float,
        core: float,
        major: float,
        pitch: float,
        ramp: str,
        steps_per_turn: int = 12,
    ) -> None:
        """A right-handed screw thread along -Y from `y_top`: a ridge that winds round the shank
        once per `pitch`, from radius `core` out to `major`. Its flanks and crest are drawn; the
        base lies inside the core and is left out. The ridge ends are left open (they are hidden
        in the head and at the tip, where the ridge runs out at the core's radius)."""
        turns = length / pitch
        count = int(turns * steps_per_turn)
        crest = pitch * 0.12
        base = pitch * 0.40
        # profile across the ridge: (radius, offset along y)
        profile = [(core, -base), (major, -crest), (major, crest), (core, base)]
        rings: list[list[bmesh.types.BMVert]] = []
        for i in range(count + 1):
            theta = 2 * math.pi * i / steps_per_turn
            # y falls from the head: the helix starts base/2 below the top so it stays inside
            y_c = y_top - base - pitch * theta / (2 * math.pi)
            ring = []
            for r, dy in profile:
                ring.append(
                    self.bm.verts.new(
                        Vector((r * math.sin(theta), y_c + dy, r * math.cos(theta)))
                    )
                )
            rings.append(ring)
        index = self._slot(ramp)
        for a, b in zip(rings, rings[1:]):
            for k in range(3):
                face = self.bm.faces.new((a[k], a[k + 1], b[k + 1], b[k]))
                face.material_index = index
                # point the face away from the axis
                face.normal_update()
                centre = face.calc_center_median()
                if face.normal.x * centre.x + face.normal.z * centre.z < 0:
                    face.normal_flip()

    def turn(self, matrix: Matrix) -> None:
        """Moves everything drawn so far by `matrix` (a rotation and a shift), before the mesh is finished: a part drawn in the frame it
        stands in, in its case, is turned into its own frame, the one its slot point gives it. The faces are made triangles first: a
        rectangle's two diagonals are equally good, and which one is picked must not depend on the rounding of the turn. The faces' directions are
        settled first, as `finish` does before it triangulates, so that a round cap is cut into the same triangles as in the frame it was drawn in."""
        bmesh.ops.recalc_face_normals(self.bm, faces=[f for f in self.bm.faces if f not in self.flats])
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces[:])
        bmesh.ops.transform(self.bm, matrix=matrix, verts=self.bm.verts)

    def _paint(self, verts: list[bmesh.types.BMVert], ramp: str) -> None:
        index = self._slot(ramp)
        faces = {f for v in verts for f in v.link_faces}
        for f in faces:
            f.material_index = index

    def finish(self, name: str, label: str | None = None) -> bpy.types.Object:
        bmesh.ops.recalc_face_normals(self.bm, faces=[f for f in self.bm.faces if f not in self.flats])
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces[:])
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for ramp in self.slots:
            mesh.materials.append(material(ramp))
        for poly in mesh.polygons:
            poly.use_smooth = False
        obj = bpy.data.objects.new(name, mesh)
        if label is not None:
            obj["label"] = label
        return obj



def _matte(bsdf: bpy.types.Node) -> None:
    """No specular at all. Even at full roughness a faint, broad highlight of the lights remains,
    and across a flat wall or bench it draws rings that the palette turns into hard bands."""
    bsdf.inputs["Specular IOR Level"].default_value = 0.0  # type: ignore[attr-defined]


def textured_material(name: str) -> bpy.types.Material:
    """A material whose base colour is a painted pixel image, sampled nearest-neighbour unless it is in SMOOTH."""
    pixels = TEXTURES[name]()
    h, w = len(pixels), len(pixels[0])
    image = bpy.data.images.new(name, w, h, alpha=False)
    flat: list[float] = []
    # The painters draw top row first; Blender's image rows run from the bottom up.
    for row in reversed(pixels):
        for r, g, b in row:
            flat.extend((r, g, b, 1.0))
    image.pixels = flat
    image.pack()
    mat = bpy.data.materials.new(name)
    if mat.node_tree is None:  # Blender before 5 needs nodes switched on
        mat.use_nodes = True
    tree = mat.node_tree
    assert tree is not None
    bsdf = tree.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = 1.0  # type: ignore[attr-defined]
    _matte(bsdf)
    tex = tree.nodes.new("ShaderNodeTexImage")
    tex.image = image  # type: ignore[attr-defined]
    tex.interpolation = "Linear" if name in SMOOTH else "Closest"  # type: ignore[attr-defined]
    tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


def material(ramp: str) -> bpy.types.Material:
    mat = bpy.data.materials.get(ramp)
    if mat is None:
        if ramp in TEXTURES:
            return textured_material(ramp)
        mat = bpy.data.materials.new(ramp)
        r, g, b = RAMPS[ramp]
        mat.diffuse_color = (r, g, b, 1.0)  # type: ignore[assignment]
        # The glTF export reads the Principled BSDF, not the viewport colour: set the colour there,
        # and keep it matte (no shiny highlight) for the retro look.
        if mat.node_tree is None:  # Blender before 5 needs nodes switched on
            mat.use_nodes = True
        tree = mat.node_tree
        assert tree is not None
        bsdf = tree.nodes["Principled BSDF"]
        bsdf.inputs["Base Color"].default_value = (r, g, b, 1.0)  # type: ignore[attr-defined]
        bsdf.inputs["Roughness"].default_value = 1.0  # type: ignore[attr-defined]
        _matte(bsdf)
    return mat




# The IEC 60320 C14 mains inlet, an AT-standard size every model that draws one shares (the power supply's inlet, the case's hole, the cable's plugs).
INLET_SIZE = (0.034, 0.024)  # the shroud's outer width and height
INLET_CHAMFER = 0.006  # the two lower corners cut off
INLET_WALL = 0.0025  # the shroud's wall


def c14_outline(
    cx: float, cz: float, width: float, height: float, chamfer: float
) -> list[tuple[float, float]]:
    """The IEC 60320 C14 outline (x, z points): a rectangle with its two lower corners cut off, centred at (cx, cz)."""
    w, h = width / 2, height / 2
    return [
        (cx - w, cz + h),
        (cx + w, cz + h),
        (cx + w, cz - h + chamfer),
        (cx + w - chamfer, cz - h),
        (cx - w + chamfer, cz - h),
        (cx - w, cz - h + chamfer),
    ]


def add_empty(
    name: str,
    location: tuple[float, float, float],
    parent: bpy.types.Object,
    rotation: tuple[float, float, float] = (0.0, 0.0, 0.0),
) -> bpy.types.Object:
    """A named point (an empty) at `location` in its parent's frame, turned by `rotation` (Euler angles in radians). The game finds it by its name."""
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_type = "PLAIN_AXES"
    empty.parent = parent
    empty.location = location
    empty.rotation_euler = rotation
    return empty


def add_screw_point(
    name: str,
    location: tuple[float, float, float],
    outward: tuple[float, float, float],
    frame: Matrix,
    parent: bpy.types.Object,
) -> bpy.types.Object:
    """A screw's point (an empty) at `location`, the screw backing out along `outward` (both drawn in the frame the part was drawn in); `frame` is the matrix that took that drawing
    into the part's own frame, so the point stands where the drawn screw was. The empty's +Y axis points the way the screw backs out, as the game's screw model expects."""
    away = frame.to_3x3() @ Vector(outward)
    rotation = Vector((0.0, 1.0, 0.0)).rotation_difference(away).to_euler()
    return add_empty(name, tuple(frame @ Vector(location)), parent, (rotation.x, rotation.y, rotation.z))


def export_glb(root: bpy.types.Object, path: str) -> None:
    """Writes `root` and its children as one .glb for Godot, with the options every model of the game is exported with (extras on, modifiers applied).
    Godot's importer turns Blender's Z-up into its own Y-up. The object is put in a scene first if it is in none."""
    scene = bpy.context.scene
    assert scene is not None
    if root.name not in scene.objects:
        models = bpy.data.collections.new("models")
        scene.collection.children.link(models)
        models.objects.link(root)
        for child in root.children_recursive:  # a named point drawn as the root's child comes with it
            models.objects.link(child)
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for child in root.children_recursive:
        child.select_set(True)
    bpy.ops.export_scene.gltf(
        filepath=path,
        export_format="GLB",
        use_selection=True,
        export_apply=True,
        export_extras=True,
    )


def reset_scene() -> None:
    """Empties the scene before a build.py draws its model. `make blend` sets PCSHOP_KEEP_SCENE to draw every model into one scene instead."""
    if not os.environ.get("PCSHOP_KEEP_SCENE"):
        bpy.ops.wm.read_factory_settings(use_empty=True)
