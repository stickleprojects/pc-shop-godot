"""Build assets/models/models.blend from code. Run it inside Blender: it is the source of the models.

Usage: blender -b --factory-startup --python tools/make_models_blend.py -- OUT.blend

The models are original: a generic late-1980s desktop AT case and a plain workbench, made of
boxes and cylinders. Small pixel textures (vents, slot-cover ribs, the screw head's cross, the cover's
stamped ribs and the power supply's rating sticker, our own generic design with no brand) are painted
here as images and packed into the .glb files. Units are metres, Z is up, and the case
faces -Y. The bench top is at z = 0, so the case stands on it with its feet at z = 0.
Materials are named after the colour ramps (case, case_dark, bench, backdrop, ui) that colour them,
or after the texture they carry (TEXTURES). The data the game reads (labels, cover.travel, view.closed,
the named points) is described in docs/model-data.md.

This file only runs inside Blender. It came from the frozen DOS version of the game (pc-shop-dos,
13 Dec 2026): the chassis, the cover, the M3 screw and the named screw points screw.M3.01-05.
"""

from __future__ import annotations

import math
import random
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
    "steel": (0.74, 0.76, 0.80),
    "steel_dark": (0.40, 0.42, 0.47),
    "red": (0.80, 0.10, 0.08),
    "pcb": (0.12, 0.42, 0.24),
    "glass": (0.04, 0.06, 0.05),
    "chip": (0.045, 0.045, 0.05),
    "gold": (0.86, 0.68, 0.20),
    "silk": (0.90, 0.90, 0.84),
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


def _canvas(w: int, h: int, fill: Pixel) -> list[list[Pixel]]:
    return [[fill for _ in range(w)] for _ in range(h)]


def paint_vents() -> list[list[Pixel]]:
    """Vertical slots on a light plate: a row of dark slots with light bars between."""
    img = _canvas(32, 32, (0.70, 0.66, 0.55))
    for y in range(4, 28):
        for x in range(2, 30):
            if x % 3 != 0:
                img[y][x] = (0.08, 0.08, 0.10)
    return img


def paint_slot_ribs() -> list[list[Pixel]]:
    """Horizontal ribs stamped into a slot cover."""
    img = _canvas(16, 32, (0.10, 0.10, 0.12))
    for y in range(32):
        if y % 4 < 2:
            for x in range(16):
                img[y][x] = (0.30, 0.30, 0.34)
    return img


def paint_screw_head() -> list[list[Pixel]]:
    """A pale head with a dark cross slot."""
    img = _canvas(16, 16, (0.92, 0.92, 0.92))
    for i in range(3, 13):
        for t in (7, 8):
            img[i][t] = (0.12, 0.12, 0.14)
            img[t][i] = (0.12, 0.12, 0.14)
    return img


def paint_cover_ribs() -> list[list[Pixel]]:
    """Shallow stamped ribs along the cover's top."""
    img = _canvas(32, 32, (0.78, 0.74, 0.62))
    for x in range(32):
        if x % 8 == 0:
            for y in range(32):
                img[y][x] = (0.58, 0.55, 0.46)
    return img


def paint_sticker() -> list[list[Pixel]]:
    """A rating sticker: a pale label with a dark border, two heading bars and rows of 'text'."""
    w, h = 32, 24
    img = _canvas(w, h, (0.92, 0.90, 0.80))
    ink = (0.10, 0.10, 0.14)
    for x in range(w):
        img[0][x] = img[h - 1][x] = ink
    for y in range(h):
        img[y][0] = img[y][w - 1] = ink
    for x in range(3, 20):
        img[3][x] = img[4][x] = (0.75, 0.15, 0.12)
    for row, y in enumerate(range(8, 21, 3)):
        for x in range(3, 29 - (row % 3) * 4):
            img[y][x] = ink
    return img


# A 3x5 pixel font shared by the badge and the card sticker: only the glyphs they need ("#" is ink).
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


