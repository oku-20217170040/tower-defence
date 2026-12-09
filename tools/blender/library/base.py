"""Us: oyuncunun savundugu kale. 2.5D, TEK KAPILI.

Kulelerle AYNI yapi dili (sekizgen celik, civatalar, zeytin zirh, sari
uyari seritleri) ama kule degil YAPI: yuksek surlar, dort kose burcu, icte
komuta kulesi ve parlayan cekirdek.

TEK KAPI kuzey (+Y) surundadir. Oyunda dusman haritanin ustunden gelir,
ussun cevresindeki halka yoldan DOLANIR ve yalnizca bu kapidan girer; hasar
kapidan girildigi an yazilir (bkz. Core/Base/BaseGateGeometry.cs).

IKI KATMAN, ayni egik kamerayla (fl.render_tilted, kuzeyden bakis):
  BS_home         yapi   -> home_base.png         birliklerin USTUNDE cizilir
  BS_home_ground  zemin  -> home_base_ground.png  birliklerin ALTINDA cizilir
                  (halka yol + kapi onu rampasi; birlikler bunun ustunde yurur)

OLCU - kod bu sayilara baglidir, degistirirsen BaseGateGeometry'yi de degistir:
  1 model birimi = 2,2 hucre. Yapi yaricapi 0,5 (1,1 hucre). Yol merkezi
  yaricap 0,74, dis kenar 0,86. Kapi (0, +0,5)'te. Egim 25 derece: zemin
  Y'de cos(25)=0,906 sikisir.
"""
import math
import os
import bpy

import fl_lib as fl

fl.PALETTE.update({
    "core":      "#ffe27a",
    "core_dark": "#c98f1e",
    "gate":      "#15171a",
    "armor":     "#7d9a45",
    "armor_dark": "#58732f",
    "armor_light": "#a3c263",
    "pave":      "#8f8d86",
    "pave_dark": "#6f6d67",
    "pave_light": "#b3b0a6",
})

OCT = (0.0, 0.0, math.radians(22.5))

TILT = 25.0
TARGET_Y = -0.15
CANVAS = 1.32          # yapi kadraji; zemin bunun 2 kati
ROAD_OUTER = 0.86
ROAD_CENTER = 0.74
WALL = 0.46


