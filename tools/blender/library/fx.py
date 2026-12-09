"""Mermi, namlu cakmasi, isabet ve patlama gorselleri.

Dosya adlari kodun zaten okudugu adlardir (ArtLibrary.fx):
  battery = Topcu (agir, turuncu)   ambush = Makineli Tufek (kucuk, sari)
  beam    = Keskin Nisanci (soguk mavi; mermisi yok, hat cizilir)
Mermilerin burnu -Y'ye (resimde asagi) bakar - eski gorsellerle ayni.

Koleksiyonlar: FX_<dosya adi>
"""
import math
import random
import os

import fl_lib as fl

fl.PALETTE.update({
    "cold_out":  "#2f8fd0",
    "cold_core": "#f0fbff",
    "dust":      "#8c7a66",
    "dust_light": "#b8a892",
    "pebble":    "#666d76",
    "shell":     "#d9a53c",
    "shell_dark": "#3a3f46",
})


def _bullet(name, heavy):
    c = fl.fresh_collection(name)
    r, length = (0.16, 0.50) if heavy else (0.10, 0.44)
    fl.cyl(c, name + "_case", r, length * 0.55, (0, length * 0.2, 0.2), "shell",
           verts=16, rot=fl.along_y())
    fl.cyl(c, name + "_band", r + 0.02, 0.05, (0, length * 0.42, 0.2), "shell_dark",
           verts=16, rot=fl.along_y())
    # Burun: -Y'ye sivrilen koni.
    fl.cyl(c, name + "_nose", r, length * 0.45, (0, -length * 0.30, 0.2),
           "shell_dark" if heavy else "fire_mid", verts=16,
           rot=fl.along_y(), radius2=r * 0.15)
    return c


def _muzzle(name, palette, size):
    c = fl.fresh_collection(name)
    out_k, mid_k, core_k = palette
    rot = math.radians(-90)   # bir kol -Y'ye (namlunun baktigi yone) uzar
    fl.star(c, name + "_out", 5, 0.42 * size, 0.17 * size, (0, -0.08, 0.00), out_k,
            rot_z=rot, stretch_y=1.35)
    fl.star(c, name + "_mid", 5, 0.29 * size, 0.13 * size, (0, -0.05, 0.01), mid_k,
            rot_z=rot, stretch_y=1.3)
    fl.star(c, name + "_core", 5, 0.16 * size, 0.09 * size, (0, -0.02, 0.02), core_k,
            rot_z=rot, stretch_y=1.2)
    return c


def _impact(name, palette, points, size):
    c = fl.fresh_collection(name)
    out_k, mid_k, core_k = palette
    fl.star(c, name + "_out", points, 0.46 * size, 0.27 * size, (0, 0, 0.00), out_k, rot_z=0.2)
    fl.star(c, name + "_mid", points, 0.33 * size, 0.20 * size, (0, 0, 0.01), mid_k, rot_z=0.55)
    fl.star(c, name + "_core", points, 0.19 * size, 0.12 * size, (0, 0, 0.02), core_k, rot_z=0.2)
    return c


def _dust_burst(name):
    c = fl.fresh_collection(name)
    fl.star(c, name + "_out", 9, 0.46, 0.28, (0, 0, 0.0), "dust", rot_z=0.3)
    fl.star(c, name + "_mid", 9, 0.30, 0.19, (0, 0, 0.01), "dust_light", rot_z=0.65)
    for i in range(6):
        a = 2 * math.pi * i / 6 + 0.4
        fl.rock(c, "%s_p%d" % (name, i), 0.05,
                (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.05), "pebble", seed=i)
    return c


FIRE = ("fire_out", "fire_mid", "fire_core")
COLD = ("cold_out", "cold_mid", "cold_core")

ASSETS = [
    ("fx_battery_bullet", lambda n: _bullet(n, True), 1.0),
    ("fx_ambush_bullet",  lambda n: _bullet(n, False), 1.0),
    ("fx_battery_muzzle", lambda n: _muzzle(n, FIRE, 1.0), 1.25),
    ("fx_ambush_muzzle",  lambda n: _muzzle(n, FIRE, 0.8), 1.25),
    ("fx_beam_muzzle",    lambda n: _muzzle(n, COLD, 0.85), 1.25),
    ("fx_battery_impact", lambda n: _impact(n, FIRE, 9, 1.0), 1.0),
    ("fx_ambush_impact",  lambda n: _impact(n, FIRE, 6, 0.8), 1.0),
    ("fx_beam_impact",    lambda n: _impact(n, COLD, 7, 0.9), 1.0),
    ("fx_scenery_burst",  _dust_burst, 1.0),
]


