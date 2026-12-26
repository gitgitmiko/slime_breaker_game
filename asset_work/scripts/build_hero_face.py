"""Paints the face atlases of the witch (TEX_Hero_Eyes / _Mouth, 4 x 2 cells each) and of the townspeople (TEX_Npc_*).

Usage: python3 build_hero_face.py <texture_dir>

Every cell shares the flat skin colour, so the head mesh shows an expression by offsetting the UVs of its eye or
mouth material (HeroFace.cs). The cell order here must match the enums in HeroFace.cs, and the rectangles must
match EYES_RECT / MOUTH_RECT in build_assets.py.
"""
import math
import os
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

CELL_EYES, CELL_MOUTH, SS = 512, 256, 3
EYES_RECT = (-0.17, 0.735, 0.34, 0.27)     # x0, z0, width, height on the head, metres before HEAD_SCALE
MOUTH_RECT = (-0.075, 0.71, 0.15, 0.105)

SKIN = (255, 217, 197)
LASH = (58, 30, 66)
BROW = (176, 112, 52)
BLUSH = (255, 150, 150)
LIP = (150, 62, 66)
IRIS = ((58, 28, 116), (122, 72, 206), (206, 118, 226), (255, 172, 220))
PUPIL = (44, 20, 84)
INSIDE = (128, 38, 52)
TONGUE = (245, 128, 136)

# lid: how far the upper lid covers the eye (0 open, 1 shut); brow: (lift, tilt) with positive tilt = worried
EYES = [
    ("open", dict(lid=0.0, brow=(0.0, 0.0))),
    ("half", dict(lid=0.5, brow=(-0.003, 0.0))),
    ("closed", dict(arc=-1, brow=(-0.004, 0.0))),
    ("happy", dict(arc=1, brow=(0.006, 0.12))),
    ("surprised", dict(lid=0.0, iris=0.74, wide=1.08, brow=(0.013, 0.1))),
    ("angry", dict(lid=0.2, slant=0.42, brow=(-0.010, -0.45))),
    ("sad", dict(lid=0.14, slant=-0.3, brow=(0.002, 0.42))),
    ("wink", dict(lid=0.0, brow=(0.004, 0.0), wink=True)),
]
MOUTHS = ["smile", "happy", "a", "i", "u", "e", "o", "sad"]


class Cell:
    """Draws in head metres on a supersampled canvas."""

    def __init__(self, rect, size):
        self.rect, self.size = rect, size * SS
        self.image = Image.new("RGB", (self.size, self.size), SKIN)

    def px(self, x, z):
        x0, z0, w, h = self.rect
        return ((x - x0) / w * self.size, (1.0 - (z - z0) / h) * self.size)

    def mask(self, points=None, ellipse=None):
        m = Image.new("L", (self.size, self.size), 0)
        draw = ImageDraw.Draw(m)
        if ellipse:
            cx, cz, rx, rz = ellipse
            draw.ellipse([*self.px(cx - rx, cz + rz), *self.px(cx + rx, cz - rz)], fill=255)
        else:
            draw.polygon([self.px(*p) for p in points], fill=255)
        return m

    def fill(self, mask, color):
        self.image.paste(color, (0, 0), mask)

    def stroke(self, points, width):
        """Mask of a tapered stroke; width(t) in metres."""
        m = Image.new("L", (self.size, self.size), 0)
        draw = ImageDraw.Draw(m)
        steps = 90
        for i in range(steps + 1):
            t = i / steps
            f = t * (len(points) - 1)
            k = min(len(points) - 2, int(f))
            x = points[k][0] + (points[k + 1][0] - points[k][0]) * (f - k)
            z = points[k][1] + (points[k + 1][1] - points[k][1]) * (f - k)
            r = width(t) / 2
            draw.ellipse([*self.px(x - r, z + r), *self.px(x + r, z - r)], fill=255)
        return m

    def done(self, size):
        return self.image.resize((size, size), Image.LANCZOS)


def iris_gradient(cell, cz, rz):
    stops = list(zip((0.0, 0.45, 0.78, 1.0), IRIS))
    strip = Image.new("RGB", (1, cell.size))
    top, bottom = cell.px(0, cz + rz)[1], cell.px(0, cz - rz)[1]
    for y in range(cell.size):
        t = min(1.0, max(0.0, (y - top) / (bottom - top)))
        for (a, ca), (b, cb) in zip(stops, stops[1:]):
            if t <= b:
                f = (t - a) / (b - a)
                strip.putpixel((0, y), tuple(round(p + (q - p) * f) for p, q in zip(ca, cb)))
                break
    return strip.resize((cell.size, cell.size))