def paint_badge() -> list[list[Pixel]]:
    """The "386 AT" badge: pale pixel letters on a dark plate with a thin pale border. Our own
    lettering and layout, with no brand mark."""
    text = "386 AT"
    w, h = len(text) * 4 + 3, 9
    plate, ink = (0.10, 0.10, 0.13), (0.88, 0.86, 0.74)
    img = _canvas(w, h, plate)
    for x in range(w):
        img[0][x] = img[h - 1][x] = ink
    for y in range(h):
        img[y][0] = img[y][w - 1] = ink
    for i, ch in enumerate(text):
        for row, bits in enumerate(BADGE_GLYPHS[ch]):
            for col, bit in enumerate(bits):
                if bit == "#":
                    img[2 + row][2 + i * 4 + col] = ink
    return img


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
TEXTURES = {
    "tex_vents": paint_vents,
    "tex_slot_ribs": paint_slot_ribs,
    "tex_screw_head": paint_screw_head,
    "tex_cover_ribs": paint_cover_ribs,
    "tex_sticker": paint_sticker,
    "tex_badge": paint_badge,
    "tex_card_sticker": paint_card_sticker,
    "tex_parts_label": paint_parts_label,
}

# Textures filtered smoothly instead of nearest-neighbour: fine lettering that is drawn much smaller than its texture.
SMOOTH = {"tex_parts_label"}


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

# The motherboard and its one ISA slot (inside the case, seen with the cover off). The slot's top is the
# named point slot.isa.1, where the VGA card's origin (the middle of its board's lower edge) goes.
MOTHERBOARD_THICK = 0.004
MOTHERBOARD_TOP = BASE_TOP + MOTHERBOARD_THICK
MOTHERBOARD_Y = 0.02  # the plate's centre front to back; it ends short of the back panel's inner face
MOTHERBOARD_DEPTH = 0.36
ISA_X = -0.018  # the slot's x: the card's board stands here, and its bracket reaches to the slot cover at x = 0
ISA_Y = 0.095  # the slot's centre along y
ISA_LENGTH = 0.19
ISA_WIDTH = 0.010  # wide enough to read as a socket beside the board's 1.6 mm edge
ISA_HEIGHT = 0.008
ISA_TOP = MOTHERBOARD_TOP + ISA_HEIGHT
CARD_SEAT = 0.004  # how far the card's lower edge stands down inside the slot: it is seated, not resting on top
CARD_ORIGIN_Z = ISA_TOP - CARD_SEAT  # the named point slot.isa.1: where the card's origin goes
MONITOR_X, MONITOR_Y = -0.10, 0.57  # place.monitor: the foot's middle on the bench top, behind the case and a little to its left (far enough in that the ticket panel does not cover the screen's left edge, and with it the POST prompt, at the start view)
LED_SIZE = (0.014, 0.004, 0.010)  # a case LED: 14 mm wide and 10 mm high (it was 8 by 5), so it reads at 640x480
LED_POWER_X = -0.115  # clear of the vents' edge (-0.1525) and 7 mm clear of the other LED
LED_DISK_X = -0.094  # clear of the key lock's edge (-0.044)
MONITOR_LIGHT = ((0.13, -0.061, 0.075), (0.016, 0.002, 0.010))  # the monitor's lamp: centre and size, before MONITOR_SCALE
MONITOR_SCALE = 1.45  # the monitor's size: a big tube, so its POST text is legible at the game's frame size from the start view
MONITOR_YAW = math.radians(13)  # turned a little to the right, to face the eye (which is in front of the case's axis)
LOOSE_CARD_X, LOOSE_CARD_Y = 0.62, -0.22  # place.loose_card: where the card's origin lies, flat
# The parts box (0008): an open box on the bench that takes the parts taken off the machine. Its origin is the
# middle of its floor's underside, on the bench top; it is long front to back (y), like a card lying flat.
BOX_WIDTH, BOX_LENGTH, BOX_HEIGHT = 0.17, 0.27, 0.06  # outside, along x, y, z
BOX_WALL = 0.008
BOX_FLOOR = 0.006
BOX_RIM = 0.004  # the lighter strip along the top of the walls
LABEL_SIZE = (0.150, 0.002, 0.048)  # the PARTS plate on the box's front: width, thickness (it stands this proud of the wall), height
LABEL_Z = 0.028  # its centre height: between the floor line and the rim
PARTS_BOX_X, PARTS_BOX_Y = 0.775, 0.15  # place.parts_box: right of and behind the rest card, clear of the cover's sweep (0.68 m from the axis), and wholly in frame at the whole-bench zoom (moved back from (0.79, -0.06), whose right edge was 34 px out of the frame)
BADGE_X, BADGE_Z = -0.1085, 0.135  # the badge's centre on the front, clear of the vents and the floppy slot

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