def build_structure():
    c = fl.fresh_collection("BS_home")
    n = "home"

    # Temel ve sur.
    fl.cyl(c, n + "_plinth", 0.52, 0.05, (0, 0, 0.025), "steel_dark", verts=8, bevel=0.02, rot=OCT)
    fl.cyl(c, n + "_wall", WALL, 0.30, (0, 0, 0.20), "armor_dark", verts=8, bevel=0.03, rot=OCT)
    fl.cyl(c, n + "_walk", 0.41, 0.03, (0, 0, 0.365), "steel_mid", verts=8, bevel=0.01, rot=OCT)

    # Ic kale ve cekirdek: usun "cani", en acik renk.
    fl.cyl(c, n + "_keep", 0.29, 0.16, (0, -0.02, 0.45), "armor", verts=8, bevel=0.03, rot=OCT)
    fl.cyl(c, n + "_keeproof", 0.23, 0.04, (0, -0.02, 0.55), "armor_light", verts=8, bevel=0.02, rot=OCT)
    fl.cyl(c, n + "_ring", 0.155, 0.04, (0, -0.02, 0.59), "steel_dark", verts=24)
    fl.ball(c, n + "_core", 0.115, (0, -0.02, 0.61), "core", squash=0.75)
    fl.cyl(c, n + "_coreIn", 0.05, 0.02, (0, -0.02, 0.70), "core_dark", verts=16)

    # Dort kose burcu.
    for i in range(4):
        a = math.radians(45 + 90 * i)
        x, y = 0.44 * math.cos(a), 0.44 * math.sin(a)
        fl.cyl(c, "%s_tower%d" % (n, i), 0.105, 0.48, (x, y, 0.24), "steel_dark", verts=8,
               bevel=0.015, rot=OCT)
        fl.cyl(c, "%s_towerrim%d" % (n, i), 0.118, 0.04, (x, y, 0.47), "steel_mid", verts=8, rot=OCT)
        fl.cyl(c, "%s_towercap%d" % (n, i), 0.06, 0.03, (x, y, 0.505), "armor_light", verts=12)

    # TEK KAPI: kuzey surunda, cikintili kapi evi + karanlik gecit.
    fl.box(c, n + "_gatehouse", (0.34, 0.12, 0.38), (0, 0.47, 0.19), "steel_dark", bevel=0.02)
    fl.box(c, n + "_door", (0.19, 0.02, 0.25), (0, 0.535, 0.125), "gate", bevel=0.0)
    fl.box(c, n + "_lintel", (0.25, 0.03, 0.045), (0, 0.537, 0.275), "hazard", bevel=0.0)
    for i, x in enumerate((-0.125, 0.125)):
        fl.box(c, "%s_jamb%d" % (n, i), (0.035, 0.03, 0.25), (x, 0.537, 0.125), "steel_light", bevel=0.0)
        fl.cyl(c, "%s_lamp%d" % (n, i), 0.028, 0.03, (x, 0.50, 0.40), "core", verts=10)
    fl.box(c, n + "_gateroof", (0.30, 0.10, 0.02), (0, 0.47, 0.39), "steel_mid", bevel=0.0)

    # Sur ustu: civatalar, uyari seridi, anten.
    for i in range(8):
        a = math.radians(45 * i)
        if abs(math.cos(a)) < 0.3 and math.sin(a) > 0:
            continue    # kapi evinin oldugu yer
        fl.cyl(c, "%s_bolt%d" % (n, i), 0.02, 0.02, (0.375 * math.cos(a), 0.375 * math.sin(a), 0.385),
               "steel_light", verts=6, smooth=False)
    fl.box(c, n + "_stripe", (0.26, 0.035, 0.012), (0, -0.215, 0.576), "hazard", bevel=0.0)
    fl.box(c, n + "_mast", (0.022, 0.022, 0.30), (-0.17, -0.17, 0.70), "steel_dark", bevel=0.0)
    fl.cyl(c, n + "_masttip", 0.03, 0.03, (-0.17, -0.17, 0.86), "hazard", verts=10)
    for i, x in enumerate((-0.49, 0.49)):
        fl.box(c, "%s_tab%d" % (n, i), (0.05, 0.26, 0.16), (x, 0, 0.13), "armor", bevel=0.012)
    return c


def build_ground():
    c = fl.fresh_collection("BS_home_ground")
    n = "hground"

    # Halka yol: dusman ussun cevresinden dolanip kapiya bu yoldan gelir.
    fl.cyl(c, n + "_road", ROAD_OUTER, 0.012, (0, 0, 0.006), "pave", verts=48)
    fl.cyl(c, n + "_yard", 0.62, 0.012, (0, 0, 0.014), "pave_dark", verts=40)

    # Serit cizgileri: yolun yonunu okutur.
    for i in range(16):
        a = math.radians(22.5 * i + 11.25)
        if abs(math.cos(a)) < 0.22 and math.sin(a) > 0:
            continue    # kapi rampasinin oldugu yer
        fl.box(c, "%s_dash%d" % (n, i), (0.085, 0.022, 0.004),
               (ROAD_CENTER * math.cos(a), ROAD_CENTER * math.sin(a), 0.016), "pave_light",
               bevel=0.0, rot=(0, 0, a + math.radians(90)))

    # Kapi onu rampasi: yoldan kapiya inen acik renkli serit + uyari kenarlari.
    fl.box(c, n + "_ramp", (0.24, 0.40, 0.006), (0, 0.68, 0.019), "pave_light", bevel=0.0)
    for i, x in enumerate((-0.135, 0.135)):
        fl.box(c, "%s_rampedge%d" % (n, i), (0.03, 0.40, 0.006), (x, 0.68, 0.022), "hazard", bevel=0.0)
    for i in range(3):
        fl.star(c, "%s_arrow%d" % (n, i), 3, 0.05, 0.025, (0, 0.80 - 0.10 * i, 0.027), "steel_dark",
                rot_z=math.radians(-90))
    return c


