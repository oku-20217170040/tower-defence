"""Doga (3D): agac, kaya, cali, cicek, cimen, dag, ucurum, krater.

Konsept: yaz vadisi / cam ormani. Low-poly toon; renkler yalnizca palet.
Cikti: tools/blender/out3d/<grup>/<ad>.fbx (kontur kabugu gomulu, tek malzeme,
palet UV). 1 birim = 1 hucre; origin = zemin merkezi, taban z = 0.
Ucgen butceleri spec 4 tablosundan, kontur kabugu DAHIL (export_fbx'te
assert_budget ile zorlanir). Yukseklik tavani: agac <= 1.6, kaya <= 0.9.

Kontur: agac, kaya, cali, dag, ucurum kabuklu. Cicek, cimen ve krater
kontursuz (alt-santimetre ince / yere yatik; butce zaten dar, kabuk
yarisini yerdi). Koleksiyonlar: N3_<ad>.

Calistir: fl_lib.open_library(); nature.build_3d(); fl_lib.save_library()
"""
import math
import random

import bmesh
import bpy

import fl_lib as fl


# ------------------------------------------------------------ ilkeller

def _mk(c, name, bm, keys, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    for k in keys:
        me.materials.append(fl.toon(k))
    ob = bpy.data.objects.new(name, me)
    c.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = rot
    ob.scale = scale
    return ob


def lathe(c, name, rings, keys, n=7, jit=0.0, seed=0, loc=(0, 0, 0), rot=(0, 0, 0),
          scale=(1, 1, 1), spin=None, top_off=(0.0, 0.0), cap=False, cap_bottom=False):
    """Halka halka devrim yuzeyi. rings = [(yaricap, z), ...]; son yaricap 0
    ise tek tepe noktasi. keys[i] = i. ve i+1. halka arasi bant rengi (apex
    yelpazesi dahil). cap: son halka (yaricap > 0) icin ust kapak (keys[-1]).
    cap_bottom: ilk halkayi kapat. jit: yaricap/yukseklik rastgeleligi."""
    rng = random.Random(seed)
    a0 = rng.uniform(0, 6.2832) if spin is None else spin
    bm = bmesh.new()
    rows = []
    for ri, (r, z) in enumerate(rings):
        if r <= 1e-6:
            ox, oy = top_off
            rows.append([bm.verts.new((ox, oy, z))])
            continue
        row = []
        for i in range(n):
            a = a0 + 2 * math.pi * i / n
            rr = r * (1.0 + rng.uniform(-jit, jit))
            zz = z + (rng.uniform(-jit, jit) * 0.25 if ri > 0 else 0.0)
            row.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, zz)))
        rows.append(row)
    km = {}

    def key_idx(k):
        if k not in km:
            km[k] = len(km)
        return km[k]

    for gi in range(len(rows) - 1):
        lo, hi = rows[gi], rows[gi + 1]
        ki = key_idx(keys[gi])
        for i in range(n):
            j = (i + 1) % n
            if len(hi) == 1:
                f = bm.faces.new((lo[i], lo[j], hi[0]))
            else:
                f = bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
            f.material_index = ki
    if cap and len(rows[-1]) > 1:
        f = bm.faces.new(rows[-1])
        f.material_index = key_idx(keys[-1])
    if cap_bottom:
        f = bm.faces.new(list(reversed(rows[0])))
        f.material_index = key_idx(keys[0])
    return _mk(c, name, bm, sorted(km, key=km.get), loc, rot, scale)


def frustum(c, name, r1, r2, h, key, loc=(0, 0, 0), n=6, jit=0.0, seed=0,
            cap_bottom=False, rot=(0, 0, 0), scale=(1, 1, 1), spin=None):
    """Kesik koni / prizma (r2 = 0 -> koni). Taban z=0'da, obje origin'i tabanda."""
    return lathe(c, name, [(r1, 0.0), (r2, h)], [key], n=n, jit=jit, seed=seed,
                 loc=loc, rot=rot, scale=scale, spin=spin,
                 cap=r2 > 0, cap_bottom=cap_bottom)


