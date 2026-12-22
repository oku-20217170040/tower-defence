"""Koy Yolu - us: KOY MEYDANI. BaseGateGeometry sozlesmesi (Core) DEGISMEZ:
origin = us hucresi + (0, 1.2); kapi Door (0,1.0,0), acikligi 0.72 x 0.95; halka yol 1.628 x 1.475.
  home_castle      kerpic-tas cevre duvari, kiremitli kapi, koy evleri, yel degirmeni, kuyu, asma
  home_portcullis  iki kanatli tahta kapi (yukari kalkar)
  home_sails       degirmen kanatlari (origin = gobek, -Y'ye bakar; Unity dondurur)
  home_ground      zemine karisan parcalar: kapi onu taslari, bostanlar, ot, cali (TABAK YOK:
                   avlu ve yol topragini Unity'de arazi shader'i boyar, PathMask.Village)"""
import math
import os
import fl_lib as fl
from koy_lib import K, export

HUB = (-0.60, -0.60, 1.30)
RX, RY, HALF = 1.628, 1.475, 0.26


def el(a, b, d):
    return a * math.cos(math.radians(d)), b * math.sin(math.radians(d))


def house(k, c, size, wall_h, roof_h, axis="x", roof="tile", wall="whitewash", chimney=True, door=True, rotz=0):
    L, W = size
    with k.at(c, (0, 0, rotz)):
        k.box((0, 0, .04), (L + .05, W + .05, .08), "stone")
        k.box((0, 0, wall_h / 2 + .04), (L, W, wall_h), wall)
        for sx in (-1, 1):                               # ahsap hatil
            for sy in (-1, 1):
                k.box((sx * L / 2, sy * W / 2, wall_h / 2 + .04), (.045, .045, wall_h), "timber")
        k.gable((0, 0, wall_h + .04), (L, W, roof_h) if axis == "x" else (W, L, roof_h), roof, wall, over=.06, ridge=roof + "_dark", axis=axis)
        with k.part(0, nohull=True):
            f = -W / 2 - .006
            if door:
                k.box((-L * .22, f, .16), (.13, .03, .24), "timber_dark"), k.box((-L * .22, f, .295), (.17, .04, .03), "timber")
            for x in ([L * .22] if door else [-L * .22, L * .22]):
                k.box((x, f, .23), (.13, .02, .13), "timber"), k.box((x, f - .008, .23), (.085, .02, .09), "fire_mid")
                k.box((x, f - .02, .15), (.14, .05, .035), "banner")       # sardunya
            for sx in (-1, 1):
                k.box((sx * (L / 2 + .006), 0, .23), (.02, .11, .12), "cold_mid")
        if chimney:
            k.box((L * .28, W * .12, wall_h + roof_h * .85), (.09, .09, .26), "stone"), k.box((L * .28, W * .12, wall_h + roof_h * .85 + .14), (.12, .12, .035), "tile_dark")


