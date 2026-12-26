"""Town kits for the safe floors (5, 15, ... 95): one per biome, in the materials of the dungeon around it (Blender, CPU).

Run from the repository root:
  blender --background --python asset_work/scripts/build_town.py -- asset_work/output asset_work/previews asset_work/textures [asset_id ...]

TWN_<Biome>_HouseA / _HouseB / _Stall / _Landmark / _Paver, plus shared TWN_Crates, TWN_Bench, TWN_Sign and TWN_Storm_Blades.
Fronts (doors, counters) face -Y, which is +Z in Unity, like the characters. Materials are MAT_hd_<surface> (ProjectSetup.HdLooks).
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_assets as ba  # noqa: E402
import build_props_hd as bp  # noqa: E402

ONLY = set(a for a in sys.argv[sys.argv.index("--") + 4:]) if "--" in sys.argv else set()
FOLDER = "Environment/Town"

# Preview colours; the game's looks are in ProjectSetup.HdLooks under the same names.
bp.SURFACES.update({
    "bambooband": ((0.62, 0.44, 0.22, 1), None),
    "lanternpaper": ((1.0, 0.62, 0.28, 1), None),
    "steamwood": ((0.90, 0.76, 0.52, 1), "TEX_Steamer_Wood"),
    "weave": ((0.86, 0.68, 0.38, 1), "TEX_Bamboo_Weave"),
    "doorred": ((0.66, 0.11, 0.09, 1), None),
    "window": ((1.0, 0.80, 0.42, 1), None),
    "timber": ((0.34, 0.20, 0.11, 1), None),
    "plaster": ((0.93, 0.87, 0.74, 1), None),
    "adobe": ((0.86, 0.60, 0.38, 1), None),
    "snowcap": ((0.95, 0.97, 1.0, 1), None),
    "gilt": ((0.96, 0.70, 0.24, 1), None),
    "pave_grey": ((0.55, 0.55, 0.52, 1), None),
    "pave_sand": ((0.86, 0.66, 0.44, 1), None),
    "pave_snow": ((0.8, 0.86, 0.92, 1), None),
    "pave_slate": ((0.36, 0.42, 0.48, 1), None),
    "pave_dark": ((0.24, 0.2, 0.32, 1), None),
    "pave_wood": ((0.45, 0.3, 0.18, 1), None),
    "pave_marble": ((0.92, 0.9, 0.86, 1), None),
    "copper": ((0.30, 0.62, 0.55, 1), None),
    "tile_green": ((0.24, 0.42, 0.18, 1), None),
    "tile_teal": ((0.12, 0.50, 0.52, 1), None),
    "tile_blue": ((0.16, 0.28, 0.60, 1), None),
    "tile_violet": ((0.27, 0.16, 0.42, 1), None),
    "cloth_red": ((0.78, 0.16, 0.14, 1), None),
    "cloth_orange": ((0.92, 0.48, 0.12, 1), None),
    "cloth_blue": ((0.22, 0.45, 0.80, 1), None),
    "cloth_yellow": ((0.95, 0.76, 0.20, 1), None),
    "cloth_green": ((0.35, 0.55, 0.20, 1), None),
    "cloth_violet": ((0.50, 0.28, 0.72, 1), None),
    "cloth_white": ((0.94, 0.91, 0.84, 1), None),
    "slime_glow": ((0.55, 1.0, 0.30, 1), None),
    "lava_glow": ((1.0, 0.42, 0.10, 1), None),
    "water": ((0.30, 0.66, 0.85, 1), None),
})

COUNT = [0]


def n(tag):
    COUNT[0] += 1
    return f"{tag}{COUNT[0]}"


# ---------------------------------------------------------------- pieces


def box(size, loc, key, rot=None, bevel=0.025, ao=None, uv=0.8):
    obj = ba.add_cube(n("box"), 1.0, (0, 0, 0), scale=size)
    if bevel:
        ba.bevel(obj, bevel, 1)
    obj.rotation_euler = rot or (0, 0, 0)
    obj.location = loc
    ba.apply_xform(obj)
    bp.uv_box(obj, uv)
    return bp.finish_part(obj, key, ao)


def lathe(profile, key, segments=20, wave=None, center=(0, 0), ao=None, uv=0.8):
    """Solid of revolution about Z from (radius, z) rings, bottom to top."""
    obj = ba.loft(n("lathe"), [(center[0], center[1], z) for _r, z in profile], [max(r, 0.004) for r, _z in profile], segments=segments, wave=wave)
    bp.uv_box(obj, uv)
    return bp.finish_part(obj, key, ao)


def tube(points, radius, key, segments=8, taper=None):
    obj = ba.path_tube(n("tube"), points, radius, segments, taper)
    bp.uv_box(obj, 0.6)
    return bp.finish_part(obj, key)


def ball(radius, loc, key, scale=(1, 1, 1), seg=16, rings=10):
    obj = ba.add_sphere(n("ball"), radius, loc, scale=scale, seg=seg, rings=rings)
    bp.uv_box(obj, 0.6)
    return bp.finish_part(obj, key)


def ring(radius, minor, z, key, center=(0, 0), segments=28):
    obj = ba.add_torus(n("ring"), radius, minor, (center[0], center[1], z), major_segments=segments, minor_segments=6)
    return bp.finish_part(obj, key)


def prism(radius, height, loc, key, tip=0.3, segments=6, tilt=(0, 0)):
    obj = bp.hex_prism(n("prism"), radius, height, tip=tip, segments=segments)
    obj.rotation_euler = (tilt[0], tilt[1], random.Random(COUNT[0]).uniform(0, 1))
    obj.location = loc
    ba.apply_xform(obj)
    bp.uv_box(obj, 0.8)
    return bp.finish_part(obj, key)


def gable(width, depth, base, height, key, over=0.28, thick=0.13, trim=None, sag=0.10, rows=4):
    """Two roof slabs of overlapping courses, ridge along X, with a little fairy-tale sag. The gable ends face +-X."""
    parts = []
    run = depth / 2 + over
    for side in (-1, 1):
        for r in range(rows):
            t0, t1 = r / rows, (r + 1) / rows + 0.05
            def at(t):
                return Vector((0, side * run * t, base + height * (1 - t) - sag * math.sin(math.pi * min(1, t)) * height * 0.5 - over * 0.15 * t))
            a, b = at(t0), at(min(t1, 1.04))
            mid, d = (a + b) / 2, b - a
            angle = math.atan2(d.z, d.y)
            parts.append(box((width + over * 2 - 0.03 * r, d.length, thick), (0, mid.y, mid.z + 0.03 * (rows - r) * 0.5), key, rot=(angle, 0, 0), bevel=0.03, ao=lambda co: 0.95))
    parts.append(tube([(-width / 2 - over - 0.05, 0, base + height + thick * 0.6), (0, 0, base + height + thick * 0.45), (width / 2 + over + 0.05, 0, base + height + thick * 0.6)], 0.09, trim or key, 8))
    return parts


def gable_wall(width, depth, base, height, key):
    """Triangular wall ends that close the space under a gable roof."""
    bm = bmesh.new()
    a = [bm.verts.new((x, y, z)) for x in (-width / 2, width / 2) for y, z in ((-depth / 2, base), (depth / 2, base), (0, base + height * 0.93))]
    bm.faces.new((a[0], a[2], a[1]))
    bm.faces.new((a[3], a[4], a[5]))
    bm.faces.new((a[0], a[1], a[4], a[3]))
    bm.faces.new((a[0], a[3], a[5], a[2]))
    bm.faces.new((a[1], a[2], a[5], a[4]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    obj = bp.new_object(n("gablewall"), bm)
    bp.uv_box(obj, 0.8)
    return bp.finish_part(obj, key)


def cone_roof(radius, base, height, key, bend=0.0, rows=5, segments=22):
    """Stacked shingle courses that narrow to a point; `bend` leans the tip like a witch's hat."""
    parts = []
    for r in range(rows):
        t0, t1 = r / rows, (r + 1) / rows
        r0, r1 = radius * (1 - t0) ** 1.15, radius * (1 - t1) ** 1.15
        x0, x1 = bend * t0 ** 2, bend * t1 ** 2
        z0, z1 = base + height * t0, base + height * t1
        obj = ba.loft(n("course"), [(x0, 0, z0 - 0.06), (x0, 0, z0), (x1, 0, z1 + 0.02)], [r0 + 0.02, r0 + 0.05, max(r1, 0.02)], segments=segments)
        bp.uv_box(obj, 0.8)
        parts.append(bp.finish_part(obj, key, lambda co: 0.95))
    return parts