# The power supply and the hard disk (0017), seen with the cover off. Both stand right of x = 0.06, clear of the card and
# its bracket (x up to 0.02), and under the cover's inner top (0.156); both are look-only dressing.
PSU_FRONT_Y = 0.062
PSU_CENTRE = (0.165, (PSU_FRONT_Y + PANEL_IN) / 2, MOTHERBOARD_TOP + 0.0425)  # a metal box at the back right, snug against the panel
PSU_SIZE = (0.172, PANEL_IN - PSU_FRONT_Y, 0.085)  # so its back face is exactly on the panel's inner face
PSU_FAN_RADIUS = 0.034
PSU_SIDE_X = PSU_CENTRE[0] + PSU_SIZE[0] / 2  # the power supply's side face that looks at the cover's right wall (+x)
COVER_WALL = 0.006  # the cover's wall and top thickness
COVER_INNER_X = 0.265 - COVER_WALL  # the right wall's inner face, 8 mm outside the power supply's side face (x = 0.251), so the fan stands clear of it
FAN_HOLE_RADIUS = 0.030  # the round opening in that wall, a little smaller than the fan so the wall's edge frames it
FAN_HOLE_SEGMENTS = 16
# The mains cable (0017, Kieron, 16 Dec 2026): the power supply's back face sits against the back panel and carries an IEC 60320 C14
# inlet (our own simple drawing: a shroud with the two chamfered corners on its lower long side, and three male pins); the panel has a hole
# of that outline, a little larger, opposite it, so the empty inlet shows from behind. The mains cable is a separate prop (power_cable.glb)
# lying loose on the bench: a C13 plug at one end, a UK-style three-pin plug (BS 1363 shape) at the other. Nothing is plugged in, so the case
# can turn with the cable staying where it is.
INLET_X = 0.105  # the inlet's centre on the power supply's back (x); its height (z) is the power supply's centre height
INLET_SIZE = (0.034, 0.024)  # the shroud's outer width and height
INLET_CHAMFER = 0.006  # the two lower corners cut off
INLET_WALL = 0.0025  # the shroud's wall
HOLE_MARGIN = 0.003  # the hole's outline stands this far outside the shroud's, all round
SHROUD_OUT = 0.004  # how far the shroud stands out from the panel's outer face
PIN_SIZE = (0.004, 0.006, 0.004)  # a male pin's width (x), length (y) and height (z)
PIN_POSITIONS = ((-0.008, 0.004), (0.008, 0.004), (0.0, -0.005))  # pins' centres from the inlet's centre (x, z): the triangle of the C14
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
CABLE_JOINT_OVERLAP = 1.12  # each straight piece of the helix is this much longer than its span, so the bends show no gap
MAINS_PLUG_SIZE = (0.050, 0.036, 0.050)  # the three-pin plug's body (x, y, z); it stands on the bench, pins towards +y, cable entering at -y
MAINS_PIN_LENGTH = 0.017
MAINS_PINS = (  # a pin's centre (x, z from the body's centre) and size (x, z): the earth pin above, line and neutral below
    ((0.0, 0.014), (0.004, 0.007)),
    ((-0.0095, -0.008), (0.006, 0.004)),
    ((0.0095, -0.008), (0.006, 0.004)),
)
CABLE_PLACE = (-0.42, -0.26)  # place.power_cable: the C13 plug's end, on the bench to the left of the case, outside the case's turning circle (0.34 m) and inside the bench's front edge (y = -0.40), and in view at the start; the cable runs back from it along +y, its coil to the right of it
CAGE_X, CAGE_WIDTH = 0.13, 0.150  # the disk's cage is a 5.25-inch one: as wide as the bay covers on the front (0017, Kieron, 16 Dec 2026), on the same x
DISK_CENTRE = (CAGE_X, -0.10, 0.125)  # a 3.5-inch disk held in the cage, front right behind the bays, high so it shows over the bezel
DISK_SIZE = (0.100, 0.146, 0.034)
DISK_BOTTOM = DISK_CENTRE[2] - DISK_SIZE[2] / 2
BRACKET_RAIL = 0.008  # the cage's two side plates, at the bay's left and right edges, from the motherboard up to the disk's underside
CAGE_LIP, CAGE_LIP_THICK = 0.014, 0.003  # the lip folded in along each side plate's top edge
CAGE_RAIL_FRACTION, CAGE_RAIL_HEIGHT = 0.8, 0.012  # the side rail between plate and disk: its length as a fraction of the disk's, and its height
CAGE_SCREWS, CAGE_SCREW_PITCH, CAGE_SCREW_RADIUS, CAGE_SCREW_HEIGHT = 3, 0.040, 0.0045, 0.003  # screw heads on each plate's outer face: how many, their spacing, size
CAGE_SHELF = 0.003  # the plate across the cage under the disk that carries it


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