def blob(c, name, r, loc, key, scale=(1, 1, 1), subdiv=1, jit=0.0, seed=0, octa=False):
    """Yumusak top: icosphere subdiv 1 = 20 ucgen, 2 = 80. octa: 8 ucgen."""
    rng = random.Random(seed)
    bm = bmesh.new()
    if octa:
        bmesh.ops.create_uvsphere(bm, u_segments=4, v_segments=2, radius=r)
    else:
        bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=r)
    for v in bm.verts:
        v.co *= 1.0 + rng.uniform(-jit, jit)
    return _mk(c, name, bm, [key], loc, (0, 0, rng.uniform(0, 6.28)), scale)


# ---------------------------------------------------------------- agac

def tree_small(c):
    frustum(c, "trunk", 0.075, 0.05, 0.48, "bark", n=5, seed=1)
    blob(c, "crown", 0.33, (0, 0, 0.70), "leaf", (1.0, 1.0, 0.85), subdiv=2, jit=0.07, seed=2)
    blob(c, "side", 0.20, (0.20, 0.08, 0.55), "leaf_dark", subdiv=1, jit=0.1, seed=3)
    blob(c, "top", 0.18, (-0.10, -0.10, 0.88), "leaf_light", subdiv=1, jit=0.1, seed=4)


def tree_large(c):
    frustum(c, "trunk", 0.10, 0.06, 0.78, "bark", n=6, seed=5)
    blob(c, "crown", 0.38, (0, 0, 1.00), "leaf_dark", (1.0, 1.0, 0.85), subdiv=2, jit=0.07, seed=6)
    blob(c, "b1", 0.26, (0.24, 0.08, 1.10), "leaf", subdiv=1, jit=0.1, seed=7)
    blob(c, "b2", 0.24, (-0.22, -0.12, 1.14), "leaf", subdiv=1, jit=0.1, seed=8)
    blob(c, "top", 0.21, (0.02, 0.04, 1.33), "leaf_light", subdiv=1, jit=0.1, seed=9)


def tree_pine(c):
    frustum(c, "trunk", 0.07, 0.05, 0.30, "bark", n=5, seed=10)
    tiers = [(0.44, 0.16, 0.52, "leaf_dark"), (0.37, 0.43, 0.48, "leaf_dark"),
             (0.30, 0.70, 0.44, "leaf"), (0.23, 0.96, 0.40, "leaf"),
             (0.15, 1.20, 0.36, "leaf_light")]
    for i, (r, z, h, k) in enumerate(tiers):
        frustum(c, "tier%d" % i, r, 0.0, h, k, loc=(0, 0, z), n=8, jit=0.08,
                seed=20 + i, spin=0.45 * i)


# ---------------------------------------------------------------- kaya

def rock_small(c):
    blob(c, "main", 0.30, (0, 0, 0.17), "stone", (1.1, 0.9, 0.62), subdiv=1, jit=0.14, seed=31)
    blob(c, "p1", 0.12, (0.30, 0.12, 0.08), "stone_dark", (1, 1, 0.65), subdiv=1, jit=0.15, seed=32)
    blob(c, "p2", 0.09, (-0.22, -0.26, 0.07), "stone_light", (1, 1, 0.65), subdiv=1, jit=0.15, seed=33)


def rock_large(c):
    blob(c, "main", 0.40, (0.02, 0.0, 0.26), "stone", (1.15, 0.95, 0.75), subdiv=1, jit=0.22, seed=41)
    blob(c, "m2", 0.30, (-0.20, 0.14, 0.22), "stone_dark", (1.0, 1.0, 0.8), subdiv=1, jit=0.22, seed=44)
    blob(c, "m3", 0.26, (0.22, -0.20, 0.17), "stone_light", (1.0, 1.0, 0.8), subdiv=1, jit=0.22, seed=45)
    blob(c, "p1", 0.16, (0.40, 0.24, 0.10), "stone_dark", (1, 1, 0.7), subdiv=1, jit=0.2, seed=42)