def door(y, key="timber", width=0.82, height=1.45, x=0.0, frame="timber", z=0.0):
    """Arched door just proud of a wall whose face is at `y`, with a frame and a knob."""
    parts = []
    outline = [(-width / 2, 0)] + [(-math.cos(a) * width / 2, height - width / 2 + math.sin(a) * width / 2) for a in [k / 8 * math.pi for k in range(9)]] + [(width / 2, 0)]
    bm = bmesh.new()
    front = [bm.verts.new((x + px, y - 0.05, z + pz)) for px, pz in outline]
    back = [bm.verts.new((x + px, y + 0.10, z + pz)) for px, pz in outline]
    bm.faces.new(front)
    for i in range(len(front)):
        j = (i + 1) % len(front)
        bm.faces.new((front[i], back[i], back[j], front[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    slab = bp.new_object(n("door"), bm)
    bp.uv_box(slab, 0.5)
    parts.append(bp.finish_part(slab, key, bp.ao_height(z, z + 0.5, 0.6)))
    parts.append(tube([(x + px * 1.08, y - 0.05, z + pz + (0.03 if pz > 0.1 else 0)) for px, pz in outline], 0.065, frame, 6))
    parts.append(ball(0.05, (x + width * 0.30, y - 0.09, z + height * 0.45), "gold", seg=8, rings=6))
    parts.append(box((width + 0.35, 0.34, 0.12), (x, y - 0.20, z + 0.04), "stone"))
    return parts


def window(x, y, z, size=0.52, frame="timber", face=0.0, key="window"):
    """Glowing pane with a cross frame; `face` turns it about Z round the house centre."""
    spin = Matrix.Rotation(face, 4, "Z")
    parts = [box((size, 0.08, size * 1.1), (x, y, z), key, bevel=0.01)]
    for dx in (-size / 2, size / 2):
        parts.append(box((0.08, 0.14, size * 1.1 + 0.12), (x + dx, y - 0.02, z), frame, bevel=0.012))
    for dz in (-size * 0.55, size * 0.55):
        parts.append(box((size + 0.2, 0.15, 0.08), (x, y - 0.02, z + dz), frame, bevel=0.012))
    parts.append(box((0.04, 0.12, size), (x, y - 0.01, z), frame, bevel=0))
    parts.append(box((size, 0.12, 0.04), (x, y - 0.01, z), frame, bevel=0))
    if face:
        for part in parts:
            part.data.transform(spin)
            part.data.update()
    return parts


def chimney(x, y, base, height, key, glow=None):
    parts = [box((0.42, 0.42, height), (x, y, base + height / 2), key), box((0.54, 0.54, 0.12), (x, y, base + height), key)]
    if glow:
        parts.append(box((0.32, 0.32, 0.06), (x, y, base + height + 0.06), glow, bevel=0))
    return parts


def corner_posts(width, depth, height, key, size=0.17):
    return [box((size, size, height), (sx * width / 2, sy * depth / 2, height / 2), key, bevel=0.02) for sx in (-1, 1) for sy in (-1, 1)]


def square_walls(width, depth, height, key, base_key="stone", floor=0.0):
    ao = bp.ao_height(floor, floor + 0.9, 0.55)
    return [box((width, depth, height), (0, 0, floor + height / 2), key, ao=ao), box((width + 0.18, depth + 0.18, 0.32), (0, 0, floor + 0.12), base_key, ao=ao)]


def round_walls(radius, height, key, base_key="stone", floor=0.0, belly=0.06, segments=24):
    ao = bp.ao_height(floor, floor + 0.9, 0.55)
    return [lathe([(radius, floor), (radius + belly, floor + height * 0.45), (radius, floor + height)], key, segments, ao=ao),
            lathe([(radius + 0.12, floor - 0.02), (radius + 0.12, floor + 0.22), (radius + 0.03, floor + 0.30)], base_key, segments, ao=ao)]


def snow_on(points):
    """Pillows of snow at (x, y, z, radius)."""
    return [ball(r, (x, y, z), "snowcap", scale=(1.0, 1.0, 0.42), seg=14, rings=8) for x, y, z, r in points]


# ---------------------------------------------------------------- houses


def forest_a():
    p = round_walls(1.35, 1.9, "plaster", "rock")
    p.append(lathe([(1.45, 1.78), (2.05, 1.72), (2.12, 1.86), (2.0, 2.3), (1.55, 2.85), (0.9, 3.25), (0.02, 3.42)], "mushcap", 28, wave=lambda a, i: 0.03 * math.sin(a * 5), uv=1.6))
    p.append(lathe([(1.40, 1.70), (2.02, 1.76)], "gills", 28))
    p += door(-1.38) + window(0, -1.38, 1.05, face=1.05) + window(0, -1.38, 1.05, face=-1.05) + chimney(0.95, 0.5, 2.4, 0.95, "rock")
    return p


def forest_b():
    p = square_walls(3.0, 2.5, 1.95, "plaster", "rock") + corner_posts(3.0, 2.5, 2.0, "timber")
    p += [gable_wall(3.0, 2.5, 1.95, 1.65, "plaster")] + gable(3.0, 2.5, 1.95, 1.65, "tile_green", trim="timber")
    p += [box((3.1, 2.58, 0.13), (0, 0, 1.93), "timber"), box((0.12, 2.56, 0.12), (0.9, 0, 1.0), "timber"), box((0.12, 2.56, 0.12), (-0.9, 0, 1.0), "timber")]
    p += door(-1.27, x=-0.02) + window(-1.18, -1.28, 1.15, 0.42) + window(1.18, -1.28, 1.15, 0.42) + chimney(1.0, 0.55, 2.2, 1.55, "rock")
    return p


def desert_a():
    p = square_walls(3.0, 2.7, 2.1, "adobe", "adobe")
    p += [box((3.16, 0.2, 0.34), (0, s * 1.33, 2.2), "adobe") for s in (-1, 1)] + [box((0.2, 2.86, 0.34), (s * 1.48, 0, 2.2), "adobe") for s in (-1, 1)]
    p += round_walls(0.92, 0.6, "adobe", "adobe", floor=2.05)
    p.append(lathe([(0.98, 2.68), (0.97, 2.95), (0.78, 3.3), (0.42, 3.55), (0.05, 3.72), (0.02, 3.95)], "tile_teal", 24))
    p += [tube([(x, -1.32, 1.9), (x, -1.75, 1.9)], 0.05, "timber", 6) for x in (-1.2, -0.8, 0.8, 1.2)]
    p += door(-1.37, "tile_teal", frame="adobe") + window(-1.05, -1.38, 1.15, 0.42) + window(1.05, -1.38, 1.15, 0.42)
    return p


def desert_b():
    p = round_walls(1.05, 3.0, "adobe", "adobe", belly=-0.06)
    p += [ring(1.08, 0.07, z, "tile_teal") for z in (2.1, 2.95)]
    p.append(lathe([(1.12, 3.0), (1.22, 3.2), (1.12, 3.6), (0.75, 4.0), (0.3, 4.25), (0.05, 4.4), (0.02, 4.7)], "gilt", 24))
    # A low wing with a shade cloth beside the tower.
    p += [box((1.7, 1.9, 1.5), (1.45, 0.1, 0.75), "adobe", ao=bp.ao_height(0, 0.9, 0.55)), box((1.8, 1.0, 0.05), (1.5, -1.3, 1.55), "cloth_orange", rot=(0.22, 0, 0), bevel=0.01)]
    p += [tube([(x, -1.72, 0), (x, -1.72, 1.45)], 0.045, "timber", 6) for x in (0.72, 2.28)]
    p += door(-1.02, "tile_teal", x=0, width=0.72, frame="adobe") + window(0, -1.02, 2.45, 0.42) + window(1.5, -0.88, 0.95, 0.42)
    return p


def snow_a():
    p = [tube([(x, y, 0.16 + 0.27 * k), (-x, y, 0.16 + 0.27 * k)], 0.15, "bark", 8) for k in range(7) for x, y in ((-1.7, -1.2), (-1.7, 1.2))]
    p += [tube([(x, -1.42, 0.10 + 0.27 * k), (x, 1.42, 0.10 + 0.27 * k)], 0.15, "bark", 8) for k in range(8) for x in (-1.5, 1.5)]
    p += [box((2.9, 2.3, 1.9), (0, 0, 0.95), "timber", bevel=0), gable_wall(3.0, 2.5, 1.95, 2.0, "steamwood")]
    p += gable(3.0, 2.5, 1.95, 2.0, "snowcap", thick=0.26, over=0.38, trim="snowcap", rows=3)
    p += door(-1.36, "steamwood") + window(-1.02, -1.36, 1.15, 0.42) + window(1.02, -1.36, 1.15, 0.42) + chimney(0.95, 0.5, 2.3, 1.75, "rock")
    p += snow_on([(0.95, 0.5, 4.08, 0.34), (-1.7, -1.55, 0.02, 0.5), (1.75, -1.45, 0.02, 0.42), (1.8, 1.1, 0.02, 0.6)])
    return p


def snow_b():
    p = round_walls(1.3, 1.6, "stone", "stone")
    p += [lathe([(1.36, 1.5), (1.78, 1.5), (1.84, 1.68), (1.62, 2.15), (1.05, 2.85), (0.45, 3.5), (0.06, 3.9)], "snowcap", 24, wave=lambda a, i: 0.05 * math.sin(a * 6 + i))]
    p += [prism(0.05, 0.42, (math.cos(a) * 1.7, math.sin(a) * 1.7, 1.52), "ice", tip=0.3, tilt=(math.pi, 0)) for a in [k / 9 * math.tau for k in range(9)]]
    p += door(-1.33, "steamwood") + window(0, -1.33, 0.98, 0.44, face=1.0) + window(0, -1.33, 0.98, 0.44, face=-1.0)
    p += snow_on([(-1.45, -0.9, 0.0, 0.5), (1.4, 0.8, 0.0, 0.55)])
    return p


def rod(x, y, base, height, glow="rune"):
    return [tube([(x, y, base), (x, y, base + height)], 0.045, "copper", 8), ball(0.12, (x, y, base + height), glow, seg=12, rings=8)] + [ring(0.17 - 0.03 * k, 0.025, base + height * (0.45 + 0.17 * k), "copper", (x, y), 16) for k in range(3)]


def thunder_a():
    p = square_walls(3.0, 2.5, 2.0, "slate", "rock") + corner_posts(3.0, 2.5, 2.05, "stone", 0.26)
    p += [gable_wall(3.0, 2.5, 2.0, 1.5, "slate")] + gable(3.0, 2.5, 2.0, 1.5, "copper") + rod(-1.3, 0, 3.4, 1.1) + rod(1.3, 0, 3.4, 1.1)
    p += door(-1.27) + window(-1.0, -1.28, 1.2, 0.42) + window(1.0, -1.28, 1.2, 0.42)
    return p


def thunder_b():
    p = round_walls(1.1, 2.9, "slate", "rock", belly=-0.04) + [ring(1.12, 0.08, 1.75, "copper")]
    p += cone_roof(1.5, 2.9, 1.5, "copper", rows=4) + rod(0, 0, 4.3, 1.0)
    p += door(-1.09, width=0.74) + window(0, -1.09, 2.3, 0.42) + window(0, -1.1, 1.15, 0.38, face=1.3) + window(0, -1.1, 1.15, 0.38, face=-1.3)
    return p


def stilts(radius, height, count=6):
    return [tube([(math.cos(a) * radius * 1.12, math.sin(a) * radius * 1.12, -0.05), (math.cos(a) * radius * 0.94, math.sin(a) * radius * 0.94, height + 0.1)], 0.10, "bark", 7) for a in [(k + 0.5) / count * math.tau for k in range(count)]]


def swamp_a():
    f = 0.75
    p = stilts(1.35, f) + [lathe([(1.78, f - 0.08), (1.80, f + 0.05)], "steamwood", 22)] + round_walls(1.22, 1.6, "weave", "timber", floor=f)
    p += cone_roof(1.85, f + 1.55, 1.75, "weave", bend=0.35, rows=5)
    p += door(-1.24, z=f, height=1.3) + window(0, -1.24, f + 0.95, 0.42, face=1.05) + window(0, -1.24, f + 0.95, 0.42, face=-1.05)
    p += [box((0.8, 0.26, 0.08), (0, -1.86 - 0.24 * k, f - 0.16 - 0.24 * k), "steamwood", bevel=0.01) for k in range(3)]
    return p


def swamp_b():
    f = 0.6
    p = [tube([(x, y, -0.05), (x, y, f + 0.1)], 0.11, "bark", 7) for x in (-1.35, 0, 1.35) for y in (-1.0, 1.0)]
    p += [box((3.3, 2.7, 0.12), (0, -0.08, f), "steamwood")] + square_walls(2.7, 2.0, 1.65, "steamwood", "timber", floor=f)
    p += [gable_wall(2.7, 2.0, f + 1.65, 1.4, "steamwood")] + gable(2.7, 2.0, f + 1.65, 1.4, "tile_green", over=0.42, trim="bark", sag=0.3)
    p += door(-1.02, z=f, x=-0.5, height=1.3) + window(0.68, -1.02, f + 1.0, 0.5)
    p += [box((0.9, 0.26, 0.08), (-0.5, -1.5 - 0.24 * k, f - 0.14 - 0.2 * k), "steamwood", bevel=0.01) for k in range(3)]
    p += [ball(0.12, (1.45, -1.25, f + 1.2), "slime_glow", seg=10, rings=8), tube([(1.45, -1.25, f + 1.3), (1.45, -1.05, f + 1.75)], 0.015, "timber", 5)]
    return p


def shadow_a():
    p = square_walls(2.3, 2.2, 2.6, "obsidian", "obsidian") + corner_posts(2.3, 2.2, 2.75, "slate", 0.22)
    p += [gable_wall(2.3, 2.2, 2.6, 2.3, "obsidian")] + gable(2.3, 2.2, 2.6, 2.3, "tile_violet", over=0.22, sag=0.35)
    p += [prism(0.10, 0.75, (x, y, 2.7), "obsidian", tip=0.5) for x in (-1.15, 1.15) for y in (-1.1, 1.1)]
    p += door(-1.12, "tile_violet", frame="slate") + window(-0.72, -1.13, 1.95, 0.36, "slate", key="glyph") + window(0.72, -1.13, 1.95, 0.36, "slate", key="glyph")
    return p


def shadow_b():
    p = round_walls(0.98, 3.2, "obsidian", "slate", belly=-0.08) + [ring(1.0, 0.05, z, "glyph") for z in (1.8, 3.15)]
    p += cone_roof(1.42, 3.2, 2.3, "tile_violet", bend=0.55, rows=6)
    p += door(-0.95, "tile_violet", width=0.7, frame="slate") + window(0, -0.95, 2.5, 0.4, "slate", key="glyph")
    return p


def volcano_a():
    p = square_walls(3.1, 2.6, 2.0, "basalt", "obsidian") + corner_posts(3.1, 2.6, 2.15, "obsidian", 0.34)
    p += [box((3.4, 2.9, 0.22), (0, 0, 2.1), "obsidian"), box((2.4, 1.9, 0.5), (0, 0, 2.4), "basalt"), box((2.6, 2.1, 0.16), (0, 0, 2.7), "obsidian")]
    p += chimney(-0.75, 0.3, 2.6, 1.4, "basalt", "lava_glow") + chimney(0.75, 0.3, 2.6, 0.9, "basalt", "lava_glow")
    p += door(-1.32, "doorred", width=0.95, frame="obsidian") + window(-1.12, -1.33, 1.15, 0.42, "obsidian", key="lava_glow") + window(1.12, -1.33, 1.15, 0.42, "obsidian", key="lava_glow")
    return p


def volcano_b():
    p = [lathe([(1.62, 0), (1.66, 0.6), (1.5, 1.4), (1.12, 2.1), (0.62, 2.5)], "rock", 24, wave=lambda a, i: 0.05 * math.sin(a * 7 + i * 2), ao=bp.ao_height(0, 0.9, 0.55))]
    p += [lathe([(0.66, 2.4), (0.58, 3.0), (0.70, 3.15)], "obsidian", 16), lathe([(0.52, 3.1), (0.5, 3.18)], "lava_glow", 16)]
    p += [ring(1.60, 0.07, 0.62, "obsidian"), box((1.25, 0.8, 1.75), (0, -1.35, 0.87), "obsidian")]
    p += door(-1.76, "doorred", width=0.8, frame="basalt") + window(0, -1.58, 1.0, 0.4, "obsidian", face=1.1, key="lava_glow") + window(0, -1.58, 1.0, 0.4, "obsidian", face=-1.1, key="lava_glow")
    return p


def storm_a():
    p = square_walls(3.2, 2.5, 1.7, "stone", "slate") + [gable_wall(3.2, 2.5, 1.7, 1.55, "timber")] + gable(3.2, 2.5, 1.7, 1.55, "slate", over=0.4, trim="timber", sag=0.25)
    p += [tube([(x, -1.7, 0.02), (x, -1.45, 1.75)], 0.07, "timber", 6) for x in (-1.6, 1.6)]
    p += door(-1.27, "tile_blue") + window(-1.05, -1.28, 1.05, 0.44) + window(1.05, -1.28, 1.05, 0.44) + chimney(-1.0, 0.5, 2.0, 1.4, "slate")
    return p


def storm_b():
    p = round_walls(1.2, 2.5, "stone", "slate", belly=-0.02) + [ring(1.22, 0.07, 2.45, "timber")] + cone_roof(1.65, 2.5, 1.7, "tile_blue", rows=5)
    p += [tube([(0, 0, 4.1), (0, 0, 4.8)], 0.035, "timber", 6), box((0.62, 0.02, 0.3), (0.32, 0, 4.62), "cloth_red", bevel=0)]
    p += door(-1.2, "tile_blue", width=0.76) + window(0, -1.2, 2.0, 0.4) + window(0, -1.2, 1.1, 0.4, face=1.2) + window(0, -1.2, 1.1, 0.4, face=-1.2)
    return p


def crystal_a():
    p = square_walls(2.7, 2.5, 1.9, "marble", "slate") + corner_posts(2.7, 2.5, 2.0, "tile_violet", 0.2) + [box((2.95, 2.75, 0.16), (0, 0, 1.96), "tile_violet")]
    p += [prism(1.05, 1.9, (0, 0, 1.95), "crystal", tip=1.0)]
    p += [prism(0.32, 0.95, (x * 0.95, y * 0.85, 1.95), "crystal", tip=0.45, tilt=(-y * 0.25, x * 0.25)) for x in (-1, 1) for y in (-1, 1)]
    p += door(-1.27, "tile_violet", frame="crystal") + window(-0.88, -1.28, 1.15, 0.38) + window(0.88, -1.28, 1.15, 0.38)
    return p


def crystal_b():
    rng = random.Random(4)
    p = [lathe([(1.55, 0), (1.66, 0.7), (1.5, 1.5), (1.05, 2.15), (0.45, 2.5), (0.05, 2.58)], "slate", 24, wave=lambda a, i: 0.05 * math.sin(a * 6 + i), ao=bp.ao_height(0, 0.9, 0.55))]
    for k in range(11):
        a, up = rng.uniform(0, math.tau), rng.uniform(0.35, 1.2)
        d = Vector((math.cos(a) * math.cos(up), math.sin(a) * math.cos(up), math.sin(up)))
        if d.y < -0.55:
            continue
        obj = prism(rng.uniform(0.13, 0.24), rng.uniform(0.7, 1.15), (0, 0, 0), "crystal", tip=0.4)
        obj.data.transform(Matrix.Translation(Vector((d.x * 1.35, d.y * 1.35, 0.55 + d.z * 1.55))) @ Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4())
        p.append(obj)
    p += [box((1.2, 0.7, 1.7), (0, -1.38, 0.85), "marble")] + door(-1.74, "tile_violet", width=0.78, frame="crystal")
    p += window(0, -1.6, 1.05, 0.4, face=1.1) + window(0, -1.6, 1.05, 0.4, face=-1.1)
    return p


def royal_a():
    p = square_walls(3.2, 2.6, 2.2, "marble", "stone") + [gable_wall(3.2, 2.6, 2.2, 1.35, "marble")] + gable(3.2, 2.6, 2.2, 1.35, "tile_blue", trim="gold")
    p += [lathe([(0.17, 0), (0.17, 0.12), (0.12, 0.2), (0.11, 1.95), (0.18, 2.12)], "marble", 12, center=(x, -1.55)) for x in (-1.35, -0.75, 0.75, 1.35)]
    p += [box((3.3, 0.6, 0.16), (0, -1.5, 2.18), "gold")]
    p += door(-1.32, "tile_blue", width=0.92, frame="gold") + window(-1.05, -1.33, 1.2, 0.44, "gold") + window(1.05, -1.33, 1.2, 0.44, "gold")
    p += [ball(0.13, (s * 1.95, 0, 3.75), "gold", seg=12, rings=8) for s in (-1, 1)]
    return p


def royal_b():
    p = round_walls(1.15, 2.4, "marble", "stone", belly=0) + [ring(1.2, 0.09, 2.4, "gold")]
    p += [lathe([(0.12, 0), (0.09, 0.15), (0.09, 2.2), (0.14, 2.35)], "marble", 10, center=(math.cos(a) * 1.35, math.sin(a) * 1.35)) for a in [(k + 0.5) / 8 * math.tau for k in range(8)]]
    p += [lathe([(1.5, 2.38), (1.52, 2.5), (1.3, 2.55), (1.28, 2.9), (1.0, 3.4), (0.55, 3.75), (0.12, 3.9), (0.08, 4.1), (0.02, 4.45)], "gilt", 24)]
    p += door(-1.15, "tile_blue", width=0.72, frame="gold") + window(0, -1.15, 1.2, 0.36, "gold", face=1.18) + window(0, -1.15, 1.2, 0.36, "gold", face=-1.18)
    return p


# ---------------------------------------------------------------- stalls, landmarks, paving


def stall(main, second, goods, post="timber"):
    """Market stall: counter, four posts, a striped scalloped awning and wares."""
    p = [box((2.3, 0.75, 0.85), (0, -0.35, 0.42), "steamwood", ao=bp.ao_height(0, 0.6, 0.55)), box((2.5, 0.95, 0.09), (0, -0.38, 0.89), post)]
    p += [tube([(x, y, 0), (x, y, h)], 0.05, post, 6) for x in (-1.15, 1.15) for y, h in ((-0.85, 1.85), (0.75, 2.35))]
    for k in range(6):
        x = -1.25 + 2.5 * (k + 0.5) / 6
        key = main if k % 2 == 0 else second
        p.append(box((0.43, 2.0, 0.05), (x, -0.12, 2.12), key, rot=(0.29, 0, 0), bevel=0.01))
        p.append(lathe([(0.215, -0.02), (0.215, 0.02)], key, 12))
        flap = p[-1]
        flap.data.transform(Matrix.Translation((x, -1.09, 1.80)) @ Matrix.Rotation(math.pi / 2, 4, "X"))
    rng = random.Random(len(main) + len(goods))
    for k in range(7):
        x = -0.95 + k * 0.32
        p.append(ball(0.11 + rng.random() * 0.03, (x, -0.42 + rng.uniform(-0.18, 0.1), 1.02), goods[k % len(goods)], scale=(1, 1, 0.85), seg=10, rings=8))
    p += [box((0.55, 0.5, 0.42), (-0.7, 0.55, 0.21), "timber"), lathe([(0.24, 0), (0.29, 0.28), (0.24, 0.56)], "steamwood", 12, center=(0.7, 0.55))]
    return p


def basin(radius, key, fill, height=0.55):
    return [lathe([(radius, 0), (radius + 0.06, height * 0.8), (radius + 0.10, height), (radius - 0.14, height)], key, 28, ao=bp.ao_height(0, 0.5, 0.55)), lathe([(radius - 0.13, height + 0.005), (radius - 0.14, height + 0.012)], fill, 28)]


def lm_forest():
    """The old stump that became the village hall."""
    p = [lathe([(1.75, 0), (1.35, 0.35), (1.18, 1.1), (1.22, 2.0), (1.32, 2.45)], "bark", 26, wave=lambda a, i: (0.22 if i == 0 else 0.09) * math.sin(a * 6 + 0.6 * i), ao=bp.ao_height(0, 1.0, 0.5)), lathe([(1.24, 2.44), (1.22, 2.5)], "steamwood", 26)]
    p += cone_roof(1.75, 2.75, 1.5, "tile_green", bend=0.4, rows=5) + [tube([(math.cos(a) * 1.05, math.sin(a) * 1.05, 2.4), (math.cos(a) * 1.05, math.sin(a) * 1.05, 2.85)], 0.09, "timber", 6) for a in [k / 6 * math.tau for k in range(6)]]
    p += door(-1.2, width=0.8) + window(0, -1.2, 1.35, 0.4, face=1.1) + window(0, -1.2, 1.35, 0.4, face=-1.1)
    for x, y, s in ((1.5, -0.7, 1.0), (1.75, -0.4, 0.7), (-1.6, -0.6, 0.85)):
        p += [lathe([(0.10 * s, 0), (0.07 * s, 0.45 * s)], "mushstem", 10, center=(x, y)), lathe([(0.34 * s, 0.42 * s), (0.30 * s, 0.55 * s), (0.16 * s, 0.68 * s), (0.02, 0.72 * s)], "mushcap", 16, center=(x, y))]
    return p


def lm_desert():
    p = basin(1.55, "adobe", "water") + [lathe([(0.36, 0.3), (0.32, 0.7), (0.24, 2.5)], "stone", 4), lathe([(0.27, 2.5), (0.02, 3.0)], "gilt", 4)]
    p += [ring(1.62, 0.05, 0.34, "tile_teal")]
    for a in (0.7, 2.5, 4.4):
        x, y = math.cos(a) * 1.95, math.sin(a) * 1.95
        lean = Vector((math.cos(a), math.sin(a), 0)) * 0.35
        top = Vector((x, y, 2.5)) + lean
        p.append(tube([(x, y, 0), (x + lean.x * 0.4, y + lean.y * 0.4, 1.3), tuple(top)], 0.12, "bark", 8, taper=lambda t: 1.1 - 0.4 * t))
        for k in range(7):
            b = k / 7 * math.tau
            d = Vector((math.cos(b), math.sin(b), 0))
            p.append(tube([tuple(top), tuple(top + d * 0.45 + Vector((0, 0, 0.18))), tuple(top + d * 0.95 + Vector((0, 0, -0.18)))], 0.10, "tile_green", 5, taper=lambda t: 0.5 + 1.2 * math.sin(math.pi * min(1, t + 0.12)) if t < 1 else 0.1))
    return p


def lm_snow():
    p = [ball(0.24, (math.cos(a) * 1.05, math.sin(a) * 1.05, 0.10), "rock", scale=(1, 1, 0.75), seg=10, rings=8) for a in [k / 11 * math.tau for k in range(11)]]
    p += [tube([(math.cos(a) * 0.75, math.sin(a) * 0.75, 0.06), (math.cos(a) * 0.08, math.sin(a) * 0.08, 1.05)], 0.11, "bark", 7) for a in [k / 6 * math.tau for k in range(6)]]
    p += [lathe([(0.40, 0.1), (0.46, 0.45), (0.28, 0.95), (0.03, 1.65)], "lava_glow", 10, wave=lambda a, i: 0.08 * math.sin(a * 3 + i)), lathe([(0.25, 0.3), (0.26, 0.7), (0.02, 1.25)], "window", 8)]
    p += [prism(0.24, h, (x, y, -0.05), "ice", tip=0.6, tilt=(-y * 0.08, x * 0.08)) for x, y, h in ((1.75, 1.0, 2.3), (2.05, 0.55, 1.4), (-1.7, 1.1, 2.0), (-2.0, 0.6, 1.2))]
    p += [tube([(x, -1.75 * s, 0.24), (-x, -1.75 * s, 0.24)], 0.2, "bark", 8) for x, s in ((-0.8, 1),)]
    return p


def lm_thunder():
    p = [lathe([(1.35, 0), (1.35, 0.3), (1.1, 0.34), (1.1, 0.6), (0.85, 0.64)], "slate", 8)]
    p += [tube([(math.cos(a) * 0.75, math.sin(a) * 0.75, 0.5), (math.cos(a) * 0.22, math.sin(a) * 0.22, 3.4)], 0.08, "copper", 7) for a in [(k + 0.5) / 4 * math.tau for k in range(4)]]
    p += [ring(0.66 - 0.11 * k, 0.07, 1.15 + 0.55 * k, "copper") for k in range(5)] + [ball(0.48, (0, 0, 3.85), "rune", seg=20, rings=14), ring(0.62, 0.05, 3.85, "copper")]
    return p


def lm_swamp():
    p = [lathe([(0.55, 0.32), (1.05, 0.5), (1.22, 0.95), (1.12, 1.4), (0.98, 1.55), (1.10, 1.68), (0.92, 1.68)], "obsidian", 26), lathe([(0.95, 1.58), (0.94, 1.60)], "slime_glow", 26)]
    p += [ball(r, (x, y, 1.62), "slime_glow", seg=12, rings=8) for x, y, r in ((0.3, -0.3, 0.2), (-0.35, 0.1, 0.14), (0.1, 0.45, 0.11))]
    p += [tube([(math.cos(a) * 1.0, math.sin(a) * 1.0, 0.02), (-math.cos(a) * 0.5, -math.sin(a) * 0.5, 0.18)], 0.12, "bark", 7) for a in [k / 6 * math.tau for k in range(6)]]
    p += [tube([(0.5, 0.2, 1.2), (1.35, 0.6, 2.9)], 0.05, "timber", 6)]
    p += [tube([(x, 1.7, 0), (x * 0.92, 1.7, 3.0)], 0.09, "bark", 7) for x in (-1.5, 1.5)] + [tube([(-1.7, 1.7, 2.85), (0, 1.7, 2.98), (1.7, 1.7, 2.85)], 0.08, "bark", 7)]
    p += [ball(0.15, (x, 1.7, 2.45), "slime_glow", seg=10, rings=8) for x in (-0.9, 0, 0.9)]
    return p


def lm_shadow():
    p = [lathe([(1.5, 0), (1.5, 0.22), (1.25, 0.26), (1.25, 0.45)], "slate", 8)]
    arc = [(math.cos(a) * 1.35, 0, 2.0 + math.sin(a) * 1.35) for a in [math.radians(-62 + k * 304 / 26 + 0) for k in range(27)]]
    p += [tube(arc, 0.24, "obsidian", 10, taper=lambda t: 0.25 + 0.95 * math.sin(math.pi * t)), tube([(x * 0.86, -0.12, 2.0 + (z - 2.0) * 0.86) for x, _y, z in arc[3:-3]], 0.05, "glyph", 6)]
    p += [ball(0.34, (0, 0, 2.0), "glyph", seg=18, rings=12)] + [prism(0.14, 1.1, (x, y, 0.2), "obsidian", tip=0.5) for x in (-1.05, 1.05) for y in (-0.6, 0.6)]
    return p


def lm_volcano():
    p = basin(1.5, "obsidian", "lava_glow", 0.6) + [lathe([(0.62, 0.3), (0.5, 1.15), (0.6, 1.25)], "basalt", 8)]
    p += [box((0.62, 0.42, 0.18), (0, 0, 1.32), "slate"), box((0.36, 0.28, 0.34), (0, 0, 1.52), "slate"), box((1.15, 0.46, 0.3), (0, 0, 1.82), "slate"), lathe([(0.17, 0), (0.02, 0.5)], "slate", 10)]
    p[-1].data.transform(Matrix.Translation((0.55, 0, 1.85)) @ Matrix.Rotation(math.pi / 2, 4, "Y"))
    p += [tube([(-0.25, -0.1, 2.0), (0.35, 0.15, 2.75)], 0.05, "timber", 6), box((0.34, 0.24, 0.24), (-0.25, -0.1, 2.08), "gold", rot=(0, 0.6, 0.2))]
    p += [prism(0.26, h, (math.cos(a) * 1.85, math.sin(a) * 1.85, -0.05), "basalt", tip=0.12) for a, h in ((0.8, 1.7), (1.25, 1.1), (2.3, 1.5), (2.75, 0.9))]
    return p


def lm_storm():
    """Windmill tower; the sails are TWN_Storm_Blades, turned by the game."""
    p = [lathe([(1.45, 0), (1.25, 1.6), (1.02, 3.3)], "stone", 10, ao=bp.ao_height(0, 1.0, 0.55)), ring(1.28, 0.08, 1.6, "timber", segments=10), lathe([(1.22, 3.25), (1.24, 3.4), (0.9, 3.95), (0.35, 4.35), (0.02, 4.45)], "tile_blue", 16)]
    p += [tube([(0, -0.6, 3.55), (0, -1.45, 3.55)], 0.11, "timber", 8)] + door(-1.36, "tile_blue", width=0.8) + window(0, -1.12, 2.45, 0.42)
    return p


def blades():
    """Four sails round the origin, turning about Y."""
    p = [ball(0.2, (0, -0.05, 0), "timber", seg=12, rings=8)]
    for k in range(4):
        spin = Matrix.Rotation(k * math.pi / 2, 4, "Y")
        arm = [box((0.09, 0.09, 2.3), (0, 0, 1.15), "timber", bevel=0), box((0.55, 0.03, 1.65), (0.28, 0.02, 1.42), "cloth_white", bevel=0)]
        arm += [box((0.6, 0.06, 0.05), (0.28, 0, z), "timber", bevel=0) for z in (0.6, 1.15, 1.7, 2.25)]
        for part in arm:
            part.data.transform(spin)
            part.data.update()
        p += arm
    return p


def lm_crystal():
    p = [lathe([(1.5, 0), (1.5, 0.25), (1.2, 0.3), (1.15, 0.6), (0.95, 0.66)], "marble", 6), ring(1.22, 0.05, 0.45, "gold", segments=6)]
    p += [prism(0.55, 3.2, (0, 0, 0.55), "crystal", tip=0.9)] + [prism(0.26, h, (math.cos(a) * 0.55, math.sin(a) * 0.55, 0.5), "crystal", tip=0.45, tilt=(-math.sin(a) * 0.3, math.cos(a) * 0.3)) for a, h in ((0.3, 1.6), (1.6, 1.3), (2.8, 1.8), (4.1, 1.2), (5.3, 1.5))]
    return p


def lm_royal():
    """Fountain with a golden dumpling on top."""
    p = basin(1.75, "marble", "water") + [ring(1.86, 0.05, 0.5, "gold"), lathe([(0.3, 0.3), (0.2, 0.7), (0.18, 1.3), (0.85, 1.6), (0.9, 1.7), (0.75, 1.7)], "marble", 24), lathe([(0.76, 1.66), (0.75, 1.68)], "water", 24)]
    p += [lathe([(0.14, 1.5), (0.16, 1.95)], "marble", 12), lathe([(0.30, 1.92), (0.52, 2.1), (0.55, 2.3), (0.42, 2.55), (0.18, 2.72), (0.07, 2.8), (0.10, 2.88), (0.02, 2.94)], "gilt", 24, wave=lambda a, i: 0.02 * math.sin(a * 10) * (2 <= i <= 4))]
    p += [tube([(math.cos(a) * 0.8, math.sin(a) * 0.8, 1.68), (math.cos(a) * 1.15, math.sin(a) * 1.15, 1.5), (math.cos(a) * 1.35, math.sin(a) * 1.35, 0.55)], 0.05, "water", 6) for a in [k / 6 * math.tau for k in range(6)]]
    return p


def paver(key, seed):
    """4 x 4 m of loose flagstones that thin out toward the edge, so tiles overlap into a worn street."""
    rng = random.Random(seed)
    p = []
    for i in range(6):
        for j in range(6):
            x, y = (i - 2.5) * 0.68 + rng.uniform(-0.1, 0.1) + 0.3 * (j % 2 - 0.5), (j - 2.5) * 0.68 + rng.uniform(-0.1, 0.1)
            if max(abs(x), abs(y)) > 1.6 and rng.random() < 0.45:
                continue
            r = rng.uniform(0.27, 0.36)
            sides = rng.choice((5, 6, 7))
            turn = rng.uniform(0, 1)
            h = rng.uniform(0.025, 0.05)
            obj = ba.loft(n("flag"), [(x, y, -0.03), (x, y, h * 0.6), (x, y, h)], [r, r, r * 0.86], segments=sides, cap_start=False, wave=lambda a, _i: 0.05 * math.sin(a * 2 + turn * 6))
            bp.uv_box(obj, 0.9, (rng.random(), rng.random()))
            shade = rng.uniform(0.72, 1.0)
            p.append(bp.finish_part(obj, key, lambda co, s=shade: s))
    return p


def feast():
    """The long table of the last scene, head to the north: cloth, steamers full of buns, bowls and candles."""
    rng = random.Random(100)
    p = [box((1.9, 9.0, 0.10), (0, 0, 0.62), "steamwood"), box((1.55, 9.15, 0.03), (0, 0, 0.685), "cloth_white", bevel=0.01), box((0.62, 9.2, 0.035), (0, 0, 0.69), "cloth_red", bevel=0.01)]
    p += [box((1.55, 0.03, 0.42), (0, s * 4.56, 0.48), "cloth_white", bevel=0.01) for s in (-1, 1)] + [box((0.14, 0.14, 0.6), (x, y, 0.3), "timber") for x in (-0.8, 0.8) for y in (-4.1, -1.4, 1.4, 4.1)]
    for k in range(6):
        y, x = -3.9 + k * 1.55, 0.0
        tall = 1 + k % 2
        for t in range(tall):
            z = 0.70 + t * 0.20
            p += [lathe([(0.36, z), (0.37, z + 0.19)], "steamwood", 20, center=(x, y)), ring(0.37, 0.018, z + 0.10, "bambooband", (x, y), 20)]
        z = 0.70 + tall * 0.20
        p.append(lathe([(0.33, z - 0.02), (0.33, z)], "weave", 20, center=(x, y)))
        for a in range(5):
            bx, by = x + math.cos(a * math.tau / 5) * 0.19, y + math.sin(a * math.tau / 5) * 0.19
            p += [ball(0.105, (bx, by, z + 0.05), "cloth_white", scale=(1, 1, 0.8), seg=12, rings=8), ball(0.02, (bx, by, z + 0.135), "cloth_white", seg=6, rings=4)]
    for k in range(6):
        y = -4.2 + k * 1.65
        for s in (-1, 1):
            p += [lathe([(0.09, 0.70), (0.16, 0.76), (0.17, 0.80)], ("tile_blue", "cloth_red", "tile_teal")[k % 3], 14, center=(s * 0.62, y)), lathe([(0.15, 0.785), (0.14, 0.79)], ("cloth_yellow", "tile_green", "cloth_orange")[(k + 1) % 3], 14, center=(s * 0.62, y))]
            p.append(ball(0.07, (s * (0.42 + rng.random() * 0.1), y + 0.5, 0.75), ("cloth_red", "cloth_orange", "tile_green")[k % 3], seg=10, rings=6))
    for y in (-3.1, 0.0, 3.1):
        for s in (-1, 1):
            p += [lathe([(0.05, 0.70), (0.045, 0.95)], "cloth_white", 8, center=(s * 0.45, y)), lathe([(0.028, 0.96), (0.035, 1.0), (0.004, 1.09)], "window", 8, center=(s * 0.45, y))]
    # The seat of honour, high enough for someone round and small.
    p += [box((0.8, 0.7, 0.55), (0, 5.2, 0.27), "timber"), box((0.7, 0.6, 0.10), (0, 5.2, 0.52), "cloth_red", bevel=0.04), box((0.8, 0.10, 1.25), (0, 5.6, 0.62), "timber"), ball(0.10, (0, 5.6, 1.32), "gilt", seg=12, rings=8)]
    # A lantern garland overhead.
    p += [tube([(s * 2.75, y, 0), (s * 2.75, y, 4.1)], 0.06, "timber", 7) for s in (-1, 1) for y in (-4.4, 0.0, 4.4)]
    for y in (-4.4, 0.0, 4.4):
        rope = [(x, y, 4.1 - 0.4 * (1 - (x / 2.75) ** 2)) for x in [-2.75 + k * 0.55 for k in range(11)]]
        p.append(tube(rope, 0.018, "timber", 5))
        p += [ball(0.15, (x, y, z - 0.18), "lanternpaper", scale=(1, 1, 0.9), seg=12, rings=8) for x, _y, z in rope[1:-1:2]]
    return p


def crates():
    p = [box((0.7, 0.7, 0.7), (0, 0, 0.35), "steamwood"), box((0.55, 0.55, 0.55), (0.72, 0.1, 0.275), "steamwood", rot=(0, 0, 0.3)), box((0.5, 0.5, 0.5), (0.12, 0.02, 0.95), "steamwood", rot=(0, 0, 0.5))]
    p += [box((0.76, 0.06, 0.09), (0, -0.35, z), "timber", bevel=0) for z in (0.08, 0.62)]
    p += [lathe([(0.27, 0), (0.34, 0.4), (0.27, 0.8)], "timber", 14, center=(-0.72, 0.1))] + [ring(r, 0.025, z, "slate", (-0.72, 0.1), 16) for r, z in ((0.32, 0.2), (0.32, 0.6))]
    return p


def bench():
    return [box((1.6, 0.42, 0.08), (0, 0, 0.46), "steamwood"), box((1.6, 0.07, 0.34), (0, 0.2, 0.8), "steamwood", rot=(-0.12, 0, 0))] + [box((0.1, 0.4, 0.46), (x, 0, 0.23), "timber") for x in (-0.62, 0.62)] + [box((0.08, 0.08, 0.6), (x, 0.2, 0.68), "timber", bevel=0.01) for x in (-0.62, 0.62)]


def sign():
    p = [tube([(0, 0, 0), (0, 0, 2.0)], 0.07, "timber", 8), lathe([(0.12, 1.98), (0.02, 2.14)], "timber", 8)]
    p += [box((0.95, 0.07, 0.26), (0.36, -0.06, 1.65), "steamwood", rot=(0, 0.05, 0)), box((0.85, 0.07, 0.24), (-0.32, -0.06, 1.28), "steamwood", rot=(0, -0.06, 0))]
    return p


HOUSES = {
    "Forest": (forest_a, forest_b, lm_forest, "pave_grey", ("cloth_red", "cloth_white", ("mushcap", "tile_green", "cloth_yellow"))),
    "Desert": (desert_a, desert_b, lm_desert, "pave_sand", ("cloth_orange", "cloth_white", ("cloth_yellow", "cactus", "cloth_red"))),
    "Snow": (snow_a, snow_b, lm_snow, "pave_snow", ("cloth_blue", "cloth_white", ("snowcap", "cloth_red", "ice"))),
    "Thunder": (thunder_a, thunder_b, lm_thunder, "pave_slate", ("cloth_yellow", "copper", ("rune", "copper", "gold"))),
    "Swamp": (swamp_a, swamp_b, lm_swamp, "pave_wood", ("cloth_green", "weave", ("slime_glow", "mushcap", "tile_green"))),
    "Shadow": (shadow_a, shadow_b, lm_shadow, "pave_dark", ("cloth_violet", "obsidian", ("glyph", "cloth_violet", "obsidian"))),
    "Volcano": (volcano_a, volcano_b, lm_volcano, "pave_dark", ("cloth_red", "obsidian", ("lava_glow", "gold", "slate"))),
    "Storm": (storm_a, storm_b, lm_storm, "pave_grey", ("cloth_blue", "cloth_yellow", ("cloth_white", "tile_blue", "gold"))),
    "Crystal": (crystal_a, crystal_b, lm_crystal, "pave_marble", ("cloth_violet", "cloth_white", ("crystal", "ice", "gold"))),
    "Royal": (royal_a, royal_b, lm_royal, "pave_marble", ("cloth_yellow", "tile_blue", ("gold", "cloth_red", "cloth_white"))),
}


def assets():
    for index, (biome, (house_a, house_b, landmark, pave, (main, second, goods))) in enumerate(HOUSES.items()):
        yield f"TWN_{biome}_HouseA", house_a, 11.0, 4.6, 1.9
        yield f"TWN_{biome}_HouseB", house_b, 11.0, 4.6, 2.1
        yield f"TWN_{biome}_Landmark", landmark, 11.0, 5.0, 1.8
        yield f"TWN_{biome}_Stall", lambda m=main, s=second, g=goods: stall(m, s, g), 6.5, 3.0, 1.1
        yield f"TWN_{biome}_Paver", lambda k=pave, s=index: paver(k, 40 + s), 7.0, 5.0, 0.0
    yield "TWN_Storm_Blades", blades, 8.0, 0.5, 0.0
    yield "TWN_Feast", feast, 14.0, 6.0, 0.8
    yield "TWN_Crates", crates, 4.0, 2.0, 0.5
    yield "TWN_Bench", bench, 4.0, 2.0, 0.5
    yield "TWN_Sign", sign, 4.6, 1.8, 1.0


def main():
    ba.reset_file()
    studio = ba.hero_studio()
    for asset_id, builder, distance, height, target_z in assets():
        if ONLY and asset_id not in ONLY:
            continue
        bp.export(asset_id, FOLDER, bp.join(builder(), asset_id), distance, height, target_z)
    ba.hero_studio_off(studio)
    ba.write_catalog(merge=True)
    print("TOWN_OK", flush=True)


if __name__ == "__main__":
    try:
        main()
    except Exception:
        import traceback

        traceback.print_exc()
        sys.exit(1)