def build_case() -> tuple[bpy.types.Object, list[bpy.types.Object]]:
    """The chassis and its labelled parts, drawn from outside only. The base mesh (bezel, back
    panel, base, feet) carries no label; every hoverable part is its own child mesh with a `label`
    (the name the game shows). The cover (build_cover) and the screws (build_screw) are their own
    models.

    The inside (floor, inner walls, drive cage) is left out for now. What is there is closed
    wherever the cover can come off and the eye can look in: the base's top, the back panel's top
    and inner face and the bezel's back are drawn (playtest, 14 Dec 2026: with them left out the
    base was hollow, and you saw the feet and the bench through it as black insets). Only faces
    that rest on another part or the bench are left out."""
    b = Builder()
    foot = FOOT
    b.box((0, 0, foot + 0.0125), (0.50, 0.40, 0.025), "case_dark", ("-z",))
    b.box((0, -0.2125, foot + 0.025 + 0.0625), (0.53, 0.015, 0.125), "case")
    # Back panel, up to the cover's lip.
    # It has a small round hole opposite the power supply's inlet, for the mains cable (0017).
    b.wall_with_hole(
        "y",
        (PANEL_IN, PANEL_OUT),
        (-0.265, 0.265),
        (BASE_TOP, LIP_Z),
        inlet_outline(HOLE_MARGIN),
        "case",
    )
    # Feet.
    for x in (-0.22, 0.22):
        for y in (-0.15, 0.15):
            b.box((x, y, foot / 2), (0.05, 0.035, foot), "case_dark", ("+z", "-z"))
    # The mains socket and switch on the back belong to the panel (no label).
    yb = PANEL_OUT
    zc = foot + 0.025 + 0.0625
    b.box((0.17, yb + 0.003, zc - 0.03), (0.02, 0.006, 0.014), "case_dark", ("-y",))
    # The motherboard: a plain plate on the base, seen once the cover is off. Its one ISA slot is its own
    # labelled part (isa_slot, below).
    b.box((0, MOTHERBOARD_Y, BASE_TOP + MOTHERBOARD_THICK / 2), (0.44, MOTHERBOARD_DEPTH, MOTHERBOARD_THICK), "pcb", ("-z",))
    obj = b.finish("case_at_desktop")
    # The camera limits for the closed case: eye minimum, maximum and start in degrees, then the
    # zoom-out and zoom-in distances in metres (docs/model-data.md).
    obj["view.closed"] = VIEW_CLOSED

    parts: list[bpy.types.Object] = []

    # Two blank 5.25 inch bay covers on the right of the front, and a blank 3.5 inch one: flat plates in a dark
    # surround, with no slot, because nothing is behind them to take a disk (0017).
    for name, z in (("bay_525_upper", zc + 0.03), ("bay_525_lower", zc - 0.03)):
        p = Builder()
        p.box((0.13, -0.2225, z), (0.150, 0.006, 0.048), "case_dark", ("+y",))
        p.box((0.13, -0.2255, z), (0.138, 0.006, 0.036), "case", ("+y",))
        parts.append(p.finish(name, "Blank 5.25-inch cover"))
    p = Builder()
    p.box((-0.02, -0.2225, zc + 0.03), (0.095, 0.006, 0.030), "case_dark", ("+y",))
    p.box((-0.02, -0.2255, zc + 0.03), (0.085, 0.006, 0.022), "case", ("+y",))
    parts.append(p.finish("bay_35", "Blank 3.5-inch cover"))

    # The front panel's controls, on the lower front: LEDs, key lock, power switch, reset, turbo.
    zl = zc - 0.045
    # The two LEDs sit in the free space between the vents and the key lock, each LED_SIZE across with a
    # gap between them. The game lights the power LED and the monitor light itself (PowerLights), each with
    # a material of its own, so each is its own mesh; the ramp here is only what the part looks like unlit.
    for name, label, x, ramp in (
        ("power_led", "Power LED", LED_POWER_X, "ui"),
        ("hard_disk_led", "Hard disk LED", LED_DISK_X, "case_dark"),
    ):
        p = Builder()
        p.box((x, -0.2225, zl), LED_SIZE, ramp, ("+y",))
        parts.append(p.finish(name, label))
    p = Builder()
    p.cylinder_y((-0.035, -0.2235, zl), 0.009, 0.005, 12, "case_dark", ("+y",))
    parts.append(p.finish("key_lock", "Key lock"))
    # The power switch is a big red rocker (the player's first click): a dark surround, and a stepped
    # rocker whose upper half stands further out than its lower half.
    p = Builder()
    p.box((0.0, -0.2235, zl), (0.026, 0.007, 0.018), "case_dark", ("+y",))
    p.box((0.0, -0.2275, zl - 0.003), (0.020, 0.005, 0.008), "red", ("+y",))
    p.box((0.0, -0.2300, zl + 0.004), (0.020, 0.005, 0.008), "red", ("+y",))
    parts.append(p.finish("power_switch", "Power switch"))
    p = Builder()
    p.box((0.025, -0.2235, zl), (0.012, 0.007, 0.012), "case_dark", ("+y",))
    parts.append(p.finish("reset_button", "Reset button"))
    p = Builder()
    p.box((0.042, -0.2235, zl), (0.012, 0.007, 0.012), "case_dark", ("+y",))
    parts.append(p.finish("turbo_button", "Turbo button"))

    # Vents: a textured plate of slots on the front, left side.
    p = Builder()
    p.box((-0.2025, -0.2225, zc), (0.100, 0.004, 0.090), "tex_vents", ("+y",))
    parts.append(p.finish("front_vents", "Front vents"))

    # Back: power supply fan, vents and rating sticker; keyboard socket; slot covers and the
    # card bracket connectors on them.
    p = Builder()
    p.cylinder_y((0.17, yb + 0.002, zc + 0.02), 0.032, 0.004, 24, "case_dark", ("-y",))
    p.cylinder_y((0.17, yb + 0.005, zc + 0.02), 0.008, 0.004, 12, "case", ("-y",))
    parts.append(p.finish("psu_fan_grille", "Power supply fan"))
    p = Builder()
    p.box((0.233, yb + 0.002, zc + 0.01), (0.044, 0.004, 0.070), "tex_vents", ("-y",))
    parts.append(p.finish("psu_vents", "Power supply vents"))
    p = Builder()
    p.box((0.105, yb + 0.0015, zc + 0.02), (0.050, 0.003, 0.040), "tex_sticker", ("-y",))
    parts.append(p.finish("psu_sticker", "Rating sticker"))
    p = Builder()
    p.cylinder_y((-0.20, yb + 0.003, zc + 0.03), 0.009, 0.006, 12, "case_dark", ("-y",))
    parts.append(p.finish("keyboard_socket", "Keyboard socket"))
    p = Builder()
    for i in range(3):
        p.box(
            (-0.10 + i * 0.05, yb + 0.002, zc - 0.015),
            (0.040, 0.004, 0.080),
            "tex_slot_ribs",
            ("-y",),
        )
    parts.append(p.finish("slot_covers", "Expansion slot covers"))
    p = Builder()
    for i in range(2):
        p.box(
            (-0.10 + i * 0.05, yb + 0.007, zc - 0.015),
            (0.022, 0.006, 0.010),
            "case",
            ("-y",),
        )
    parts.append(p.finish("card_connectors", "Card bracket connectors"))

    # The one ISA slot on the motherboard, a long pale socket running front to back (the card stands in it). It is pale, not
    # dark, so that it shows against the board and in the card's shadow (Kieron, playtest 15 Dec: "no ISA slot is visible").
    p = Builder()
    p.box(
        (ISA_X, ISA_Y, MOTHERBOARD_TOP + ISA_HEIGHT / 2),
        (ISA_WIDTH, ISA_LENGTH, ISA_HEIGHT),
        "case",
        ("-z",),
    )
    parts.append(p.finish("isa_slot", "ISA slot"))

    # The 386 AT badge on the front, between the vents and the floppy slot: our own lettering.
    p = Builder()
    p.box((BADGE_X, -0.2225, BADGE_Z), (0.070, 0.003, 0.022), "tex_badge", ("+y",))
    parts.append(p.finish("badge_386", "386 AT badge"))
    return obj, parts