def draw_eye(cell, side, lid=0.0, slant=0.0, arc=0, iris=1.0, wide=1.0, **_):
    """`side` -1 / +1; the outer corner points away from the nose."""
    cx, cz, rx, rz = 0.078 * side, 0.862, 0.042 * wide, 0.047 * wide
    if arc:
        # Shut eye: one thick lash line, curved down (blink) or up (happy).
        mid = cz - 0.012 if arc < 0 else cz - 0.008
        pts = [(cx + side * u * rx * 1.12, mid + arc * 0.016 * (1 - u * u)) for u in [k / 12 - 1 for k in range(25)]]
        cell.fill(cell.stroke(pts, lambda t: 0.004 + 0.0055 * math.sin(math.pi * min(1.0, 0.15 + 0.85 * t))), LASH)
        ox, oz = pts[-1]
        for dx, dz in ((0.013, 0.007), (0.012, 0.0)):
            cell.fill(cell.stroke([(ox - side * 0.003, oz + 0.001), (ox + side * dx, oz + dz)], lambda t: 0.006 * (1 - t) + 0.0012), LASH)
        return

    def top(u):
        """Upper lid height at u (-1 nose side, +1 outer side)."""
        full = cz + rz * math.sqrt(max(0.0, 1 - abs(u) ** 2.6))
        return min(full, cz + rz * (1 - 2 * lid) + slant * rz * u)

    us = [k / 30 - 1 for k in range(61)]
    outline = [(cx + side * u * rx, top(u)) for u in us]
    outline += [(cx + side * u * rx, cz - rz * 0.94 * math.sqrt(max(0.0, 1 - abs(u) ** 2.6))) for u in reversed(us)]
    white = cell.mask(outline)
    cell.fill(white, (255, 255, 255))
    ix, iz, irx, irz = cx - side * 0.0035, cz - 0.001, 0.0345 * iris, 0.0435 * iris

    def inside(mask):
        return ImageChops.multiply(mask, white)

    cell.fill(inside(cell.mask(ellipse=(ix, iz, irx, irz))), LASH)
    cell.image.paste(iris_gradient(cell, iz, irz), (0, 0), inside(cell.mask(ellipse=(ix, iz, irx * 0.92, irz * 0.94))))
    cell.fill(inside(cell.mask(ellipse=(ix, iz + irz * 0.08, irx * 0.44, irz * 0.48))), PUPIL)
    # Lid shadow over the top of the eye, then the highlights (same side on both eyes: one light source).
    shade = cell.mask([(x, z) for x, z in outline[:61]] + [(x, z - 0.011) for x, z in reversed(outline[:61])])
    cell.image.paste(ImageChops.multiply(cell.image, Image.new("RGB", cell.image.size, (206, 190, 226))), (0, 0), inside(shade))
    cell.fill(inside(cell.mask(ellipse=(ix - irx * 0.36, iz + irz * 0.42, irx * 0.34, irz * 0.27))), (255, 255, 255))
    cell.fill(inside(cell.mask(ellipse=(ix + irx * 0.40, iz - irz * 0.42, irx * 0.18, irz * 0.13))), (255, 255, 255))
    # Upper lash: thick, thicker outward, with two flicks; a short lower lash at the outer corner.
    lash = [(cx + side * u * rx * 1.03, top(u) + 0.001) for u in us[4:58]]
    cell.fill(cell.stroke(lash, lambda t: 0.0055 + 0.0070 * t), LASH)
    ox, oz = lash[-1]
    for dx, dz in ((0.013, 0.008), (0.011, -0.002)):
        cell.fill(cell.stroke([(ox - side * 0.003, oz + 0.002), (ox + side * dx, oz + dz)], lambda t: 0.008 * (1 - t) + 0.0012), LASH)
    low = [(cx + side * u * rx, cz - rz * 0.95 * math.sqrt(max(0.0, 1 - abs(u) ** 2.6))) for u in us[34:56]]
    cell.fill(cell.stroke(low, lambda t: 0.0012 + 0.0016 * t), LASH)


def draw_eyes(spec):
    cell = Cell(EYES_RECT, CELL_EYES)
    glow = Image.new("L", (cell.size, cell.size), 0)
    for side in (-1, 1):
        glow = ImageChops.lighter(glow, cell.mask(ellipse=(0.120 * side, 0.797, 0.022, 0.0135)))
    glow = glow.filter(ImageFilter.GaussianBlur(cell.size * 0.009)).point(lambda v: int(v * 0.72))
    cell.fill(glow, BLUSH)
    lift, tilt = spec["brow"]
    for side in (-1, 1):
        look = dict(arc=1) if spec.get("wink") and side > 0 else spec
        draw_eye(cell, side, **{k: v for k, v in look.items() if k not in ("brow", "wink")})
        pts = []
        for k in range(13):
            u = k / 6 - 1      # -1 nose side, +1 outer side
            pts.append(((0.078 + 0.025 * u) * side, 0.925 + lift + 0.005 * (1 - u * u) - tilt * 0.021 * u))
        cell.fill(cell.stroke(pts, lambda t: 0.0092 - 0.0045 * t), BROW)
    return cell.done(CELL_EYES)