def castle(k):
    rng = k.rng
    with k.part(0, nohull=True):                         # meydan taslari: kapidan kuyuya, seyrek
        for i, (px, py) in enumerate(((0, .72), (.12, .60), (-.10, .56), (.05, .46), (.18, .30), (.14, .14), (.02, .06), (-.16, .10), (-.20, .28), (.02, -.08), (.14, -.20), (.06, -.38), (-.10, -.50), (-.28, -.10), (.30, .06))):
            k.lathe_at((px, py, 0), [(.066, 0), (.055, .022)], ("cobble", "stone_light", "stone")[i % 3], n=6, sy=.8)
    # Kuru tas duvar: her tas ayri, cizgi dalgali, boy degisken; yer yer cit ve yikik.
    a = 118.0
    j = 0
    while a < 422:
        d = rng.uniform(8.5, 12.5)
        wob = .035 * math.sin(math.radians(a * 5)) + rng.uniform(-.015, .015)
        x, y = el(1.13 + wob, .97 + wob, a + d / 2)
        south = 200 < a % 360 < 340
        rot = a + d / 2 + 90
        if j % 9 in (4, 5):                              # iki parca ahsap cit
            k.cyl((x, y, 0), (x, y, .27), .028, "timber", n=5, cap_key="wood_light")
            with k.at((x, y, 0), (0, 0, rot)):
                k.box((0, 0, .11), (.25, .025, .04), "wood_light"), k.box((0, 0, .21), (.25, .025, .04), "wood_light")
        else:
            h = (.15 if south else .24) + rng.uniform(-.04, .04)
            with k.at((x, y, 0), (0, 0, rot + rng.uniform(-5, 5))):
                z, m = 0, 0
                while z < h:
                    t = rng.uniform(.08, .11)
                    w = .235 - .02 * m
                    k.box((rng.uniform(-.02, .02), rng.uniform(-.012, .012), z + t / 2), (w, .15 - .02 * m, t), ("stone", "stone_light", "cobble", "stone_dark")[(j * 2 + m * 3) % 4], top=.88)
                    z += t; m += 1
        a += d; j += 1
    with k.part(0, nohull=True):                         # duvar dibi: ot, cali, cicek -> zemine kaynasir
        for i in range(30):
            a = 122 + i * 10.1 + rng.uniform(-4, 4)
            r = rng.uniform(.07, .13)
            x, y = el(1.24 + r * .3, 1.08 + r * .3, a)
            if abs(x) > 1.40 or abs(y) > 1.22: continue
            if i % 3 == 0: k.ball((x, y, r * .5), (r, r * .9, r * .8), ("leaf", "leaf_dark", "leaf_light")[i % 3 if i % 2 else 2], n=6, m=3)
            else:
                for q in range(3):
                    k.cyl((x + .03 * q - .03, y, 0), (x + .05 * q - .05, y + .02, .10 + .03 * (q % 2)), .018, ("leaf_light", "leaf")[q % 2], r1=0, n=3, caps=False)
    # koy kapisi: iki tas ayak + kiremit sacak + fener
    for s in (-1, 1):
        k.box((s * .50, .85, .50), (.24, .26, 1.0), "whitewash", top=.94)
        k.box((s * .50, .85, .09), (.29, .31, .18), "stone"), k.box((s * .50, .90, .99), (.28, .30, .06), "stone_light")
        with k.part(0, nohull=True):
            k.box((s * .50, .99, .72), (.07, .05, .10), "fire_mid"), k.box((s * .50, .99, .78), (.10, .07, .025), "timber_dark")
    k.box((0, .85, 1.0), (1.22, .10, .09), "timber_dark"), k.box((0, .90, 1.07), (1.26, .24, .05), "timber")
    k.gable((0, .85, 1.10), (1.22, .30, .22), "tile", "whitewash", over=.06, ridge="tile_dark")
    k.flag((0, .85, 1.34), .34, "banner", w=.22)
    # evler
    house(k, (.55, -.28, 0), (.62, .46), .34, .26)
    house(k, (.62, .34, 0), (.40, .40), .28, .22, axis="y", roof="thatch", wall="plaster", chimney=False)
    # yel degirmeni
    x, y, hz = HUB
    y += .22
    k.lathe_at((x, y, .05), [(.30, 0), (.27, .30), (.24, .62), (.21, 1.02)], ["stone_light", "whitewash", "whitewash"], n=11)
    k.lathe_at((x, y, 1.05), [(.27, 0), (.25, .07), (.13, .27), (0, .36)], ["timber_dark", "tile", "tile"], n=11)
    k.cyl((x, y, hz), (x, HUB[1] + .01, hz), .035, "timber_dark", n=6)
    with k.part(0, nohull=True):
        k.box((x, y - .285, .20), (.13, .04, .26), "timber_dark"), k.box((x, y - .245, .68), (.09, .04, .11), "fire_mid")
    # kuyu + koylu + saman + agac
    with k.at((-.02, .30, .05)):
        k.lathe([(.13, 0), (.13, .13), (.095, .13), (.095, .05)], ["stone_light", "stone", "stone_dark"], n=9, cap1="water")
        for s in (-1, 1):
            k.box((s * .12, 0, .20), (.025, .025, .30), "timber")
        k.gable((0, 0, .34), (.26, .20, .10), "tile", "timber", over=.02, th=.025)
    k.villager((-.06, -.30, .05), "leaf_dark", rotz=20, s=.72), k.villager((.16, -.66, .05), "tile", rotz=-15, s=.68, arms="up")
    k.lathe_at((-.66, .28, .05), [(.17, 0), (.19, .09), (.13, .22), (0, .33)], ["thatch_dark", "thatch", "thatch"], n=9)
    k.cyl((-.30, .55, .04), (-.30, .55, .34), .035, "bark", r1=.025, n=5)
    for px, py, pz, r, c in ((-.30, .55, .46, .17, "leaf"), (-.22, .50, .56, .11, "leaf_light")):
        k.ball((px, py, pz), r, c, n=8, m=5, jit=.05)
    with k.part(0, nohull=True):
        for px, py, pz in ((-.42, .47, .44), (-.26, .40, .42), (-.33, .43, .57)):
            k.ball((px, py, pz), .03, "banner", n=5, m=3)
    for i, (px, py) in enumerate(((.30, .62), (.42, .60))):          # kup
        k.lathe_at((px, py, .05), [(.035, 0), (.06, .06), (.03, .12), (.04, .14)], "tile", n=7)


