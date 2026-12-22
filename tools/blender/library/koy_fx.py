"""Koy Yolu - efektler. Degisenler: tas mermi, ok, gunes huzmesi, olum (yaprak/toz), ses dalgasi.
Kalanlar onceki fx.py'den aynen uretilir (yeni palet UV'siyle)."""
import os
import fl_lib as fl
import fx
from koy_lib import K, export


def stone(k):
    k.ball((0, 0, 0), .15, "stone", n=7, m=5, jit=.08, top=(.65, "stone_light"))
    k.cyl((0, .10, 0), (0, .34, 0), .07, "smoke", r1=0, n=6)


def arrow(k):
    k.cyl((0, -.26, 0), (0, .24, 0), .016, "wood_light", n=5), k.cyl((0, -.40, 0), (0, -.26, 0), 0, "steel_light", r1=.045, n=5)
    for r in (0, 90):
        with k.at((0, .20, 0), (0, r, 0)):
            k.box((0, 0, 0), (.10, .12, .006), "banner")


def ray(k):
    k.cyl((0, -.55, 0), (0, -.30, 0), 0, "fire_core", r1=.03, n=6, caps=False), k.cyl((0, -.30, 0), (0, .55, 0), .03, "fire_mid", r1=0, n=6, caps=False)


def death(k):
    import math
    for i in range(8):
        a, z = i * math.pi / 4, .10 * (i % 3 - 1)
        c, s = math.cos(a), math.sin(a)
        k.cyl((c * .10, s * .10, z), (c * .34, s * .34, z * 1.6), .05, ("hopper", "egg", "fire_mid")[i % 3], r1=0, n=4)
    k.ball((0, 0, 0), .14, "fire_core", n=6, m=4)


NEW = {"cannon_shell": stone, "mg_tracer": arrow, "sniper_tracer": ray, "death_spark": death}


def build():
    out = []
    for name, make, tris, lift in fx.FX3D:
        if name in NEW:
            k = K(2); NEW[name](k)
            out.append(export(k, name, "fx", outline=0, max_tris=260, centered=True))
        else:
            c = fl.fresh_collection("K_" + name)
            make(c)
            out.append(fl.export_fbx(c.objects, name, "fx", outline=0, max_tris=tris, centered=True,
                                     sharp_angle=100.0 if name in ("dust_cloud", "slow_dome") else 40.0))
    return out


def preview(r, pv):
    fl.preview(r, os.path.join(pv, "fx.png"), spacing=1.6, size=(1800, 420), lifts=[.4] * len(r), eye=(0, -1, .8), zoom=2)