def rock_flat(c):
    frustum(c, "slab_a", 0.46, 0.38, 0.14, "stone_dark", n=7, jit=0.14, seed=51)
    frustum(c, "slab_b", 0.36, 0.26, 0.12, "stone", loc=(0.05, -0.04, 0.13), n=7, jit=0.14,
            seed=52)
    blob(c, "p1", 0.11, (0.42, 0.20, 0.05), "stone_light", (1, 1, 0.6), subdiv=1, jit=0.15, seed=53)


# ---------------------------------------------------------------- cali

def bush_a(c):
    blob(c, "main", 0.24, (0, 0, 0.17), "leaf", (1.25, 1.0, 0.8), jit=0.1, seed=61)
    blob(c, "b", 0.17, (0.22, 0.12, 0.12), "leaf_dark", jit=0.1, seed=62)
    blob(c, "t", 0.15, (-0.14, -0.04, 0.27), "leaf_light", jit=0.1, seed=63)


def bush_b(c):
    blob(c, "main", 0.20, (0, 0, 0.24), "leaf_dark", (1.0, 1.0, 1.25), jit=0.1, seed=64)
    blob(c, "b", 0.16, (0.17, -0.06, 0.14), "leaf", jit=0.1, seed=65)
    blob(c, "t", 0.13, (-0.08, 0.10, 0.40), "leaf_light", jit=0.1, seed=66)


def bush_c(c):
    blob(c, "main", 0.22, (0, 0, 0.16), "leaf_dark", (1.3, 1.0, 0.8), jit=0.1, seed=67)
    blob(c, "b", 0.17, (0.14, 0.12, 0.26), "leaf", jit=0.1, seed=68)
    blob(c, "berry1", 0.045, (0.20, -0.10, 0.26), "flower_a", octa=True)
    blob(c, "berry2", 0.045, (-0.10, 0.18, 0.18), "flower_a", octa=True)


# --------------------------------------------------------------- cicek

def _flower(c, tag, x, y, h, head, tilt, seed, r=0.085):
    frustum(c, tag + "_s", 0.02, 0.012, h, "leaf_dark", loc=(x, y, 0), n=3, seed=seed,
            rot=(tilt[0], tilt[1], 0))
    tx = x + math.sin(tilt[1]) * h
    ty = y - math.sin(tilt[0]) * h
    frustum(c, tag + "_h", r, 0.03, 0.045, head, loc=(tx, ty, h * math.cos(max(abs(tilt[0]), abs(tilt[1])))),
            n=5, seed=seed + 1, spin=0.3 * seed, rot=(tilt[0] * 0.5, tilt[1] * 0.5, 0))


def flower_a(c):
    _flower(c, "a", 0.0, 0.0, 0.22, "flower_a", (0.1, 0.05), 71)
    _flower(c, "b", 0.14, 0.10, 0.16, "flower_a", (-0.1, 0.12), 73)
    _flower(c, "c", -0.12, 0.08, 0.19, "flower_a", (0.0, -0.14), 74)


def flower_b(c):
    _flower(c, "a", 0.0, 0.0, 0.20, "flower_b", (0.05, -0.1), 75)
    _flower(c, "b", -0.14, 0.12, 0.25, "flower_b", (0.12, -0.05), 77)
    _flower(c, "c", 0.13, -0.09, 0.15, "flower_b", (-0.1, 0.1), 78)


def flower_c(c):
    _flower(c, "a", 0.0, 0.0, 0.24, "snow", (0.0, 0.1), 79, r=0.08)
    _flower(c, "b", 0.15, -0.08, 0.17, "flower_a", (0.1, -0.1), 81, r=0.08)
    _flower(c, "c", -0.12, 0.10, 0.20, "flower_b", (-0.08, 0.0), 82, r=0.08)


# --------------------------------------------------------------- cimen