def build_all(render=True):
    out = []
    for file_name, make, canvas in ASSETS:
        coll_name = "FX_" + file_name
        make(coll_name)
        if render:
            out.append(fl.render_collection(
                coll_name, os.path.join(fl.OUT_SPRITES, file_name + ".png"), canvas=canvas))
    return out


# ====================================================================== 3D
# Efekt 3D (spec 2026-12-09-3d-dunya-tasarimi.md bolum 4 'Efekt', <=150 ucgen).
# Kontursuz; origin = donme/olcek merkezi (zemin kisiti yok: centered=True).
# 1 birim = 1 hucre. Mermi/cakma/iz burnu -Y'ye bakar. Halka ve kubbe 1 birim
# yaricapli (Unity olcekler). Renkler yalniz doku hucreleri: foe_eye (turuncu),
# hazard/flower_b (sari), flower_a (kirmizi), snow, water, gunmetal, brass, stone*.
# Calistir: fl.open_library(); fx.build_3d(preview_dir=...); fl.save_library()
import bmesh
import bpy


def _mk(c, name, bm, keys, loc=(0, 0, 0), rot=(0, 0, 0), smooth=False):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    for k in keys:
        me.materials.append(fl.toon(k))
    ob = bpy.data.objects.new(name, me)
    c.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = rot
    return ob


def _spindle(c, name, rings, key_by_band, n, loc=(0, 0, 0)):
    """Y ekseninde devrim govdesi. rings = [(y, yaricap)] -Y'den +Y'ye;
    yaricap 0 = sivri uc. Bant basina renk. Kapaksiz son halka kapatilir."""
    bm = bmesh.new()
    rows = []
    for y, r in rings:
        if r <= 1e-6:
            rows.append([bm.verts.new((0, y, 0))])
        else:
            rows.append([bm.verts.new((math.cos(2 * math.pi * i / n) * r, y,
                                       math.sin(2 * math.pi * i / n) * r)) for i in range(n)])
    km = {}
    for gi in range(len(rows) - 1):
        a, b = rows[gi], rows[gi + 1]
        k = key_by_band[gi]
        km.setdefault(k, len(km))
        for i in range(n):
            j = (i + 1) % n
            if len(a) == 1:
                f = bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1:
                f = bm.faces.new((a[i], a[j], b[0]))
            else:
                f = bm.faces.new((a[i], a[j], b[j], b[i]))
            f.material_index = km[k]
    for row, ki in ((rows[0], key_by_band[0]), (rows[-1], key_by_band[-1])):
        if len(row) > 1:
            km.setdefault(ki, len(km))
            f = bm.faces.new(row)
            f.material_index = km[ki]
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    return _mk(c, name, bm, sorted(km, key=km.get), loc, smooth=False)


def _card(c, name, pts, key, plane="xy", off=0.0, double=True):
    """Duz kart (cok kosegen). pts [(u, v)]; plane xy -> (x,y,off), yz -> (off,y,z)
    (u = x ya da z). Cift yuzlu (ters yuz kopyasi)."""
    bm = bmesh.new()
    def P(u, v, d=0.0):
        return (u, v, off + d) if plane == "xy" else (off + d, v, u)
    vs = [bm.verts.new(P(u, v)) for u, v in pts]
    bm.faces.new(vs)
    if double:   # ters yuz 2 mm geride (merge remove_doubles ayni kosegenleri eritir)
        bm.faces.new(list(reversed([bm.verts.new(P(u, v, -0.002)) for u, v in pts])))
    bm.normal_update()
    return _mk(c, name, bm, [key])


def _ring(c, name, r_out, r_in, n, key, z=0.0):
    bm = bmesh.new()
    o = [bm.verts.new((math.cos(2 * math.pi * i / n) * r_out,
                       math.sin(2 * math.pi * i / n) * r_out, z)) for i in range(n)]
    i_ = [bm.verts.new((math.cos(2 * math.pi * i / n) * r_in,
                        math.sin(2 * math.pi * i / n) * r_in, z)) for i in range(n)]
    o2 = [bm.verts.new((v.co.x, v.co.y, z - 0.003)) for v in o]    # alt yuz 3 mm geride
    i2 = [bm.verts.new((v.co.x, v.co.y, z - 0.003)) for v in i_]
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((o[i], o[j], i_[j], i_[i]))       # ust (+Z)
        bm.faces.new((i2[i], i2[j], o2[j], o2[i]))     # alt (-Z)
    bm.normal_update()
    return _mk(c, name, bm, [key])