def circle_points(u: float, v: float, radius: float, segments: int) -> list[tuple[float, float]]:
    """Points round a circle centred at (u, v), half a step round from the axis."""
    return [
        (u + radius * math.cos(2 * math.pi * (i + 0.5) / segments), v + radius * math.sin(2 * math.pi * (i + 0.5) / segments))
        for i in range(segments)
    ]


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


def inlet_outline(grow: float) -> list[tuple[float, float]]:
    """The shroud's outline grown (or shrunk, when negative) by `grow` on each side, at the inlet's place."""
    return c14_outline(INLET_X, PSU_CENTRE[2], INLET_SIZE[0] + 2 * grow, INLET_SIZE[1] + 2 * grow, INLET_CHAMFER + 0.4 * grow)


def build_inside() -> tuple[bpy.types.Object, bpy.types.Object, bpy.types.Object]:
    """The power supply (a steel box at the back right), its fan (a child: grille, blades and hub on its right side face,
    still, seen through the hole in the cover's wall) and the hard disk on its plain bracket. They are drawn in the case's frame, so their origins
    sit at the case's origin and the parts are parented to the case by main()."""
    _, py, pz = PSU_CENTRE
    p = Builder()
    p.box(PSU_CENTRE, PSU_SIZE, "steel", ("-z", "+y"))
    # The C14 inlet on its back, through the panel's hole: the shroud (open at its outer end) and three male pins inside it.
    p.prism_y(inlet_outline(0.0), PANEL_IN, PANEL_OUT + SHROUD_OUT, "steel_dark", inner=inlet_outline(-INLET_WALL))
    for pin_x, pin_z in PIN_POSITIONS:
        p.box((INLET_X + pin_x, PANEL_IN + PIN_SIZE[1] / 2, PSU_CENTRE[2] + pin_z), PIN_SIZE, "gold", ("-y",))
    psu = p.finish("power_supply", "Power supply")
    f = Builder()
    fx = PSU_SIDE_X + 0.0015
    f.cylinder_x((fx, py, pz), PSU_FAN_RADIUS, 0.003, 24, "steel_dark", ("-x",))
    # two crossed blade bars and a hub, flat on the grille, all inside the cover's wall (COVER_INNER_X)
    f.box((fx + 0.002, py, pz), (0.002, 0.056, 0.012), "case_dark")
    f.box((fx + 0.002, py, pz), (0.002, 0.012, 0.056), "case_dark")
    f.cylinder_x((fx + 0.0035, py, pz), 0.009, 0.004, 12, "steel")
    fan = f.finish("power_supply_fan", "Power supply fan")
    d = Builder()
    dx, dy, dz = DISK_CENTRE
    d.box(DISK_CENTRE, DISK_SIZE, "steel", ("-z",))
    # the disk's label strip and its connector end, so the top reads as a drive and not a block
    d.box((dx, dy, dz + DISK_SIZE[2] / 2 + 0.0005), (0.070, 0.090, 0.001), "case_dark")
    d.box((dx, dy + DISK_SIZE[1] / 2 + 0.003, dz), (0.060, 0.006, 0.014), "gold", ("-y",))
    rail_h = DISK_BOTTOM - MOTHERBOARD_TOP
    d.box((CAGE_X, dy, DISK_BOTTOM - CAGE_SHELF / 2), (CAGE_WIDTH, DISK_SIZE[1], CAGE_SHELF), "steel_dark", ("-z",))
    plate_out = CAGE_WIDTH / 2 - CAGE_SCREW_HEIGHT  # the plates' outer face: the screw heads on it reach the cage's full width
    plate_x = plate_out - BRACKET_RAIL / 2
    for sx in (-1, 1):
        # a side plate from the motherboard to the top of the disk, with an inward lip along its top edge
        plate_h = rail_h + DISK_SIZE[2]
        d.box((CAGE_X + sx * plate_x, dy, MOTHERBOARD_TOP + plate_h / 2), (BRACKET_RAIL, DISK_SIZE[1], plate_h), "steel_dark", ("-z",))
        d.box((CAGE_X + sx * (plate_out - BRACKET_RAIL - CAGE_LIP / 2), dy, DISK_BOTTOM + DISK_SIZE[2] - CAGE_LIP_THICK / 2), (CAGE_LIP, DISK_SIZE[1], CAGE_LIP_THICK), "steel_dark")
        # the side rail: the strip that carries the smaller disk, between the plate and the disk's side
        rail_w = plate_out - BRACKET_RAIL - DISK_SIZE[0] / 2
        d.box((CAGE_X + sx * (DISK_SIZE[0] / 2 + rail_w / 2), dy, dz), (rail_w, DISK_SIZE[1] * CAGE_RAIL_FRACTION, CAGE_RAIL_HEIGHT), "steel")
        # screw heads: on the plate's outer face, and on the lip's top
        for k in range(CAGE_SCREWS):
            sy = dy + (k - (CAGE_SCREWS - 1) / 2) * CAGE_SCREW_PITCH
            d.cylinder_x((CAGE_X + sx * (plate_out + CAGE_SCREW_HEIGHT / 2), sy, dz), CAGE_SCREW_RADIUS, CAGE_SCREW_HEIGHT, 8, "steel")
            d.cylinder_z((CAGE_X + sx * (plate_out - BRACKET_RAIL - CAGE_LIP / 2), sy, DISK_BOTTOM + DISK_SIZE[2] + CAGE_SCREW_HEIGHT / 2), CAGE_SCREW_RADIUS, CAGE_SCREW_HEIGHT, 8, "steel")
    disk = d.finish("hard_disk", "Hard disk")
    return psu, fan, disk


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