def _tuft(c, blades, seed):
    rng = random.Random(seed)
    for i, (r, h, key) in enumerate(blades):
        a = 2 * math.pi * i / len(blades) + rng.uniform(-0.3, 0.3)
        d = rng.uniform(0.02, 0.09)
        tilt = rng.uniform(0.12, 0.38)
        frustum(c, "bl%d" % i, r, 0.0, h, key, loc=(math.cos(a) * d, math.sin(a) * d, 0),
                n=3, seed=seed + i, rot=(-math.sin(a) * tilt, math.cos(a) * tilt, 0))


def grass_a(c):
    _tuft(c, [(0.05, 0.28, "grass"), (0.045, 0.20, "grass_light"), (0.05, 0.34, "grass"),
              (0.045, 0.18, "grass_dark"), (0.05, 0.26, "grass_light"), (0.045, 0.23, "grass"),
              (0.045, 0.16, "grass_dark"), (0.05, 0.30, "grass_light"), (0.04, 0.21, "grass"),
              (0.04, 0.15, "grass_dark")], 91)


def grass_b(c):
    _tuft(c, [(0.055, 0.40, "grass_light"), (0.05, 0.30, "grass"), (0.055, 0.44, "grass_light"),
              (0.045, 0.24, "grass_dark"), (0.05, 0.34, "grass"), (0.045, 0.27, "grass_light"),
              (0.045, 0.21, "grass_dark"), (0.05, 0.36, "grass")], 95)


# ----------------------------------------------------------------- dag

def _peak(c, name, cx, cy, r, h, keys, seed, n=9):
    fr = [(1.0, 0.0), (0.76, 0.30), (0.48, 0.62), (0.25, 0.86), (0.0, 1.0)]
    rings = [(r * a, h * b) for a, b in fr]
    lathe(c, name, rings, keys, n=n, jit=0.16, seed=seed, loc=(cx, cy, 0),
          top_off=(r * 0.05, -r * 0.04))


def _mini_pine(c, tag, x, y, s, seed):
    """Etek cami: 3 kat sivri koni (~20 ucgen)."""
    s *= 1.7
    for i, (r, z, h, k) in enumerate(((0.17, 0.0, 0.34, "leaf_dark"), (0.13, 0.17, 0.30, "leaf"),
                                      (0.085, 0.34, 0.26, "leaf_light"))):
        frustum(c, "%s_t%d" % (tag, i), r * s, 0.0, h * s, k, loc=(x, y, z * s), n=6, jit=0.08,
                seed=seed + i, spin=0.5 * i)


def _pine_grove(c, tag, pts, seed):
    for i, (x, y, s) in enumerate(pts):
        _mini_pine(c, "%s%d" % (tag, i), x, y, s, seed + 7 * i)


# Dag: 3 derinlik katmani (arka uzun-koyu, orta, on alcak-yesil) + etekte cam
# kumesi; kontursuz, tepede kar. Silueti katmanlar kirar (hava perspektifi).
def mountain_a(c):
    _peak(c, "b0", 0.05, 0.55, 1.10, 2.6, ["stone_dark", "stone_dark", "stone", "snow"], 101)
    _peak(c, "b1", -0.95, 0.45, 0.70, 1.7, ["stone_dark", "stone_dark", "stone", "snow"], 104, n=8)
    _peak(c, "m0", 0.95, 0.05, 0.72, 1.55, ["grass_dark", "stone_dark", "stone", "stone_light"], 102)
    _peak(c, "m1", -0.45, 0.0, 0.62, 1.15, ["grass_dark", "stone_dark", "stone", "stone"], 103, n=8)
    _peak(c, "f0", 0.1, -0.62, 0.62, 0.55, ["grass_dark", "grass_dark", "grass_dark", "stone_dark"], 105, n=8)
    _pine_grove(c, "pg", [(-0.75, -0.55, 0.9), (-0.52, -0.70, 0.7), (0.78, -0.62, 0.8)], 700)