def build_all(render=True):
    s = build_structure()
    g = build_ground()
    if not render:
        return []
    return [
        fl.render_tilted(s.name, os.path.join(fl.OUT_SPRITES, "home_base.png"),
                         CANVAS, TILT, TARGET_Y),
        fl.render_tilted(g.name, os.path.join(fl.OUT_SPRITES, "home_base_ground.png"),
                         CANVAS * 2.0, TILT, TARGET_Y, resolution=1024),
    ]


# ================================================================== 3D
# Spec 2026-12-09 bolum 4-5. Cikti: tools/blender/out3d/base/
#   home_castle.fbx      kale (kapi kanadi YOK), bos obje 'Door'
#   home_gate_leaf.fbx   kapi kanadi, origin = mentese (dikey eksen, Z donusu)
#   home_ground.fbx      halka yol + avlu + kapi rampasi (kontursuz)
# Koordinat: origin = YAPININ ZEMIN MERKEZI (us hucresinin BaseGateGeometry.
# CenterUp = 1,2 hucre kuzeyi). 1 birim = 1 hucre. Kuzey = +Y.
# Kapi: BaseGateGeometry.DoorUp = 1,0 -> Door = (0, 1.0, 0). Yapi, 2D modelin
# 1/0,535 = 1,869 kati (kapi evi on yuzu tam y = 1,0 olsun diye; 2D'deki 2,2
# hucre/birim egim yuzunden kapi 1,0'a oturuyordu, 3D'de egim yok).
# Halka yol: BaseGateGeometry.RoadX/RoadY merkez elipsi (birlikler bu yolda
# yuruyor); serit yarim genisligi 2D'deki 0,12 * 2,2 = 0,264 (x), 0,239 (y).

GATE_DOOR_UP = 1.0      # BaseGateGeometry.DoorUp
ROAD_X, ROAD_Y = 1.628, 1.475     # BaseGateGeometry.RoadX / RoadY
S3 = GATE_DOOR_UP / 0.535
LEAF_W, LEAF_T, LEAF_H = 0.38, 0.05, 0.467
LEAF_Y = 1.005
HINGE = (-LEAF_W / 2, LEAF_Y, 0.0)
CASTLE_MAX, LEAF_MAX, GROUND_MAX = 3300, 300, 900   # toplam <= 4500


def _castle_3d():
    import tower3d
    with tower3d.lean():
        c = build_structure()
    for o in list(c.objects):
        if o.name.endswith("_door"):
            bpy.data.objects.remove(o, do_unlink=True)
    fl.scale_collection(c, S3)
    fl.box(c, "home_passage", (0.40, 0.02, LEAF_H), (0, 0.985, LEAF_H / 2), "gate", bevel=0.0)
    return c


def _leaf_3d():
    c = fl.fresh_collection("B3_gate_leaf")
    cx = LEAF_W / 2
    fl.box(c, "leaf_plank", (LEAF_W, LEAF_T, LEAF_H - 0.02), (cx, 0, LEAF_H / 2), "steel_mid", bevel=0.0)
    for i, z in enumerate((0.10, 0.36)):
        fl.box(c, "leaf_band%d" % i, (LEAF_W + 0.01, LEAF_T + 0.02, 0.06), (cx, 0, z), "steel_dark", bevel=0.0)
    fl.box(c, "leaf_stripe", (0.05, LEAF_T + 0.02, 0.30), (cx + 0.12, 0, 0.23), "hazard", bevel=0.0)
    fl.box(c, "leaf_handle", (0.04, 0.04, 0.10), (LEAF_W - 0.05, -LEAF_T / 2 - 0.02, 0.23), "brass", bevel=0.0)
    fl.cyl(c, "leaf_hinge", 0.032, LEAF_H, (0, 0, LEAF_H / 2), "steel_light", verts=8)
    return c