def _fx_cannon_shell(c):
    # top mermisi: pirinc govde, gunmetal sivri burun (-Y), arkada turuncu parilti
    _spindle(c, "body", [(-0.05, 0.085), (0.12, 0.085)], ["brass"], 10)
    _spindle(c, "nose", [(-0.24, 0.0), (-0.05, 0.085)], ["gunmetal"], 10)
    _spindle(c, "band", [(0.06, 0.092), (0.10, 0.092)], ["gunmetal"], 10)
    _spindle(c, "tail", [(0.12, 0.07), (0.30, 0.0)], ["fire_mid"], 8)


def _fx_mg_tracer(c):
    _spindle(c, "head", [(-0.40, 0.0), (-0.30, 0.030)], ["fire_core"], 6)
    _spindle(c, "mid", [(-0.30, 0.030), (0.0, 0.026)], ["fire_mid"], 6)
    _spindle(c, "tail", [(0.0, 0.026), (0.40, 0.0)], ["fire_out"], 6)


def _fx_sniper_tracer(c):
    _spindle(c, "head", [(-0.55, 0.0), (-0.45, 0.018)], ["fire_core"], 6)
    _spindle(c, "mid", [(-0.45, 0.018), (-0.05, 0.015)], ["fire_core"], 6)
    _spindle(c, "tail", [(-0.05, 0.015), (0.55, 0.0)], ["fire_mid"], 6)


def _star_pts(points, r_out, r_in, fwd, back, rot=-math.pi / 2):
    pts = []
    for i in range(points * 2):
        a = math.pi * i / points + rot
        r = r_out if i % 2 == 0 else r_in
        x, y = math.cos(a) * r, math.sin(a) * r
        y *= fwd if y < 0 else back
        pts.append((x, y))
    return pts


def _fx_muzzle_flash(c):
    # yildiz karti: yatay (XY) + dikey (YZ) iki kart, 3 katman; uzun kol -Y
    for pl in ("xy", "yz"):
        for i, (k, s) in enumerate((("fire_out", 1.0), ("fire_mid", 0.68), ("fire_core", 0.36))):
            _card(c, "f_%s_%d" % (pl, i), _star_pts(5, 0.27 * s, 0.11 * s, 1.7, 0.45),
                  k, plane=pl, off=0.004 * i)


def _fx_impact_burst(c):
    rng = random.Random(7)
    def spiky(name, key, r_out, r_in, sub, seed, rot):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
        base = [v for v in bm.verts]
        r2 = random.Random(seed)
        for idx, v in enumerate(base):
            spike = (idx % 2 == 0) if sub == 1 else (len(v.link_edges) == 5)
            r = r_out if spike else r_in
            v.co = v.co.normalized() * r * (1.0 + r2.uniform(-0.1, 0.1))
        return _mk(c, name, bm, [key], rot=rot)
    spiky("out", "fire_out", 0.44, 0.27, 2, 1, (0.3, 0.2, 0.0))
    spiky("mid", "fire_mid", 0.40, 0.22, 1, 2, (0.6, 0.1, 0.4))
    spiky("core", "fire_core", 0.27, 0.19, 1, 3, (0.1, 0.5, 0.2))


def _fx_dust_cloud(c):
    spec = [(0.0, 0.0, 0.17, 0.20, "smoke"), (0.22, 0.10, 0.13, 0.15, "plaster"),
            (-0.20, 0.12, 0.14, 0.15, "smoke"), (0.03, -0.22, 0.12, 0.14, "plaster")]
    for i, (x, y, r, z, k) in enumerate(spec):
        r2 = random.Random(20 + i)
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
        for v in bm.verts:
            v.co *= 1.0 + r2.uniform(-0.12, 0.12)
            v.co.z *= 0.82
        _mk(c, "puff%d" % i, bm, [k], (x, y, z), smooth=True)
    for i, (x, y, r, z) in enumerate([(-0.10, -0.12, 0.07, 0.07), (0.17, -0.10, 0.06, 0.06)]):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
        _mk(c, "small%d" % i, bm, ["plaster"], (x, y, z), smooth=True)


def _fx_crater_flame(c):
    import nature
    big = [(0.00, 0.00, 0.60, (0.03, 0.02)), (0.15, 0.08, 0.46, (-0.04, 0.03)),
           (-0.13, 0.10, 0.52, (0.03, -0.04))]
    for i, (x, y, h, off) in enumerate(big):
        nature.lathe(c, "t%d" % i, [(0.15, 0.0), (0.13, h * 0.32), (0.07, h * 0.66), (0.0, h)],
                     ["fire_out", "fire_mid", "fire_core"], n=6, spin=0.3 * i, loc=(x, y, 0.0),
                     top_off=off)
    for i, (x, y, h) in enumerate([(-0.12, -0.12, 0.30), (0.12, -0.14, 0.26), (0.26, -0.02, 0.22)]):
        nature.lathe(c, "s%d" % i, [(0.07, 0.0), (0.06, h * 0.45), (0.0, h)],
                     ["fire_mid", "fire_core"], n=4, spin=0.5 * i, loc=(x, y, 0.0))


