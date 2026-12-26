"""Chibi townspeople on the witch's skeleton and face atlas (Blender, CPU).

Run from the repository root (build_hero_face.py paints the TEX_Npc_* faces first):
  blender --background --python asset_work/scripts/build_npc.py -- asset_work/output asset_work/previews asset_work/textures [asset_id ...]

One leader per town (NPC_Lead_<Biome>) and six townsfolk (NPC_Folk_*) whose MAT_hero_npc_tint cloth takes the town's colour.
Materials keep the hero_ prefix, so Unity lights them like the witch. Clips: Idle, Talk, Wave.
"""
import math
import os
import sys

import bmesh
import bpy
import mathutils
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_assets as ba  # noqa: E402

ONLY = set(a for a in sys.argv[sys.argv.index("--") + 4:]) if "--" in sys.argv else set()
MATS = {}
TINT = "tint"


def paint(color):
    """Material by "#rrggbb", or the town-tinted cloth."""
    if color not in MATS:
        if color == TINT:
            MATS[color] = ba.material("MAT_hero_npc_tint", (0.85, 0.85, 0.85, 1), rough=0.8)
        else:
            rgb = [int(color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
            linear = [((c + 0.055) / 1.055) ** 2.4 if c > 0.04045 else c / 12.92 for c in rgb]
            MATS[color] = ba.material("MAT_hero_npc_" + color[1:].lower(), (*linear, 1), rough=0.75)
    return MATS[color]


class Person:
    def __init__(self, name, skin, hair="#5a3a28", belly=0.0):
        self.name, self.hair_color, self.belly = name, hair, belly
        self.arm = ba.new_armature(name, [b for b in ba.hero_bones() if not b[0].startswith("Staff")])
        self.scaled = {k: ba.BONES[k] for k in ba.HEAD_BONES}
        for bone, head, tail, _parent in ba.hero_bones(scaled=False):
            if bone in ba.HEAD_BONES:
                ba.BONES[bone] = (head, tail)
        eyes, mouth = (os.path.join(ba.TEX, f"TEX_Npc_{skin}_{part}.png") for part in ("Eyes", "Mouth"))
        white, low = (1, 1, 1, 1), skin.lower()
        for key, mat, image in (("skin", "MAT_hero_skin_npc_", eyes), ("eyes", "MAT_hero_face_a_npc_", eyes), ("mouth", "MAT_hero_face_b_npc_", mouth)):
            if (key, skin) not in MATS:
                MATS[key, skin] = ba.material(mat + low, white, rough=0.55, image_path=image)
        self.skin = MATS["skin", skin]
        self.head_parts, self.parts = [], []
        head = ba.add_sphere("head", 0.178, (0, 0, 0.865), scale=(1.0, 0.92, 0.88), seg=32, rings=20)
        for vert in head.data.vertices:
            below = min(0.999, max(0.0, 0.865 - vert.co.z) / 0.157)
            full = (1 - below ** 2.7) ** (1 / 2.7) / math.sqrt(1 - below ** 2)
            vert.co.x *= 1.0 + (min(full, 1.6) - 1.0) * 0.85
            vert.co.y *= 1.0 + (min(full, 1.6) - 1.0) * 0.45
        head.data.update()
        head.vertex_groups.new(name="Head").add(list(range(len(head.data.vertices))), 1.0, "REPLACE")
        ba.paint_face(head, self.skin, MATS["eyes", skin], MATS["mouth", skin])
        self.head_parts.append(head)

    # ---- small helpers

    def flesh(self, obj):
        layer = (obj.data.uv_layers.active or obj.data.uv_layers.new(name="UVMap")).data
        for loop in layer:
            loop.uv = (0.004, 0.992)
        return obj

    def on_head(self, obj, color, bone="Head", sharpness=3.0):
        self.head_parts.append(ba.assign(obj, bone, self.skin if color == "skin" else paint(color), sharpness))
        return obj

    def on_body(self, obj, color, bones, sharpness=2.5):
        self.parts.append(ba.assign(obj, bones, self.skin if color == "skin" else paint(color), sharpness))
        return obj

    # ---- hair

    @staticmethod
    def dome(bottom, flare):
        keys = [(1.105, 0.012), (1.095, 0.070), (1.07, 0.126), (1.03, 0.176), (0.98, 0.207), (0.92, 0.222), (0.86, 0.228), (bottom, 0.228 + flare)]
        keys = [k for k in keys if k[0] > bottom] + [keys[-1]]

        def radius(z):
            for (za, ra), (zb, rb) in zip(keys, keys[1:]):
                if z >= zb:
                    return ra + (rb - ra) * min(1.0, max(0.0, (za - z) / (za - zb)))
            return keys[-1][1]
        return radius

    def hair(self, bottom=0.80, flare=0.0, opening=1.04, bangs="swept", clumps=6):
        radius = self.dome(bottom, flare)

        def on(angle, z, extra=0.0):
            r = radius(z) + extra
            return (math.sin(angle) * r, -math.cos(angle) * r * 0.95 + 0.015, z)

        def back(u, v):
            z = 1.105 - v * (1.105 - bottom)
            gap = opening if z < 0.95 else max(0.0, opening * (1.05 - z) / 0.10)
            clump = abs(math.sin(u * math.pi * clumps))
            low = max(0.0, 1 - (z - bottom) / 0.14)
            x, y, z = on(gap + u * (math.tau - 2 * gap), z, 0.012 * clump * low)
            return (x, y, z - 0.022 * clump * low * low)

        self.on_head(ba.shell("hair_back", 36, 12, back, 0.016), self.hair_color)
        fringe = {
            "swept": ((-1.16, -0.60, 0.850, 0.30, 0.0), (-0.72, -0.12, 0.905, 0.80, 0.012), (-0.22, 0.34, 0.900, 0.78, 0.002), (0.22, 0.76, 0.892, 0.74, 0.013), (0.64, 1.16, 0.850, 0.66, 0.0)),
            "straight": ((-1.16, -0.62, 0.840, 0.5, 0.0), (-0.70, -0.18, 0.915, 0.5, 0.010), (-0.26, 0.26, 0.912, 0.5, 0.0), (0.18, 0.70, 0.915, 0.5, 0.010), (0.62, 1.16, 0.840, 0.5, 0.0)),
            "parted": ((-1.18, -0.50, 0.830, 0.22, 0.0), (-0.66, 0.06, 0.935, 0.16, 0.010), (-0.06, 0.66, 0.935, 0.84, 0.010), (0.50, 1.18, 0.830, 0.78, 0.0)),
            "short": ((-1.16, -0.56, 0.900, 0.3, 0.0), (-0.66, -0.10, 0.955, 0.75, 0.010), (-0.20, 0.36, 0.950, 0.75, 0.0), (0.26, 0.80, 0.950, 0.7, 0.010), (0.66, 1.16, 0.900, 0.7, 0.0)),
        }.get(bangs, ())
        for index, (first, last, tip, skew, lift) in enumerate(fringe):
            def strand(u, v, first=first, last=last, tip=tip, skew=skew, lift=lift):
                side = u / skew if u < skew else (1 - u) / (1 - skew)
                low = tip + 0.072 * (1 - side ** 0.8)
                z = 1.085 - v * (1.085 - low)
                angle = 0.10 + (first + (last - first) * u - 0.10) * (0.72 + 0.28 * min(1.0, v * 1.5))
                return on(angle, z, 0.008 + lift + 0.013 * math.sin(math.pi * u) ** 0.8 * (0.3 + 0.7 * v))
            self.on_head(ba.shell(f"bang{index}", 12, 5, strand, 0.013, lined=False), self.hair_color)

    def tuft(self, root, tip, width, bone="Head", color=None, bend=(0, 0)):
        return self.on_head(ba.lock("tuft", root, tip, width, bend=bend, segments=10, rings=9), color or self.hair_color, bone)

    def bun(self, z=1.12, y=0.09, r=0.085, x=0.0):
        self.on_head(ba.add_sphere("bun", r, (x, y, z), scale=(1, 1, 0.9), seg=16, rings=10), self.hair_color)

    def beard(self, length=0.20, width=0.10, color=None):
        color = color or self.hair_color
        for x, drop, w in ((0.0, 1.0, 1.0), (-0.055, 0.78, 0.8), (0.055, 0.78, 0.8), (-0.105, 0.50, 0.62), (0.105, 0.50, 0.62)):
            self.tuft((x, -0.128 + abs(x) * 0.42, 0.762 + abs(x) * 0.35), (x * 0.75, -0.185 + abs(x) * 0.3, 0.755 - length * drop), width * 0.62 * w, color=color)
        self.moustache(color)

    def moustache(self, color=None, droop=0.030):
        for s in (-1, 1):
            self.tuft((0.004 * s, -0.176, 0.797), (0.078 * s, -0.158, 0.797 - droop), 0.021, color=color, bend=(0, 0))

    # ---- headwear

    def brim_hat(self, color, band, radius=0.36, crown=0.16, top=0.15, wave=0.0, droop=0.03):
        z0 = 1.035

        def brim(u, v):
            a = u * math.tau
            r = 0.20 + (radius - 0.20) * v
            return (math.cos(a) * r, math.sin(a) * r + 0.012, z0 - droop * v ** 1.6 + wave * v * math.sin(a * 3))
        self.on_head(ba.shell("hat_brim", 32, 3, brim, 0.012, closed=True), color, "Hat")
        self.on_head(ba.loft("hat_crown", [(0, 0.012, z0 - 0.01), (0, 0.012, z0 + crown * 0.6), (0, 0.012, z0 + crown), (0, 0.012, z0 + crown + 0.02)], [0.226, 0.205, top, top * 0.6], segments=24, cap_start=False), color, "Hat")
        self.on_head(ba.loft("hat_band", [(0, 0.012, z0 + 0.002), (0, 0.012, z0 + 0.04)], [0.231, 0.226], segments=24, cap_start=False, cap_end=False), band, "Hat")

    def cone_hat(self, color, radius=0.40, height=0.24):
        z0 = 1.00
        self.on_head(ba.shell("hat_cone", 28, 5, lambda u, v: (math.cos(u * math.tau) * radius * v, math.sin(u * math.tau) * radius * v + 0.012, z0 + 0.03 + height * (1 - v) ** 1.15), 0.014, closed=True), color, "Hat")

    def cap(self, color, bottom=0.985, puff=0.014, bone="Hat"):
        """Close-fitting cap; the base of turbans, hoods and helmets."""
        radius = self.dome(0.80, 0)
        rows = [bottom + (1.135 - bottom) * k / 6 for k in range(7)]
        return self.on_head(ba.loft("hat_cap", [(0, 0.012, z) for z in rows], [max(0.05, radius(min(z, 1.10)) + puff + 0.016) * (1 - 0.7 * ((z - bottom) / (1.135 - bottom)) ** 9) for z in rows], segments=26, ovals=[(1, 0.96)] * 7, cap_start=False), color, bone)

    def hood(self, color, trim=None):
        radius = self.dome(0.74, 0.02)

        def cloth(u, v):
            z = 1.135 - v * (1.135 - 0.72)
            gap = 0.92 if z < 1.0 else max(0.0, 0.92 * (1.075 - z) / 0.075)
            a = gap + u * (math.tau - 2 * gap)
            r = (radius(min(1.10, z)) + 0.030) * min(1.0, (v / 0.07) ** 0.5)
            # The tip slouches back a little.
            return (math.sin(a) * r, -math.cos(a) * r * 0.97 + 0.018 + 0.10 * max(0.0, 1 - v / 0.25) ** 2, z + 0.03 * max(0.0, 1 - v / 0.2))
        self.on_head(ba.shell("hat_hood", 34, 12, cloth, 0.018), color)
        if trim:
            edge = [cloth(0, k / 12) for k in range(12, 1, -1)] + [cloth(1, k / 12) for k in range(2, 13)]
            self.on_head(ba.path_tube("hat_rim", edge, 0.026, 8), trim)

    def crown(self, color, gem, z=1.075, r=0.15, points=7):
        def band(u, v):
            a = u * math.tau
            up = 0.045 + 0.05 * abs(math.cos(a * points / 2)) ** 1.5
            return (math.cos(a) * r, math.sin(a) * r + 0.012, z + up * (1 - v))
        self.on_head(ba.shell("hat_crown_band", 42, 2, band, 0.014, closed=True), color, "Hat")
        for k in range(points):
            a = -math.pi / 2 + (k - points // 2) * math.tau / points
            self.on_head(ba.add_ico("pin_gem", 0.020, (math.cos(a) * (r + 0.006), math.sin(a) * (r + 0.006) + 0.012, z + 0.030), subdiv=1), gem, "Hat")

    def goggles(self, strap, glass):
        self.on_head(ba.loft("hat_strap", [(0, 0.012, 1.000), (0, 0.012, 1.035)], [0.226, 0.214], segments=26, cap_start=False, cap_end=False), strap, "Hat")
        for s in (-1, 1):
            for r, d, c in ((0.052, 0.0, strap), (0.038, 0.012, glass)):
                lens = ba.add_cylinder("pin_lens", r, 0.035, (0, 0, 0), vertices=18)
                ba.orient_to(lens, (0.25 * s, -1, 0.35))
                lens.location = (0.065 * s, -0.212 - d, 1.025)
                ba.apply_xform(lens)
                self.on_head(lens, c, "Hat")

    def finish_head(self):
        grow = mathutils.Matrix.Translation(ba.HEAD_PIVOT) @ mathutils.Matrix.Scale(ba.HEAD_SCALE, 4) @ mathutils.Matrix.Translation(ba.HEAD_PIVOT).inverted()
        for part in self.head_parts:
            part.data.transform(grow)
            part.data.update()
        ba.BONES.update(self.scaled)
        self.parts = self.head_parts + self.parts
        neck = self.flesh(ba.loft("neck", [(0, 0, 0.79), (0, 0, 0.68)], [0.05, 0.058], segments=12))
        self.on_body(neck, "skin", "Neck")

    # ---- clothes

    def torso(self, color, hem=0.40, flare=0.05, trim=None, collar=None):
        b = self.belly

        def cloth(u, v):
            a = u * math.tau
            z = 0.705 + (hem - 0.705) * v
            front = max(0.0, math.cos(a))
            bulge = b * math.exp(-((z - 0.52) / 0.11) ** 2)
            r = 0.088 + 0.052 * min(1.0, (0.705 - z) / 0.06) + 0.006 + flare * max(0.0, (0.54 - z) / 0.14) ** 1.2 + bulge * (0.55 + 0.45 * front)
            return (math.sin(a) * r, -math.cos(a) * r * 0.90, z)
        self.on_body(ba.shell("coat", 30, 10, cloth, 0.012, closed=True, lined=False), color, ["Hips", "Spine", "Chest"])
        if trim:
            self.on_body(ba.path_tube("cuff_hem", [cloth(k / 30, 1.0) for k in range(31)], 0.010, 6), trim, ["Hips", "Spine"])
        if collar:
            self.on_body(ba.path_tube("cuff_collar", [(math.sin(a) * 0.098, -math.cos(a) * 0.094, 0.700) for a in [k / 16 * math.tau for k in range(17)]], 0.024, 8), collar, "Chest")
        return cloth

    def skirt(self, color, hem=0.10, radius=0.215, top=0.50, waves=9, trim=None):
        def cloth(u, v):
            a = u * math.tau
            r = 0.142 + self.belly * 0.6 + (radius - 0.142) * v ** 0.75 + 0.009 * math.sin(a * waves) * v
            return (math.sin(a) * r, -math.cos(a) * r * 0.92, top + (hem - top) * v)
        self.on_body(ba.shell("skirt", 45, 7, cloth, 0.012, closed=True), color, ["Hips", "UpLeg.L", "UpLeg.R"], 2.0)
        if trim:
            self.on_body(ba.path_tube("cuff_skirt", [cloth(k / 45, 1.0) for k in range(46)], 0.010, 6), trim, ["Hips", "UpLeg.L", "UpLeg.R"], 2.0)

    def apron(self, color, hem=0.24, wide=0.75):
        def cloth(u, v):
            a = (u - 0.5) * 2 * wide * (0.55 + 0.45 * min(1, v * 2.2))
            z = 0.655 + (hem - 0.655) * v
            r = 0.158 + self.belly * math.exp(-((z - 0.52) / 0.11) ** 2) + 0.075 * max(0.0, (0.52 - z) / 0.28)
            return (math.sin(a) * r, -math.cos(a) * r * 0.92 - 0.006, z)
        self.on_body(ba.shell("apron", 14, 8, cloth, 0.010), color, ["Hips", "Spine", "Chest"])
        self.on_body(ba.loft("seam_belt", [(0, 0, 0.505), (0, 0, 0.535)], [0.160 + self.belly * 0.95] * 2, segments=26, ovals=[(1, 0.93)] * 2, cap_start=False, cap_end=False), color, "Spine")

    def belt(self, color, buckle="#e8b23a", z=0.50):
        r = 0.160 + self.belly * 0.95
        self.on_body(ba.loft("seam_belt", [(0, 0, z - 0.018), (0, 0, z + 0.018)], [r, r], segments=26, ovals=[(1, 0.93)] * 2, cap_start=False, cap_end=False), color, "Spine")
        self.on_body(ba.add_cube("seam_buckle", 0.045, (0, -r * 0.93, z), scale=(1, 0.4, 1)), buckle, "Spine")

    def cape(self, color, hem=0.18, trim=None):
        def cloth(u, v):
            a = 0.85 + u * (math.tau - 1.7)
            r = 0.115 + (0.245 - 0.115) * v ** 0.7 + 0.010 * math.sin(a * 6) * v
            return (math.sin(a) * r, -math.cos(a) * r * 0.95 + 0.02, 0.715 + (hem - 0.715) * v)
        self.on_body(ba.shell("cape_back", 30, 8, cloth, 0.014), color, ["Chest", "Cape", "Hips"], 2.0)
        if trim:
            self.on_body(ba.path_tube("cape_trim", [cloth(0, k / 8) for k in range(9)] + [cloth(k / 30, 1) for k in range(31)] + [cloth(1, 1 - k / 8) for k in range(9)], 0.016, 7), trim, ["Chest", "Cape", "Hips"], 2.0)

    def scarf(self, color, tail=True):
        self.on_body(ba.path_tube("scarf", [(math.sin(a) * 0.115, -math.cos(a) * 0.110, 0.705 + 0.008 * math.sin(a * 2)) for a in [k / 18 * math.tau for k in range(19)]], 0.036, 8), color, "Chest")
        if tail:
            self.on_body(ba.path_tube("scarf_tail", [(0.05, -0.135, 0.695), (0.065, -0.175, 0.62), (0.06, -0.185, 0.53)], 0.032, 8, taper=lambda t: 1 + 0.3 * t), color, ["Chest", "Spine"])

    def arms(self, sleeve, cuff=None, wide=0.052, glove=None):
        for s, side in ((-1, "L"), (1, "R")):
            start, end = Vector((0.112 * s, 0.0, 0.672)), Vector((0.212 * s, -0.045, 0.428))
            centers = [tuple(start.lerp(end, t)) for t in (0.0, 0.3, 0.65, 1.0)]
            self.on_body(ba.loft("sleeve" + side, centers, [0.048, 0.052, (0.052 + wide) / 2, wide], segments=14), sleeve, [f"Shoulder.{side}", f"UpperArm.{side}", f"Forearm.{side}"])
            if cuff:
                ring = ba.add_torus("cuff" + side, wide, 0.012, (0, 0, 0), major_segments=16, minor_segments=6)
                ba.orient_to(ring, (end - start).normalized())
                ring.location = end
                ba.apply_xform(ring)
                self.on_body(ring, cuff, f"Forearm.{side}")
            for part in (ba.add_sphere("hand" + side, 0.043, (0.218 * s, -0.052, 0.388), scale=(0.82, 0.95, 1.15), seg=14, rings=10), ba.add_sphere("thumb" + side, 0.018, (0.196 * s, -0.088, 0.398), scale=(0.9, 1.1, 1.3), seg=10, rings=6)):
                self.on_body(part if glove else self.flesh(part), glove or "skin", f"Hand.{side}")

    def legs(self, cloth, boot, sole="#2b1a14", loose=0.0):
        for s, side in ((-1, "L"), (1, "R")):
            self.on_body(ba.loft("leg" + side, [(0.070 * s, 0, 0.42), (0.080 * s, 0, 0.27), (0.084 * s, 0, 0.11)], [0.066 + loose, 0.060 + loose, 0.054 + loose], segments=14), cloth, [f"UpLeg.{side}", f"Leg.{side}"])
            self.on_body(ba.loft("boot" + side, [(0.085 * s, 0, 0.155), (0.085 * s, 0, 0.09), (0.085 * s, 0, 0.03)], [0.068, 0.064, 0.068], segments=14), boot, f"Leg.{side}")
            foot = ba.add_sphere("foot" + side, 0.070, (0.086 * s, -0.045, 0.055), scale=(1.0, 1.45, 0.84), seg=16, rings=10)
            for vert in foot.data.vertices:
                vert.co.z = max(vert.co.z, 0.012)
            self.on_body(foot, boot, f"Foot.{side}")
            self.on_body(ba.add_cylinder("seam_sole" + side, 0.073, 0.022, (0.086 * s, -0.043, 0.011), vertices=18, scale=(1.0, 1.4, 1.0)), sole, f"Foot.{side}")

    # ---- things in the right hand (they follow the hand)

    def held(self, parts):
        for obj, color in parts:
            self.on_body(obj, color, "Hand.R")

    def pole(self, color, top=1.05, radius=0.016):
        self.held([(ba.path_tube("tool_pole", [(0.236, -0.085, 0.02), (0.236, -0.085, top)], radius, 8), color)])
        return 0.236, -0.085, top

    # ---- finish

    def build(self):
        self.parts += ba.outline_hulls(self.parts, MATS.setdefault("outline", ba.material("MAT_hero_outline_npc", (0.10, 0.05, 0.20, 1), rough=1.0)), 0.010)
        mesh = ba.join(self.parts, self.name)
        ba.bind(mesh, self.arm)
        return self.arm, mesh, animate(self.arm)


def animate(arm):
    bone = lambda name: ba.bone(arm, name)

    def aim(name, direction, weight):
        """Swing a bone toward a world direction (as in animate_hero)."""
        if weight < 1e-4:
            return
        bpy.context.view_layer.update()
        pose = bone(name)
        now = pose.matrix.copy()
        y = (now.to_3x3() @ Vector((0, 1, 0))).normalized()
        turn = y.rotation_difference(y.slerp(Vector(direction).normalized(), weight))
        pose.matrix = mathutils.Matrix.Translation(now.to_translation()) @ (turn.to_matrix() @ now.to_3x3()).to_4x4()

    def stand(phase):
        breathe = math.sin(phase)
        bone("Hips").location.y = breathe * 0.006
        bone("Spine").rotation_euler.x = breathe * 0.02
        bone("Chest").rotation_euler.x = breathe * 0.025
        bone("Hat").rotation_euler.x = math.sin(phase + 0.8) * 0.015
        bone("Cape").rotation_euler.x = math.sin(phase + 0.3) * 0.05
        for side, s in (("L", 1), ("R", -1)):
            bone(f"UpperArm.{side}").rotation_euler.z = s * (0.16 + breathe * 0.03)
            bone(f"UpperArm.{side}").rotation_euler.x = 0.06
            bone(f"Forearm.{side}").rotation_euler.x = -0.28
        return breathe

    def idle(frame, frames):
        phase = (frame - 1) / frames * math.tau
        stand(phase * 2)
        bone("Head").rotation_euler.y = math.sin(phase) * 0.12
        bone("Head").rotation_euler.z = math.sin(phase + 0.5) * 0.05
        bone("Hips").rotation_euler.z = math.sin(phase) * 0.02

    def talk(frame, frames):
        t = (frame - 1) / frames
        phase = t * math.tau
        stand(phase * 2)
        bone("Head").rotation_euler.x = 0.05 * math.sin(phase * 4) + 0.04 * math.sin(phase * 2)
        bone("Head").rotation_euler.z = 0.08 * math.sin(phase)
        bone("Chest").rotation_euler.y = 0.07 * math.sin(phase)
        # The free (left) hand explains; the right one may hold a tool, so it only joins in a little.
        up = ba.curve(t, [(0.0, 0.0), (0.12, 1.0), (0.42, 0.85), (0.55, 0.0), (0.66, 0.8), (0.86, 0.8), (1.0, 0.0)])
        beat = math.sin(phase * 5)
        aim("UpperArm.L", (-0.45, -0.60, -0.55), up)
        aim("Forearm.L", (-0.30 + 0.18 * beat, -0.75, 0.55 + 0.22 * beat), up)

    def wave(frame, frames):
        t = (frame - 1) / frames
        phase = t * math.tau
        stand(phase * 2)
        up = ba.curve(t, [(0.0, 0.0), (0.15, 1.0), (0.80, 1.0), (1.0, 0.0)])
        bone("Head").rotation_euler.z = 0.12 * up
        bone("Chest").rotation_euler.y = -0.08 * up
        aim("UpperArm.L", (-0.65, -0.55, 0.45), up)
        aim("Forearm.L", (-0.20 + 0.45 * math.sin(phase * 5), -0.35, 0.95), up)

    return [ba.add_action(arm, "Idle", 120, idle), ba.add_action(arm, "Talk", 90, talk), ba.add_action(arm, "Wave", 50, wave)]


# ---------------------------------------------------------------- the ten leaders


def lead_forest():
    """Tetua Bolet: a mossy elder under a toadstool."""
    p = Person("NPC_Lead_Forest", "Elder", "#f2efe8")
    p.hair(0.78, 0.01, bangs="none")
    p.beard(0.26, 0.13)
    p.on_head(ba.loft("hat_mush", [(0, 0.01, z) for z in (0.985, 0.975, 1.03, 1.12, 1.20, 1.235)], [0.22, 0.385, 0.395, 0.33, 0.19, 0.03], segments=30), "#c8302a", "Hat")
    for a, z, r in ((0.3, 1.09, 0.052), (1.5, 1.11, 0.045), (2.6, 1.08, 0.055), (3.9, 1.12, 0.05), (4.71, 1.10, 0.058), (5.5, 1.13, 0.040), (1.0, 1.19, 0.045), (4.3, 1.195, 0.042)):
        reach = 0.385 - (z - 1.03) * 0.75
        p.on_head(ba.add_sphere("pin_spot", r, (math.cos(a) * reach, math.sin(a) * reach + 0.01, z), scale=(1, 1, 0.6), seg=12, rings=8), "#fff4e0", "Hat")
    p.finish_head()
    p.torso("#4f7a34", collar="#7fa84a")
    p.skirt("#4f7a34", hem=0.07, trim="#c9a24a")
    p.belt("#6b4426")
    p.arms("#4f7a34", "#c9a24a", 0.075)
    p.legs("#5b4630", "#6b4426")
    x, y, z = p.pole("#7a5230", 0.86, 0.020)
    p.held([(ba.add_torus("tool_curl", 0.05, 0.018, (x, y - 0.05, z), rot=(0, math.pi / 2, 0), major_segments=16, minor_segments=8), "#7a5230"), (ba.lock("tool_leaf", (x, y, z + 0.03), (x + 0.10, y - 0.02, z + 0.09), 0.035, 0.012), "#6fae3c")])
    return p


def lead_desert():
    """Saudagar Karim: the merchant prince of the oasis."""
    p = Person("NPC_Lead_Desert", "Deep", "#241a16", belly=0.05)
    p.hair(0.86, bangs="none")
    p.tuft((0, -0.150, 0.735), (0, -0.190, 0.665), 0.040)
    p.moustache(droop=-0.012)
    p.cap("#f6efe0", 1.0, 0.012)
    for k in range(4):
        tilt = 0.10 * (-1) ** k
        p.on_head(ba.path_tube("hat_wrap", [(math.sin(a) * (0.222 - k * 0.026), -math.cos(a) * (0.216 - k * 0.026) + 0.012, 1.008 + k * 0.040 + tilt * 0.2 * math.sin(a)) for a in [i / 24 * math.tau for i in range(25)]], 0.040, 8), "#f6efe0" if k % 2 == 0 else "#e9d9b8", "Hat")
    p.on_head(ba.add_ico("pin_ruby", 0.034, (0, -0.255, 1.045), scale=(0.8, 0.5, 1.1), subdiv=2), "#18a0a4", "Hat")
    p.tuft((0, -0.245, 1.07), (0.03, -0.20, 1.25), 0.030, "Hat", "#18a0a4", bend=(0.03, 0.02))
    p.finish_head()
    p.torso("#e07a22", collar="#f2c14e")
    p.skirt("#fff3da", hem=0.09, trim="#e07a22")
    p.cape("#18828a", 0.20, "#f2c14e")
    p.belt("#7a2f8a")
    p.arms("#fff3da", "#f2c14e", 0.078)
    p.legs("#fff3da", "#8a4a22")
    return p


def lead_snow():
    """Bu Embun: keeper of the great fire, all wool and fur."""
    p = Person("NPC_Lead_Snow", "Fair", "#8a4a2c")
    p.hair(0.80, bangs="parted")
    for s in (-1, 1):
        for k in range(4):
            p.on_head(ba.add_sphere("braid", 0.040 - 0.004 * k, (0.195 * s, -0.075, 0.80 - 0.062 * k), scale=(1, 1, 0.95), seg=12, rings=8), "#8a4a2c", f"Hair.{'L' if s < 0 else 'R'}.2")
    p.hood("#3f7fc0", "#fbfbff")
    p.finish_head()
    p.torso("#3f7fc0", hem=0.38, flare=0.07, trim="#fbfbff")
    p.skirt("#2f5f9a", hem=0.12, trim="#fbfbff")
    p.scarf("#d8413a")
    p.arms("#3f7fc0", "#fbfbff", 0.066, glove="#d8413a")
    p.legs("#5a4638", "#8a5a36")
    return p


def lead_thunder():
    """Profesor Kilat: his hair has met the conductor more than once."""
    p = Person("NPC_Lead_Thunder", "Tan", "#fbf6dc")
    p.hair(0.84, bangs="none")
    for a, up, size in ((-1.5, 0.05, 1.0), (-0.9, 0.55, 1.1), (-0.3, 0.95, 1.15), (0.35, 1.05, 1.1), (0.95, 0.55, 1.1), (1.5, 0.05, 1.0), (2.3, 0.4, 1.0), (3.1, 0.5, 1.1), (3.95, 0.4, 1.0)):
        d = Vector((math.sin(a) * math.cos(up), -math.cos(a) * math.cos(up) * 0.4 + 0.25, math.sin(up) + 0.12)).normalized()
        c = Vector((0, 0.02, 0.985))
        p.tuft(tuple(c + d * 0.16), tuple(c + d * (0.30 + 0.05 * size)), 0.072 * size)
    p.moustache(droop=0.012)
    p.goggles("#6b4426", "#59e0ff")
    p.finish_head()
    p.torso("#fdfaf0", hem=0.36, flare=0.06)
    p.skirt("#fdfaf0", hem=0.20, radius=0.20)
    p.scarf("#f2c22e", tail=False)
    p.belt("#6b4426")
    p.arms("#fdfaf0", "#d9b23a", 0.060, glove="#3f8f80")
    p.legs("#3b4a5a", "#6b4426")
    x, y, z = p.pole("#4fa391", 0.62, 0.014)
    p.held([(ba.add_sphere("tool_spark", 0.045, (x, y, z + 0.03), seg=14, rings=10), "#59e0ff")])
    return p


def lead_swamp():
    """Mbok Kuali: she stirs what nobody should drink."""
    p = Person("NPC_Lead_Swamp", "Tan", "#4e5b3a")
    p.hair(0.70, 0.045, bangs="swept", clumps=8)
    p.cone_hat("#b8863e", 0.43, 0.25)
    p.on_head(ba.path_tube("hat_rim", [(math.cos(a) * 0.43, math.sin(a) * 0.43 + 0.012, 1.03) for a in [k / 28 * math.tau for k in range(29)]], 0.013, 6), "#7a5526", "Hat")
    p.finish_head()
    p.torso("#5b7f2f", collar="#8fb84a")
    p.skirt("#6b3f5a", hem=0.08, trim="#8fb84a")
    p.cape("#46602a", 0.40, "#8fb84a")
    p.apron("#d8c79a", 0.22)
    p.arms("#5b7f2f", "#8fb84a", 0.070)
    p.legs("#5a4638", "#4a3524")
    x, y, z = p.pole("#7a5230", 0.80, 0.016)
    p.held([(ba.add_sphere("tool_ladle", 0.055, (x, y - 0.02, z + 0.02), scale=(1, 1, 0.65), seg=14, rings=8), "#7a5230"), (ba.add_sphere("tool_brew", 0.044, (x, y - 0.02, z + 0.035), scale=(1, 1, 0.5), seg=12, rings=8), "#8df04a")])
    return p


def lead_shadow():
    """Penjaga Luna: the quiet warden of the moon gate."""
    p = Person("NPC_Lead_Shadow", "Pale", "#e9e4ff")
    p.hair(0.60, 0.02, bangs="straight", clumps=7)
    p.hood("#3a2466", "#b98cff")
    moon = ba.add_torus("pin_moon", 0.045, 0.012, (0, -0.258, 1.075), rot=(math.pi / 2, 0, 0), major_segments=20, minor_segments=8)
    ba.carve(moon, lambda co: co.z > 1.095)
    p.on_head(moon, "#ffe27a")
    p.finish_head()
    p.torso("#4a2f80", collar="#b98cff")
    p.skirt("#3a2466", hem=0.05, trim="#b98cff")
    p.cape("#2a1850", 0.08, "#b98cff")
    p.arms("#4a2f80", "#b98cff", 0.085)
    p.legs("#2a1850", "#1d1136")
    x, y, z = p.pole("#2d2440", 1.0, 0.015)
    p.held([(ba.add_ico("tool_lamp", 0.055, (x, y, z + 0.05), scale=(0.8, 0.8, 1.2), subdiv=2), "#ffe27a"), (ba.add_torus("tool_ring", 0.072, 0.010, (x, y, z + 0.05), rot=(math.pi / 2, 0, 0), major_segments=20, minor_segments=6), "#b98cff")])
    return p


def lead_volcano():
    """Empu Bara: the smith who beats blades out of lava."""
    p = Person("NPC_Lead_Volcano", "Deep", "#d8481e", belly=0.035)
    p.beard(0.17, 0.15)
    for s in (-1, 1):
        p.tuft((0.175 * s, 0.03, 0.93), (0.215 * s, 0.02, 0.80), 0.050)
    p.on_head(ba.loft("hat_band", [(0, 0.004, 0.955), (0, 0.004, 0.990)], [0.176, 0.162], segments=24, ovals=[(1, 0.94)] * 2, cap_start=False, cap_end=False), "#f2a02a", "Hat")
    p.finish_head()
    p.torso("#8a2f22", hem=0.38)
    p.apron("#4a3226", 0.20, 0.95)
    p.belt("#2b1a14", "#f2a02a")
    for s, side in ((-1, "L"), (1, "R")):
        start, end = Vector((0.112 * s, 0.0, 0.672)), Vector((0.212 * s, -0.045, 0.428))
        p.on_body(p.flesh(ba.loft("arm" + side, [tuple(start.lerp(end, t)) for t in (0.0, 0.3, 0.7, 1.0)], [0.056, 0.060, 0.050, 0.044], segments=14)), "skin", [f"Shoulder.{side}", f"UpperArm.{side}", f"Forearm.{side}"])
        p.on_body(ba.add_sphere("glove" + side, 0.052, (0.217 * s, -0.050, 0.392), scale=(0.9, 1.0, 1.15), seg=14, rings=10), "#2b1a14", f"Hand.{side}")
    p.legs("#3b3440", "#2b1a14", loose=0.008)
    x, y, z = p.pole("#6b4426", 0.60, 0.018)
    p.held([(ba.bevel(ba.add_cube("tool_hammer", 0.10, (x, y, z), scale=(0.95, 1.9, 0.95)), 0.012), "#77808c")])
    return p


def lead_storm():
    """Kapten Bayu: she reads the wind for the millers."""
    p = Person("NPC_Lead_Storm", "Fair", "#d88a3a")
    p.hair(0.80, bangs="swept")
    p.tuft((0.06, 0.20, 0.94), (0.20, 0.36, 0.72), 0.075, bend=(0.05, 0.02))
    p.brim_hat("#23407e", "#f2c14e", radius=0.30, crown=0.10, top=0.235, droop=-0.02)
    p.on_head(ba.star("pin_star", 0.034, 0.012, (0, -0.236, 1.060)), "#f2c14e", "Hat")
    p.finish_head()
    p.torso("#23407e", hem=0.36, flare=0.07, trim="#f2c14e")
    p.skirt("#fdfaf0", hem=0.24, radius=0.205)
    for z in (0.63, 0.57, 0.51):
        for s in (-1, 1):
            p.on_body(ba.add_sphere("seam_button", 0.011, (0.042 * s, -0.140 - (0.63 - z) * 0.05, z), seg=8, rings=6), "#f2c14e", "Chest" if z > 0.6 else "Spine")
    p.scarf("#e0483c")
    p.arms("#23407e", "#f2c14e", 0.060, glove="#fdfaf0")
    p.legs("#fdfaf0", "#6b4426")
    return p


def lead_crystal():
    """Nona Prisma: she hears the crystals sing."""
    p = Person("NPC_Lead_Crystal", "Pale", "#c99cff")
    p.hair(0.52, 0.035, bangs="parted", clumps=8)
    p.crown("#f4f0ff", "#7fe8ff", z=1.050, r=0.185)
    for x, h in ((-0.075, 0.09), (0.0, 0.14), (0.075, 0.09)):
        p.on_head(ba.add_ico("hat_shard", 0.035, (x, -0.165 + abs(x) * 0.3, 1.130 + h * 0.4), scale=(0.62, 0.62, 1.0 + h * 12), subdiv=1), "#9be9ff", "Hat")
    p.finish_head()
    p.torso("#fbf7ff", collar="#c99cff")
    p.skirt("#e3d2ff", hem=0.05, radius=0.25, waves=11, trim="#8f6ae0")
    p.belt("#8f6ae0", "#7fe8ff")
    p.cape("#8f6ae0", 0.42, "#f4f0ff")
    p.arms("#fbf7ff", "#8f6ae0", 0.084)
    p.legs("#e3d2ff", "#8f6ae0")
    return p


def lead_royal():
    """Raja Pangsit: round, golden and very fond of dinner."""
    p = Person("NPC_Lead_Royal", "Elder", "#f7f2ea", belly=0.075)
    p.hair(0.79, 0.015, bangs="none")
    p.beard(0.13, 0.13)
    p.crown("#f2b92e", "#d8303a", z=1.060, r=0.180)
    p.on_head(ba.loft("hat_bao", [(0, 0.012, z) for z in (1.06, 1.13, 1.18, 1.215, 1.24)], [0.165, 0.160, 0.115, 0.055, 0.022], segments=24, wave=lambda a, i: 0.006 * math.sin(a * 10)), "#fff3e2", "Hat")
    p.finish_head()
    p.torso("#c4262e", hem=0.38, flare=0.05, trim="#f2b92e", collar="#fffaf0")
    p.skirt("#fff3da", hem=0.10, trim="#f2b92e")
    p.cape("#8e1b2c", 0.06, "#fffaf0")
    p.belt("#f2b92e", "#d8303a")
    p.arms("#c4262e", "#fffaf0", 0.068)
    p.legs("#fff3da", "#6b2a1c")
    x, y, z = p.pole("#f2b92e", 0.92, 0.014)
    p.held([(ba.loft("tool_bao", [(x, y, z + h) for h in (0.0, 0.03, 0.065, 0.09, 0.105)], [0.035, 0.056, 0.045, 0.018, 0.008], segments=16), "#fff3e2")])
    return p


# ---------------------------------------------------------------- townsfolk (their tint cloth takes the town's colour)


def folk_merchant():
    p = Person("NPC_Folk_Merchant", "Tan", "#3a2418")
    p.hair(0.76, 0.01, bangs="parted")
    p.cap(TINT, 0.99, 0.016)
    p.on_head(ba.loft("hat_band", [(0, 0.012, 0.985), (0, 0.012, 1.022)], [0.252, 0.244], segments=26, ovals=[(1, 0.96)] * 2, cap_start=False, cap_end=False), "#fff3da", "Hat")
    p.bun(1.00, 0.235, 0.055)
    p.finish_head()
    p.torso("#fff3da", collar=TINT)
    p.skirt(TINT, hem=0.10, trim="#fff3da")
    p.apron("#fffaf0", 0.20)
    p.arms("#fff3da", TINT, 0.060)
    p.legs("#5a4638", "#6b4426")
    x, y = 0.24, -0.09
    p.held([(ba.loft("tool_basket", [(x, y, 0.20), (x, y, 0.32)], [0.070, 0.098], segments=16), "#b8863e"), (ba.path_tube("tool_handle", [(x + math.cos(a) * 0.09, y, 0.31 + math.sin(a) * 0.09) for a in [k / 10 * math.pi for k in range(11)]], 0.010, 6), "#8a5a2a")])
    p.held([(ba.add_sphere("tool_bun", 0.036, (x + dx, y + dy, 0.335), seg=10, rings=8), "#fff3e2") for dx, dy in ((-0.035, 0.02), (0.035, 0.02), (0.0, -0.04))])
    return p


def folk_guard():
    p = Person("NPC_Folk_Guard", "Fair", "#4a3020")
    p.hair(0.85, bangs="short")
    p.cap("#9aa4b2", 0.985, 0.022)
    p.on_head(ba.loft("hat_band", [(0, 0.012, 0.98), (0, 0.012, 1.015)], [0.262, 0.256], segments=26, ovals=[(1, 0.96)] * 2, cap_start=False, cap_end=False), "#d9b23a", "Hat")
    p.tuft((0, 0.02, 1.14), (0, 0.12, 1.28), 0.045, "Hat", TINT, bend=(0, 0.06))
    p.finish_head()
    p.torso(TINT, hem=0.36, flare=0.05, trim="#d9b23a")
    p.on_body(ba.loft("plate", [(0, 0, 0.695), (0, 0, 0.655), (0, 0, 0.58), (0, 0, 0.545)], [0.115, 0.160, 0.166, 0.158], segments=24, ovals=[(1, 0.93)] * 4, cap_start=False, cap_end=False), "#9aa4b2", ["Chest", "Spine"])
    for s, side in ((-1, "L"), (1, "R")):
        p.on_body(ba.add_sphere("pad" + side, 0.066, (0.135 * s, 0, 0.665), scale=(1, 1, 0.8), seg=14, rings=8), "#9aa4b2", f"Shoulder.{side}")
    p.belt("#6b4426")
    p.arms("#4a4a58", None, 0.050, glove="#6b4426")
    p.legs("#4a4a58", "#6b4426")
    x, y, z = p.pole("#7a5230", 1.12, 0.014)
    p.held([(ba.lock("tool_tip", (x, y, z - 0.01), (x, y, z + 0.17), 0.036, 0.014), "#cfd6df")])
    return p


def folk_grandma():
    p = Person("NPC_Folk_Grandma", "Elder", "#e6e2ee")
    p.hair(0.80, 0.005, bangs="parted")
    p.bun(1.135, 0.06, 0.085)
    p.finish_head()
    p.torso("#8a6a8e")
    p.skirt("#6e5478", hem=0.07, trim="#e6e2ee")
    p.cape(TINT, 0.44, "#fff3da")
    p.apron("#fffaf0", 0.22)
    p.arms("#8a6a8e", "#fff3da", 0.060)
    p.legs("#5a4638", "#5a3a28")
    p.pole("#7a5230", 0.52, 0.018)
    return p


def folk_boy():
    p = Person("NPC_Folk_Boy", "Fair", "#b5622a")
    p.hair(0.85, bangs="short")
    for a in (-0.4, 0.2, 0.8):
        p.tuft((math.sin(a) * 0.06, 0.03, 1.09), (math.sin(a) * 0.15, 0.02, 1.185), 0.050)
    p.finish_head()
    p.torso(TINT, hem=0.42, flare=0.02)
    p.scarf("#fff3da", tail=False)
    p.arms(TINT, None, 0.050)
    p.legs("#4f6a9a", "#8a4a22", loose=0.010)
    return p


def folk_girl():
    p = Person("NPC_Folk_Girl", "Deep", "#2c1c18")
    p.hair(0.86, bangs="straight")
    for s, side in ((-1, "L"), (1, "R")):
        p.on_head(ba.add_sphere("puff", 0.092, (0.205 * s, 0.05, 1.045), seg=16, rings=12), "#2c1c18", "Head")
        p.on_head(ba.add_torus("pin_tie", 0.040, 0.016, (0.150 * s, 0.03, 1.015), rot=(0, 0.9 * s, 0), major_segments=14, minor_segments=6), TINT, "Head")
    p.finish_head()
    p.torso("#fff3da", hem=0.44, flare=0.02)
    p.skirt(TINT, hem=0.23, radius=0.225, waves=9, trim="#fff3da")
    p.arms("#fff3da", TINT, 0.056)
    p.legs("#fff3da", "#c4465a")
    return p


def folk_worker():
    p = Person("NPC_Folk_Worker", "Tan", "#6b4a2e", belly=0.03)
    p.hair(0.85, bangs="none")
    p.beard(0.08, 0.10)
    p.brim_hat("#d9b56a", TINT, radius=0.36, crown=0.12, top=0.17, wave=0.012)
    p.finish_head()
    p.torso("#efe2c4", hem=0.40, flare=0.02)
    p.apron(TINT, 0.33, 0.8)
    p.arms("#efe2c4", None, 0.052)
    p.legs(TINT, "#5a3a28", loose=0.010)
    return p


PEOPLE = [lead_forest, lead_desert, lead_snow, lead_thunder, lead_swamp, lead_shadow, lead_volcano, lead_storm, lead_crystal, lead_royal,
          folk_merchant, folk_guard, folk_grandma, folk_boy, folk_girl, folk_worker]


def main():
    ba.reset_file()
    studio = ba.hero_studio()
    for maker in PEOPLE:
        kind, who = maker.__name__.split("_")
        asset_id = f"NPC_{kind.capitalize()}_{who.capitalize()}"
        if ONLY and asset_id not in ONLY:
            continue
        ba.produce_character(asset_id, "Characters/Npc", lambda: maker().build(), 3.4, 1.25, 0.72, [("Talk", (0.2,)), ("Wave", (0.45,))])
    ba.hero_studio_off(studio)
    ba.write_catalog(merge=True)
    print("NPC_OK", flush=True)


if __name__ == "__main__":
    try:
        main()
    except Exception:
        import traceback

        traceback.print_exc()
        sys.exit(1)