def portcullis(k):
    for s in (-1, 1):
        for i in range(3):
            x = s * (.06 + .115 * i)
            k.box((x, 0, .37), (.108, .05, .74 - .03 * i), "wood_light" if i % 2 else "timber")
        with k.part(0, nohull=True):
            for z in (.16, .54):
                k.box((s * .18, .03, z), (.33, .02, .06), "steel_dark"), k.box((s * .18, -.03, z), (.33, .02, .06), "steel_dark")
            k.ball((s * .04, .045, .36), .025, "brass", n=6, m=3)


def sails(k):
    k.cyl((0, .02, 0), (0, -.05, 0), .055, "timber_dark", n=8, cap_key="brass")
    for i in range(4):
        with k.at((0, -.025, 0), (0, 45 + 90 * i, 0)):
            k.box((0, 0, .27), (.03, .025, .54), "timber")
            k.box((.075, .0, .33), (.115, .015, .38), "canvas" if i % 2 else "whitewash")
            with k.part(0, nohull=True):
                for z in (.20, .33, .46):
                    k.box((.075, -.012, z), (.12, .012, .014), "timber")


def ground(k):
    rng = k.rng
    for r in range(9):                                   # kapi onu: seyrelen yol taslari
        for q in range(4):
            if rng.random() < .10 + r * .085: continue
            x, y = -.27 + .18 * q + (.05 if r % 2 else -.03) + rng.uniform(-.03, .03), 1.06 + .125 * r
            k.box((x, y, .012), (.15, .10, .03), ("cobble", "stone_light", "stone")[(r + 2 * q) % 3], top=.85, rot=(0, 0, rng.uniform(-14, 14)), bottom=False)
    for s in (-1, 1):                                    # iki yanda bostan: evlek evlek toprak + sebze
        for r in range(5):
            y = .52 - .20 * r + (.06 if s > 0 else 0)
            w = .52 + rng.uniform(-.08, .08)
            k.box((s * 1.72, y, .02), (w, .12, .05), "dirt_dark", top=.86, topy=.45, rot=(0, 0, rng.uniform(-3, 3)), bottom=False)
            for q in range(4):
                x = s * 1.72 - .18 + .12 * q + rng.uniform(-.015, .015)
                if r % 3 == 0: k.ball((x, y, .075), (.05, .05, .045), "leaf_light", n=6, m=3)
                elif r % 3 == 1: k.ball((x, y, .07), (.045, .045, .04), "fire_out", n=6, m=3)
                else: k.cyl((x, y, .04), (x, y, .17), .022, "thatch", r1=.03, n=4)
        for q in range(4):                               # bostan citi
            k.cyl((s * 2.02, .60 - .32 * q, 0), (s * 2.02, .60 - .32 * q, .19), .018, "timber", n=4)
        k.box((s * 2.02, .12, .13), (.02, 1.0, .03), "wood_light")
    for x, y, r in ((.62, 1.22, .10), (-.64, 1.26, .12), (.80, 1.40, .07), (-.86, 1.10, .08), (.46, 1.62, .06), (-.48, 1.74, .07)):
        k.ball((x, y, r * .5), (r, r * .9, r * .8), "leaf" if x > 0 else "leaf_light", n=7, m=4)
    k.stones([(.74, 1.12, .07), (-.76, 1.36, .06), (.52, 1.44, .05), (-.56, 1.52, .05)])


# --------------------------------------------------- koy cevresi, yuva, kopru
def farm(crop, seed_rows=6):
    def f(k):
        rng = k.rng
        for r in range(seed_rows):
            y = -.75 + 1.5 * r / (seed_rows - 1)
            w = 1.7 + rng.uniform(-.22, .22)
            k.box((rng.uniform(-.06, .06), y, .02), (w, .20, .07), "dirt_dark", top=.95, topy=.4, rot=(0, 0, rng.uniform(-2, 2)), bottom=False)
            for q in range(8 if crop == "wheat" else 6):
                x = -w / 2 + .14 + (w - .28) * q / (7 if crop == "wheat" else 5) + rng.uniform(-.02, .02)
                if crop == "wheat": k.lathe_at((x, y, .03), [(.05, 0), (.085, .20), (.03, .30)], ["thatch_dark", "thatch"], n=5, jit=.08)
                elif crop == "cabbage": k.ball((x, y, .09), (.085, .085, .07), ("leaf_light", "leaf")[(q + r) % 2], n=6, m=3)
                else: k.ball((x, y, .09), (.10, .09, .075), "fire_out", n=7, m=3)
    return f