def build_cover() -> bpy.types.Object:
    """The U-shaped cover: a top and two sides, and a lip over the back panel's top edge that the
    screws go through. Open at the front (the bezel), the bottom and the back. Like the chassis it
    has all its faces, since it is seen from inside once it is set aside (see build_case)."""
    b = Builder()
    wall = COVER_WALL
    length = PANEL_IN + 0.205  # from the bezel's back (y = -0.205) to the panel's inner face
    mid = (PANEL_IN - 0.205) / 2
    b.box(
        (0, mid, COVER_TOP - wall / 2),
        (0.53 - 2 * wall, length, wall),
        "tex_cover_ribs",
        ("-y", "+y", "+x", "-x"),
    )
    b.box(
        (-0.265 + wall / 2, mid, (BASE_TOP + COVER_TOP) / 2),
        (wall, length, COVER_TOP - BASE_TOP),
        "case",
        ("-y", "+y", "-z"),
    )
    # The right wall has a round opening in front of the power supply's fan, so the fan shows through it (0017).
    b.wall_with_hole(
        "x",
        (COVER_INNER_X, 0.265),
        (-0.205, PANEL_IN),
        (BASE_TOP, COVER_TOP),
        circle_points(PSU_CENTRE[1], PSU_CENTRE[2], FAN_HOLE_RADIUS, FAN_HOLE_SEGMENTS),
        "case",
    )
    # The lip over the back edge, with the screws on it.
    b.box(
        (0, (PANEL_IN + PANEL_OUT) / 2, (LIP_Z + COVER_TOP) / 2),
        (0.53, PANEL_OUT - PANEL_IN, COVER_TOP - LIP_Z),
        "case",
    )
    obj = b.finish("cover", "Cover")
    # How far the cover slides back along its rails (+Y here) to come off, in metres.
    obj["cover.travel"] = COVER_TRAVEL
    return obj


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