def mountain_b(c):
    _peak(c, "b0", -0.50, 0.50, 0.90, 1.95, ["stone_dark", "stone_dark", "stone", "snow"], 111)
    _peak(c, "b1", 0.60, 0.55, 0.78, 1.65, ["stone_dark", "stone_dark", "stone_light", "snow"], 112)
    _peak(c, "m0", 0.05, -0.05, 0.60, 1.05, ["grass_dark", "stone_dark", "stone", "stone_light"], 113, n=8)
    _peak(c, "f0", -0.55, -0.60, 0.55, 0.5, ["grass_dark", "grass_dark", "grass_dark", "stone_dark"], 114, n=8)
    _peak(c, "f1", 0.65, -0.55, 0.5, 0.42, ["grass_dark", "grass_dark", "grass_dark", "stone_dark"], 115, n=8)
    _pine_grove(c, "pg", [(0.05, -0.70, 0.85), (0.30, -0.78, 0.65), (-0.95, -0.35, 0.7)], 710)


def mountain_c(c):
    _peak(c, "b0", -0.20, 0.35, 0.85, 1.3, ["stone_dark", "stone_dark", "stone", "stone_light"], 121)
    _peak(c, "m0", 0.62, -0.05, 0.55, 0.85, ["grass_dark", "grass_dark", "stone_dark", "stone"], 122, n=8)
    _peak(c, "f0", -0.35, -0.60, 0.5, 0.38, ["grass_dark", "grass_dark", "grass_dark", "grass_dark"], 124, n=8)
    _pine_grove(c, "pg", [(-0.85, -0.30, 0.8), (0.1, -0.75, 0.7), (0.95, -0.55, 0.6)], 720)
    blob(c, "rock", 0.16, (-0.70, -0.70, 0.06), "stone_dark", (1, 1, 0.7), subdiv=1, jit=0.15, seed=123)


# -------------------------------------------------------------- ucurum

def _column(c, tag, x, y, h, r, seed):
    """Altigen sutun: koyu alt govde, acik ust bant, cimen sapka."""
    frustum(c, tag + "_a", r, r * 0.86, h * 0.62, "stone_dark", loc=(x, y, 0), n=6, jit=0.1,
            seed=seed)
    frustum(c, tag + "_b", r * 0.88, r * 0.78, h * 0.30, "stone", loc=(x, y, h * 0.60), n=6,
            jit=0.1, seed=seed)
    frustum(c, tag + "_g", r * 0.82, r * 0.7, h * 0.14, "grass", loc=(x, y, h * 0.88), n=6,
            jit=0.08, seed=seed + 7)


def cliff_a(c):
    rng = random.Random(131)
    xs = [-0.95, -0.48, 0.0, 0.5, 0.98]
    hs = [1.0, 1.45, 1.75, 1.3, 0.85]
    for i, (x, h) in enumerate(zip(xs, hs)):
        _column(c, "c%d" % i, x, rng.uniform(-0.12, 0.12), h, 0.34, 131 + i)


def cliff_b(c):
    pts = [(-0.9, 0.35, 0.8), (-0.45, 0.1, 1.3), (0.05, 0.0, 1.55), (0.55, 0.12, 1.15),
           (0.9, 0.4, 0.7), (0.0, 0.58, 0.55)]
    for i, (x, y, h) in enumerate(pts):
        _column(c, "c%d" % i, x, y, h, 0.32 if i < 5 else 0.26, 141 + i)


# -------------------------------------------------------------- krater

def crater_a(c):
    r = 0.40
    lathe(c, "bowl", [(r * 1.15, 0.0), (r * 0.96, 0.08), (r * 0.62, 0.055), (r * 0.46, 0.03),
                      (0.0, 0.03)],
          ["dirt", "dirt", "dirt_dark", "pit"], n=10, jit=0.07, seed=151)
    for i in range(4):
        a = 2 * math.pi * i / 4 + 0.5
        blob(c, "peb%d" % i, 0.045, (math.cos(a) * r * 0.98, math.sin(a) * r * 0.98, 0.09),
             "stone_dark", (1, 1, 0.7), octa=True, jit=0.1, seed=151 + i)