def nest(k):            # bocek yuvasi: kazilmis toprak tumsegi, agzi -Y
    k.lathe([(.95, 0), (.84, .18), (.64, .36), (.46, .40), (.38, .24), (.30, .06)], ["dirt", "dirt", "dirt_dark", "bark", "pit"], n=13, jit=.06, cap1="pit")
    with k.part(0, nohull=True):
        for x, y, r in ((-.55, -.80, .10), (.50, -.88, .12), (.10, -1.05, .07), (.82, -.45, .09), (-.86, -.36, .08)):
            k.lathe_at((x, y, 0), [(r, 0), (r * .7, r * .6), (0, r * .8)], "dirt_dark", n=6)
        for x, y, z in ((-.30, -.98, .05), (.36, -.70, .10)):
            k.ball((x, y, z), (.07, .05, .05), "egg", n=6, m=3)
        for a in (200, 330, 20, 100, 160):
            x, y = el(.93, .93, a)
            for q in range(3): k.cyl((x + .03 * q, y, 0), (x + .06 * q - .03, y, .18), .022, ("leaf", "leaf_dark")[q % 2], r1=0, n=3, caps=False)


def bridge(k):          # yol Y boyunca, 2 x 2 hucre; guverte z = 0.05
    for i in range(11):
        y = -.95 + .19 * i
        k.box((k.rng.uniform(-.02, .02), y, .02), (2.16, .17, .06), "wood_light" if i % 3 else "timber", rot=(0, 0, k.rng.uniform(-1.2, 1.2)))
    for s in (-1, 1):
        k.box((s * 1.12, 0, -.24), (.12, 2.04, .46), "stone"), k.box((s * 1.13, 0, -.03), (.16, 2.06, .08), "stone_light")
        k.box((s * 1.185, 0, -.34), (.03, .92, .30), "stone_dark", top=.8)
        for y in (-.90, -.30, .30, .90): k.box((s * 1.10, y, .20), (.07, .07, .36), "timber_dark")
        k.box((s * 1.10, 0, .34), (.05, 2.02, .05), "timber"), k.box((s * 1.10, 0, .20), (.035, 2.0, .035), "timber")


def cottage(roof, wall, r=0):
    def f(k): house(k, (0, 0, 0), (.70, .52), .36, .30, roof=roof, wall=wall, rotz=r)
    return f


def barn(k):
    k.box((0, 0, .22), (.72, .54, .44), "tile"), k.gable((0, 0, .44), (.72, .54, .30), "timber", "tile", over=.05, ridge="timber_dark")
    with k.part(0, nohull=True):
        k.box((0, -.275, .17), (.26, .02, .32), "whitewash"), k.box((0, -.285, .17), (.20, .02, .27), "timber_dark"), k.box((0, -.275, .52), (.12, .02, .10), "timber_dark")
    k.ball((.33, -.30, .08), (.10, .10, .09), "thatch", n=7, m=4)


VILLAGE = [("farm_wheat", "village", farm("wheat"), 2200, 0), ("farm_cabbage", "village", farm("cabbage"), 1800, 0), ("farm_pumpkin", "village", farm("pumpkin"), 1800, 0),
           ("nest", "village", nest, 700, .022), ("bridge", "village", bridge, 700, .016),
           ("ob_house", "obstacles", cottage("tile", "whitewash"), 700, .02), ("ob_house_b", "obstacles", cottage("thatch", "plaster"), 700, .02), ("ob_barn", "obstacles", barn, 400, .02)]


def build():
    k = K(11); castle(k)
    x, y, z = HUB
    e = [("Door", (0, 1.0, 0)), ("Portcullis", (0, .97, 0)), ("MillHub", HUB), ("FlagTop", (0, .9, 1.7)), ("Smoke0", (.72, -.22, .85)),
         ("Smoke1", (.55, -.28, .7)), ("Smoke2", (x, y + .2, 1.4)), ("HitFx", (0, 1.05, .5))]
    r = {"castle": export(k, "home_castle", "base", outline=.022, max_tris=7200, empties=e)}
    for name, fn, h, t in (("portcullis", portcullis, .016, 500), ("sails", sails, .012, 500), ("ground", ground, 0, 2600)):
        k = K(4); fn(k)
        r[name] = export(k, "home_" + name, "base", outline=h, max_tris=t, centered=True)
    for i, (name, group, fn, t, h) in enumerate(VILLAGE):
        k = K(31 + i); fn(k)
        r[name] = export(k, name, group, outline=h, sharp=45, max_tris=t, centered=True)
    return r


def preview(r, pv):
    from base_v2 import _compose
    w = _compose([(r["ground"], (0, 0, 0)), (r["castle"], (0, 0, 0)), (r["portcullis"], (0, .97, 0)), (r["sails"], HUB)], "pv_koy")
    fl.preview([w], os.path.join(pv, "base.png"), size=(1300, 1000), eye=(0, -.6, .9), fov=30, zoom=1.6)
    fl.preview([r[n] for n, *_ in VILLAGE], os.path.join(pv, "koy.png"), spacing=2.4, size=(2000, 520), eye=(0, -1, .9), zoom=2.2)
