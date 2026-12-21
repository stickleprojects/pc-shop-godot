"""The case at-desktop: a generic late-1980s desktop AT case drawn from outside, and its cover, our own drawing with no brand.

Usage: blender -b --factory-startup --python build.py -- OUT_DIR       writes OUT_DIR/model.glb (the case) and OUT_DIR/cover.glb (its cover)

The model's origin is the middle of the case's footprint on the bench top, Z up, facing -Y. The slot points are children of the case, each where
the fitted part's origin goes and turned so that its up axis points the way the part comes out (docs/model-data.md, "Which way a slot faces"):
`slot.motherboard` and `slot.power_supply` up, and the drive bays `slot.bay_525_upper`, `slot.bay_525_lower` and `slot.bay_35` out of the
front. The screw points `screw.M3.01` to `screw.M3.05` are not slots. The cover is a model of its own with `cover.travel`, put on the case by the
game from this folder. The motherboard, power supply, fan, hard disk and floppy drive are parts of their own, and the bench props are drawn by
the build.py of each folder under assets/props.

This file only runs inside Blender.
"""

from __future__ import annotations

import math
import os
import sys

import bpy

# the repository's tools/: tools/build_parts.sh says where it is, and a file run by hand finds it above its own folder
sys.path.insert(0, os.environ.get("PCSHOP_TOOLS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), *[os.pardir] * 7, "tools"))

from models.shared import INLET_CHAMFER, INLET_SIZE, TEXTURES, Builder, Pixel, add_empty, c14_outline, export_glb, reset_scene  # noqa: E402

# The case's own numbers, in metres: Z is up and the case faces -Y.
FOOT = 0.012
BASE_TOP = FOOT + 0.025  # the top of the base, where the cover's sides stand
COVER_TOP = BASE_TOP + 0.125
PANEL_IN, PANEL_OUT = 0.2025, 0.2075  # the back panel's inner and outer faces (y)
LIP_Z = 0.142  # the lip covers the back edge above this height
SCREW_Z = 0.152
SCREW_XS = (-0.24, -0.12, 0.0, 0.12, 0.24)
VIEW_CLOSED = [0.0, 60.0, 22.0, 1.60, 0.62]
MOTHERBOARD_THICK = 0.004
MOTHERBOARD_TOP = BASE_TOP + MOTHERBOARD_THICK
MOTHERBOARD_Y = 0.02  # the plate's centre front to back; it ends short of the back panel's inner face
LED_SIZE = (0.014, 0.004, 0.010)  # a case LED: 14 mm wide and 10 mm high (it was 8 by 5), so it reads at 640x480
LED_POWER_X = -0.115  # clear of the vents' edge (-0.1525) and 7 mm clear of the other LED
LED_DISK_X = -0.094  # clear of the key lock's edge (-0.044)
BADGE_X, BADGE_Z = -0.1085, 0.135  # the badge's centre on the front, clear of the vents and the floppy slot
PSU_FRONT_Y = 0.062
PSU_LIFT = 0.0225  # the supply stands this far above the board's plate, on its standoffs: over the board's tallest part (the keyboard connector, 0.023 m), so the machine check finds no run-in
PSU_CENTRE = (0.165, (PSU_FRONT_Y + PANEL_IN) / 2, MOTHERBOARD_TOP + PSU_LIFT + 0.0425)
COVER_WALL = 0.006  # the cover's wall and top thickness
COVER_INNER_X = 0.265 - COVER_WALL  # the right wall's inner face, 8 mm outside the power supply's side face (x = 0.251), so the fan stands clear of it
FAN_HOLE_RADIUS = 0.030  # the round opening in that wall, a little smaller than the fan so the wall's edge frames it
FAN_HOLE_SEGMENTS = 16
INLET_X = 0.105  # the inlet's centre on the power supply's back (x); its height (z) is the power supply's centre height
HOLE_MARGIN = 0.003  # the hole's outline stands this far outside the shroud's, all round
BAY_525_UPPER = (0.13, -0.10, 0.125)  # front right behind the bays, high so the disk shows over the bezel
BAY_525_UPPER_TURN = (math.radians(90), 0.0, 0.0)
BAY_525_LOWER = (0.13, -0.10, 0.065)  # under the upper bay, a bay cover's height (0.06) lower
BAY_35 = (-0.02, -0.147, 0.125)  # the 3.5-inch bay, front left: the floppy drive's body (0.145 m deep) ends 0.0005 m behind the front face (y = -0.22) and its bezel stands out of it
MOTHERBOARD_CENTRE = (0.0, MOTHERBOARD_Y, BASE_TOP + MOTHERBOARD_THICK / 2)
HAND_VIEW = [0.0, 0.0, 0.0]  # hand.view: the Godot-space turn in degrees the case comes up with in the hand view (as it stands on the bench; change 0036)
COVER_TRAVEL = 0.42  # how far the cover slides back along its rails to come off (metres)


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


# A 3x5 pixel font for the badge: only the glyphs it needs ("#" is ink).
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


def circle_points(u: float, v: float, radius: float, segments: int) -> list[tuple[float, float]]:
    """Points round a circle centred at (u, v), half a step round from the axis."""
    return [
        (u + radius * math.cos(2 * math.pi * (i + 0.5) / segments), v + radius * math.sin(2 * math.pi * (i + 0.5) / segments))
        for i in range(segments)
    ]


def inlet_outline(grow: float) -> list[tuple[float, float]]:
    """The shroud's outline grown (or shrunk, when negative) by `grow` on each side, at the inlet's place."""
    return c14_outline(INLET_X, PSU_CENTRE[2], INLET_SIZE[0] + 2 * grow, INLET_SIZE[1] + 2 * grow, INLET_CHAMFER + 0.4 * grow)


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
    # The motherboard is a part of its own (assets/parts/base/motherboard/mb386), put in the point slot.motherboard.
    obj = b.finish("case_at_desktop")
    # The camera limits for the closed case: eye minimum, maximum and start in degrees, then the
    # zoom-out and zoom-in distances in metres (docs/model-data.md).
    obj["view.closed"] = VIEW_CLOSED

    parts: list[bpy.types.Object] = []

    # Two blank 5.25 inch bay covers on the right of the front: flat plates in a dark
    # surround, with no slot, because nothing is behind them to take a disk (0017).
    for name, z in (("bay_525_upper", zc + 0.03), ("bay_525_lower", zc - 0.03)):
        p = Builder()
        p.box((0.13, -0.2225, z), (0.150, 0.006, 0.048), "case_dark", ("+y",))
        p.box((0.13, -0.2255, z), (0.138, 0.006, 0.036), "case", ("+y",))
        parts.append(p.finish(name, "Blank 5.25-inch cover"))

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

    # Back: the power supply's vents and rating sticker; keyboard socket; slot covers and the
    # card bracket connectors on them. The fan is the power supply's own, on its side (#98).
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

    # The 386 AT badge on the front, between the vents and the floppy slot: our own lettering.
    p = Builder()
    p.box((BADGE_X, -0.2225, BADGE_Z), (0.070, 0.003, 0.022), "tex_badge", ("+y",))
    parts.append(p.finish("badge_386", "386 AT badge"))
    return obj, parts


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


def main(out_dir: str) -> None:
    reset_scene()
    os.makedirs(out_dir, exist_ok=True)
    TEXTURES.update({
        "tex_vents": paint_vents,
        "tex_slot_ribs": paint_slot_ribs,
        "tex_cover_ribs": paint_cover_ribs,
        "tex_sticker": paint_sticker,
        "tex_badge": paint_badge,
    })
    case, parts = build_case()
    cover = build_cover()
    for part in parts:
        part.parent = case
    # Where the motherboard's origin goes: the middle of its plate. Its up axis is the case's (up), so it is not turned.
    add_empty("slot.motherboard", MOTHERBOARD_CENTRE, case)
    # The two other drive bays: a 5.25-inch one under the disk's, empty, and the 3.5-inch one beside it, where the floppy drive goes (its bezel is the front of the bay, so the case draws no cover there), each facing out of the front like the upper bay.
    add_empty("slot.bay_525_lower", BAY_525_LOWER, case, BAY_525_UPPER_TURN)
    add_empty("slot.bay_35", BAY_35, case, BAY_525_UPPER_TURN)
    # Where the hard disk's origin goes, and which way it comes out (up for the point is out of the front).
    add_empty("slot.bay_525_upper", BAY_525_UPPER, case, BAY_525_UPPER_TURN)
    # Where the power supply's origin goes: its middle. Its up axis is the case's (up), so it is not turned.
    add_empty("slot.power_supply", PSU_CENTRE, case)
    case["hand.view"] = HAND_VIEW
    # The cover's screws: one point per screw on the lip's outer face (the screw model's origin goes there). The game finds them by these names, `screw.M3.<nn>`.
    for n, x in enumerate(SCREW_XS, start=1):
        add_empty(f"screw.M3.{n:02d}", (x, PANEL_OUT, SCREW_Z), case)
    export_glb(case, os.path.join(out_dir, "model.glb"))
    export_glb(cover, os.path.join(out_dir, "cover.glb"))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if len(args) != 1:
        sys.exit("usage: blender -b --factory-startup --python build.py -- OUT_DIR")
    main(args[0])
