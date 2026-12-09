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