def draw_mouth(kind):
    cell = Cell(MOUTH_RECT, CELL_MOUTH)
    z = 0.772

    def line(half, bend):
        pts = [(u / 10 * half, z - bend * (1 - (u / 10) ** 2)) for u in range(-10, 11)]
        cell.fill(cell.stroke(pts, lambda t: 0.0022 + 0.0022 * math.sin(math.pi * t)), LIP)

    def opened(half, up, down, power=2.0, teeth=False):
        us = [k / 24 - 1 for k in range(49)]
        curve = lambda u: max(0.0, 1 - abs(u) ** power) ** (1 / power)
        shape = [(u * half, z + up * curve(u)) for u in us] + [(u * half, z - down * curve(u)) for u in reversed(us)]
        mask = cell.mask(shape)
        cell.fill(mask.filter(ImageFilter.MaxFilter(2 * int(cell.size * 0.008) + 1)), LIP)
        cell.fill(mask, INSIDE)
        cell.fill(ImageChops.multiply(mask, cell.mask(ellipse=(0, z - down * 1.05, half * 0.72, down * 0.62))), TONGUE)
        if teeth:
            cell.fill(ImageChops.multiply(mask, cell.mask([(-half, z + up), (half, z + up), (half, z + up - 0.006), (-half, z + up - 0.006)])), (255, 252, 246))

    {
        "smile": lambda: line(0.022, 0.0075),
        "happy": lambda: opened(0.026, 0.002, 0.026, 2.2, teeth=True),
        "a": lambda: opened(0.021, 0.006, 0.022),
        "i": lambda: opened(0.024, 0.005, 0.008, 2.6, teeth=True),
        "u": lambda: opened(0.009, 0.006, 0.009),
        "e": lambda: opened(0.023, 0.005, 0.013, 2.4),
        "o": lambda: opened(0.013, 0.010, 0.016),
        "sad": lambda: line(0.015, -0.0065),
    }[kind]()
    return cell.done(CELL_MOUTH)


def atlas(cells, size, path):
    sheet = Image.new("RGB", (size * 4, size * 2), SKIN)
    for i, cell in enumerate(cells):
        sheet.paste(cell.resize((size, size), Image.LANCZOS), (i % 4 * size, i // 4 * size))
    sheet.save(path)
    print("FACE_ATLAS", path, sheet.size)


# Townspeople (build_npc.py): skin, blush, brow, lip, iris from top to bottom, pupil.
PEOPLE = {
    "Fair": ((255, 217, 197), (255, 150, 150), (110, 70, 48), (150, 62, 66), ((70, 36, 20), (134, 78, 40), (206, 140, 76), (248, 204, 140)), (48, 24, 14)),
    "Tan": ((232, 178, 138), (232, 118, 100), (62, 40, 32), (134, 56, 50), ((22, 60, 44), (44, 120, 80), (120, 188, 110), (206, 234, 150)), (14, 40, 30)),
    "Deep": ((172, 116, 84), (190, 84, 70), (40, 26, 24), (104, 40, 42), ((84, 40, 10), (170, 96, 26), (232, 164, 60), (255, 220, 130)), (54, 26, 8)),
    "Pale": ((232, 222, 246), (222, 158, 212), (148, 132, 178), (132, 74, 122), ((92, 58, 12), (190, 132, 28), (246, 204, 84), (255, 240, 170)), (62, 38, 10)),
    "Elder": ((248, 206, 182), (240, 142, 134), (226, 222, 216), (146, 72, 70), ((30, 48, 84), (62, 98, 152), (126, 172, 212), (196, 226, 244)), (20, 32, 58)),
}


if __name__ == "__main__":
    out = sys.argv[1]
    for person in [None, *PEOPLE]:
        if person:
            SKIN, BLUSH, BROW, LIP, IRIS, PUPIL = PEOPLE[person]
        name = "TEX_Npc_" + person if person else "TEX_Hero"
        atlas([draw_eyes(spec) for _name, spec in EYES], CELL_EYES if not person else CELL_EYES // 2, os.path.join(out, name + ("_Eyes.png")))
        atlas([draw_mouth(kind) for kind in MOUTHS], CELL_MOUTH if not person else CELL_MOUTH // 2, os.path.join(out, name + "_Mouth.png"))