def add_empty(
    name: str,
    location: tuple[float, float, float],
    parent: bpy.types.Object,
    rotation: tuple[float, float, float] = (0.0, 0.0, 0.0),
) -> bpy.types.Object:
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_type = "PLAIN_AXES"
    empty.parent = parent
    empty.location = location
    empty.rotation_euler = rotation
    return empty


def main(out: str) -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    models = bpy.data.collections.new("models")
    scene = bpy.context.scene
    assert scene is not None
    scene.collection.children.link(models)
    zc = 0.012 + 0.025 + 0.0625
    case, parts = build_case()
    cover = build_cover()
    screw = build_screw()
    bench, backdrop = build_bench()
    card, card_screw, card_parts = build_vga_card()
    monitor, screen, monitor_light = build_monitor()
    parts_box, parts_box_floor, parts_box_label = build_parts_box()
    for obj in (case, cover, screw, bench, card, monitor, screen, monitor_light, card_screw, *card_parts):
        models.objects.link(obj)
    for part in parts:
        part.parent = case
        models.objects.link(part)
    psu, psu_fan, disk = build_inside()
    power_cable = build_power_cable()
    models.objects.link(power_cable)
    for part in (psu, disk):
        part.parent = case
        models.objects.link(part)
    psu_fan.parent = psu
    models.objects.link(psu_fan)
    backdrop.parent = bench
    models.objects.link(backdrop)
    models.objects.link(parts_box)
    models.objects.link(parts_box_floor)
    models.objects.link(parts_box_label)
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
    # Where the VGA card's origin goes: the slot's top less the seat (the card's lower edge stands in the slot).
    models.objects.link(add_empty("slot.isa.1", (ISA_X, ISA_Y, CARD_ORIGIN_Z), case))
    models.objects.link(add_empty("case_origin", (0.0, 0.0, 0.0), bench))
    # Where the cover's origin goes, and how it is turned, when it rests in the background.
    where, tilt = cover_background()
    models.objects.link(add_empty("place.cover_background", where, bench, tilt))
    # The monitor stands behind the case and a little to its left, clear of it at any yaw (the case's far corner is
    # 0.34 m from the axis) and on the side away from the cover's background place, where the eye at the start
    # view sees its whole screen above the case (so its POST text can be read); the empty's scale sizes it.
    monitor_place = add_empty("place.monitor", (MONITOR_X, MONITOR_Y, 0.0), bench, (0.0, 0.0, MONITOR_YAW))
    monitor_place.scale = (MONITOR_SCALE, MONITOR_SCALE, MONITOR_SCALE)
    models.objects.link(monitor_place)
    # A loose card lies flat on the bench at the front right, board down and chips and bracket flange up
    # (rotated a quarter turn about y), clear of the case at any yaw and of the cover's place at the back. It is
    # the bench's one rest place: a card taken out of the machine goes to the parts box (0008).
    models.objects.link(
        add_empty("place.loose_card", (LOOSE_CARD_X, LOOSE_CARD_Y, CARD_BOARD_THICK / 2), bench, (0.0, -math.pi / 2, 0.0))
    )
    # The parts box stands on the bench to the right of the rest card, its long side front to back.
    models.objects.link(add_empty("place.power_cable", (CABLE_PLACE[0], CABLE_PLACE[1], 0.0), bench))
    models.objects.link(add_empty("place.parts_box", (PARTS_BOX_X, PARTS_BOX_Y, 0.0), bench))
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