def _ground_3d():
    c = fl.fresh_collection("B3_ground")
    fl.cyl(c, "yard", 1.15, 0.02, (0, 0, 0.01), "pave_dark", verts=24)
    hw_x, hw_y = 0.264, 0.239
    n = 28
    for i in range(n):
        t = 2 * math.pi * (i + 0.5) / n
        if abs(math.degrees(t) - 90.0) < 13.0:
            continue        # kapi rampasinin oldugu yer
        x, y = ROAD_X * math.cos(t), ROAD_Y * math.sin(t)
        ang = math.atan2(ROAD_Y * math.cos(t), -ROAD_X * math.sin(t))
        seg = 2 * math.pi * 1.55 / n * 0.9
        fl.box(c, "road%d" % i, (seg, 0.5, 0.03), (x, y, 0.015),
               "pave" if i % 2 == 0 else "pave_dark", bevel=0.0, rot=(0, 0, ang))
    fl.box(c, "ramp", (0.5, 0.60, 0.034), (0, 1.30, 0.017), "pave_light", bevel=0.0)
    for i, x in enumerate((-0.27, 0.27)):
        fl.box(c, "rampedge%d" % i, (0.04, 0.60, 0.040), (x, 1.30, 0.02), "hazard", bevel=0.0)
    for i in range(3):
        fl.star(c, "arrow%d" % i, 3, 0.09, 0.045, (0, 1.50 - 0.18 * i, 0.036), "steel_dark",
                rot_z=math.radians(-90))
    return c


def build_3d(preview_dir=None):
    """Us 3D FBX'leri. Dondurur {ad: ucgen} + onizleme."""
    import os
    import tower3d
    res = {}
    cc = _castle_3d()
    ho = fl.export_fbx(cc.objects, "home_castle", "base", outline=0.025, sharp_angle=35.0,
                       max_tris=CASTLE_MAX, tag="home_castle",
                       empties=[("Door", (0.0, GATE_DOOR_UP, 0.0))])
    lc = _leaf_3d()
    hl = fl.export_fbx(lc.objects, "home_gate_leaf", "base", outline=0.02, sharp_angle=35.0,
                       max_tris=LEAF_MAX, tag="home_gate_leaf")
    gc = _ground_3d()
    hg = fl.export_fbx(gc.objects, "home_ground", "base", outline=0.0, sharp_angle=40.0,
                       max_tris=GROUND_MAX, tag="home_ground")
    for k, o in (("castle", ho), ("leaf", hl), ("ground", hg)):
        res[k] = fl.tri_count(o)
    res["total"] = res["castle"] + res["leaf"] + res["ground"]
    lo, hi = fl.bounds(ho)
    res["castle_bounds"] = [tuple(round(v, 3) for v in lo), tuple(round(v, 3) for v in hi)]
    res["door"] = (0.0, GATE_DOOR_UP, 0.0)
    res["hinge"] = tuple(round(v, 3) for v in HINGE)
    if preview_dir:
        whole = _join([hg, ho, (hl, HINGE)], "pv_base")
        fl.preview([whole], os.path.join(preview_dir, "base_sw.png"), size=(1200, 800))
        whole2 = _join([hg, ho, (hl, HINGE)], "pv_base2")
        fl.preview([whole2], os.path.join(preview_dir, "base_ne.png"), size=(1200, 800),
                   eye=(0.45, 1.0, 0.55))
    return res


def _join(parts, name):
    """Onizleme icin parcalari (nesne | (nesne, konum)) tek nesne olarak birlestirir."""
    import bpy
    coll = bpy.data.collections[fl.PREVIEW_COLL]
    cps = []
    for p in parts:
        o, loc = (p if isinstance(p, tuple) else (p, (0, 0, 0)))
        cp = o.copy()
        cp.data = o.data.copy()
        cp.parent = None
        cp.location = loc
        coll.objects.link(cp)
        cps.append(cp)
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in cps:
        o.select_set(True)
    bpy.context.view_layer.objects.active = cps[0]
    with bpy.context.temp_override(selected_objects=cps, active_object=cps[0],
                                   selected_editable_objects=cps):
        bpy.ops.object.join()
    cps[0].name = name
    return cps[0]