def _fx_death_spark(c):
    """Birlik olumu: mor kivilcim yildizi + turuncu cekirdek (oyuncu ateşiyle karismaz)."""
    def spiky(name, key, r_out, r_in, seed, rot):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
        r2 = random.Random(seed)
        for idx, v in enumerate(list(bm.verts)):
            r = r_out if idx % 2 == 0 else r_in
            v.co = v.co.normalized() * r * (1.0 + r2.uniform(-0.1, 0.1))
        return _mk(c, name, bm, [key], rot=rot)
    spiky("out", "foe_light", 0.34, 0.16, 5, (0.4, 0.1, 0.2))
    spiky("core", "foe_glow", 0.20, 0.12, 6, (0.1, 0.5, 0.3))


def _fx_range_ring(c):
    _ring(c, "ring", 1.0, 0.94, 32, "brass")


def _fx_slow_dome(c):
    n = 16
    rings = [(1.0, 0.0), (math.cos(math.radians(24)), math.sin(math.radians(24))),
             (math.cos(math.radians(48)), math.sin(math.radians(48))),
             (math.cos(math.radians(72)), math.sin(math.radians(72))), (0.0, 1.0)]
    keys = ["cold_mid", "cold_mid", "cold_mid", "snow"]
    bm = bmesh.new()
    rows = []
    for r, z in rings:
        rows.append([bm.verts.new((0, 0, z))] if r < 1e-6 else
                    [bm.verts.new((math.cos(2 * math.pi * i / n) * r,
                                   math.sin(2 * math.pi * i / n) * r, z)) for i in range(n)])
    km = {}
    for gi in range(len(rows) - 1):
        a, b = rows[gi], rows[gi + 1]
        km.setdefault(keys[gi], len(km))
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((a[i], a[j], b[0]) if len(b) == 1 else (a[i], a[j], b[j], b[i]))
            f.material_index = km[keys[gi]]
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    _mk(c, "dome", bm, sorted(km, key=km.get), smooth=True)


def _fx_radar_wave(c):
    _ring(c, "wave", 1.0, 0.80, 32, "steel_light")


# (ad, uretici, tavan_uc, onizleme_z)
FX3D = [
    ("cannon_shell", _fx_cannon_shell, 150, 0.3),
    ("mg_tracer", _fx_mg_tracer, 150, 0.3),
    ("sniper_tracer", _fx_sniper_tracer, 150, 0.3),
    ("muzzle_flash", _fx_muzzle_flash, 150, 0.3),
    ("impact_burst", _fx_impact_burst, 150, 0.5),
    ("dust_cloud", _fx_dust_cloud, 150, 0.0),
    ("crater_flame", _fx_crater_flame, 150, 0.0),
    ("death_spark", _fx_death_spark, 150, 0.4),
    ("range_ring", _fx_range_ring, 150, 0.02),
    ("slow_dome", _fx_slow_dome, 150, 0.0),
    ("radar_wave", _fx_radar_wave, 150, 0.02),
]
LAST_FINALS = []


def build_3d(only=None, preview_dir=None):
    """10 efekt FBX'i (out3d/fx/<ad>.fbx). Dondurur {ad: ucgen}.
    preview_dir: 'fx_all.png' (3/4 perspektif, hepsi tek karede)."""
    fl.cleanup_out3d()
    res, finals, lifts = {}, [], []
    for name, make, max_tris, lift in FX3D:
        if only and name != only:
            continue
        c = fl.fresh_collection("F3_" + name)
        make(c)
        ob = fl.export_fbx(c.objects, name, "fx", outline=0.0, sharp_angle=100.0 if name in ("dust_cloud", "slow_dome") else 40.0,
                           max_tris=max_tris, tag=name, centered=True)
        res[name] = fl.tri_count(ob)
        finals.append(ob)
        lifts.append(lift)
    LAST_FINALS[:] = finals
    if preview_dir:
        fl.preview(finals, os.path.join(preview_dir, "fx_all.png"), spacing=2.2,
                   size=(2400, 520), lifts=lifts, zoom=1.4,
                   eye=(0.0, -1.0, 0.8))
        if len(finals) >= 7:   # kucukler yakin plan
            fl.preview(finals[:7], os.path.join(preview_dir, "fx_small.png"), spacing=0.85,
                       size=(2000, 420), lifts=lifts[:7], zoom=2.4,
                       eye=(0.0, -1.0, 0.8))
    return res