def crater_b(c):
    r = 0.50
    lathe(c, "bowl", [(r * 1.12, 0.0), (r * 0.94, 0.08), (r * 0.66, 0.05), (r * 0.40, 0.025),
                      (0.0, 0.025)],
          ["dirt_dark", "dirt", "dirt_dark", "pit"], n=11, jit=0.1, seed=161)
    blob(c, "r1", 0.085, (0.40, 0.18, 0.06), "stone", (1, 1, 0.65), octa=True, jit=0.1, seed=162)
    blob(c, "r2", 0.065, (-0.36, -0.28, 0.06), "stone_light", (1, 1, 0.65), octa=True,
         jit=0.1, seed=163)
    blob(c, "r3", 0.05, (-0.12, 0.43, 0.06), "stone_dark", (1, 1, 0.65), octa=True, jit=0.1,
         seed=164)


# ------------------------------------------------------- tablo + build

# (ad, grup, uretici, tavan_uc, tavan_yukseklik, kontur, keskin_aci)
ASSETS = [
    ("tree_small", "trees", tree_small, 350, 1.6, 0.025, 50),
    ("tree_large", "trees", tree_large, 350, 1.6, 0.025, 50),
    ("tree_pine", "trees", tree_pine, 350, 1.6, 0.025, 60),
    ("rock_small", "rocks", rock_small, 200, 0.9, 0.02, 30),
    ("rock_large", "rocks", rock_large, 200, 0.9, 0.025, 25),
    ("rock_flat", "rocks", rock_flat, 200, 0.9, 0.02, 40),
    ("bush_a", "bushes", bush_a, 120, None, 0.02, 60),
    ("bush_b", "bushes", bush_b, 120, None, 0.02, 60),
    ("bush_c", "bushes", bush_c, 120, None, 0.02, 60),
    ("flower_a", "flowers", flower_a, 60, None, 0.0, 70),
    ("flower_b", "flowers", flower_b, 60, None, 0.0, 70),
    ("flower_c", "flowers", flower_c, 60, None, 0.0, 70),
    ("grass_a", "grass", grass_a, 30, None, 0.0, 70),
    ("grass_b", "grass", grass_b, 30, None, 0.0, 70),
    ("mountain_a", "mountains", mountain_a, 1500, None, 0.0, 40),
    ("mountain_b", "mountains", mountain_b, 1500, None, 0.0, 40),
    ("mountain_c", "mountains", mountain_c, 1500, None, 0.0, 40),
    ("cliff_a", "cliffs", cliff_a, 1500, None, 0.0, 45),
    ("cliff_b", "cliffs", cliff_b, 1500, None, 0.0, 45),
    ("crater_a", "craters", crater_a, 150, 0.2, 0.0, 60),
    ("crater_b", "craters", crater_b, 150, 0.2, 0.0, 60),
]


def build_3d(only=None, preview_dir=None):
    """Butun doga FBX'lerini uretir. only: grup adi (None = hepsi).
    preview_dir verilirse grup basina 3/4 perspektif onizleme yazar.
    Dondurur: {ad: ucgen}."""
    fl.cleanup_out3d()
    result, finals_by_group = {}, {}
    for name, group, make, max_tris, max_h, outline, sharp in ASSETS:
        if only and group != only:
            continue
        c = fl.fresh_collection("N3_" + name)
        make(c)
        ob = fl.export_fbx(c.objects, name, group, outline=outline, sharp_angle=sharp,
                           max_tris=max_tris, max_height=max_h)
        result[name] = fl.tri_count(ob)
        finals_by_group.setdefault(group, []).append(ob)
    if preview_dir:
        import os
        for group, finals in finals_by_group.items():
            fl.preview(finals, os.path.join(preview_dir, group + ".png"))
    return result
