"""Koy Yolu - doga ve koy esyasi. Yikilabilir ortu: trees/ rocks/ (<=350 / 260 ucgen, instancing).
Dekor: bushes flowers grass cliffs(cit, tabela) ; obstacles (gecilemez hucre) ; mountains (harita eteği tepeleri)."""
import math
import os
import fl_lib as fl
from koy_lib import K, export


def crown(k, blobs, fruit=None):
    for x, y, z, r, c in blobs:
        k.ball((x, y, z), (r, r, r * .88), c, n=7, m=5, jit=.07)
    if fruit:
        with k.part(0, nohull=True):
            for i in range(6):
                a = 1.05 * i
                x, y, z, r, _ = blobs[0]
                k.ball((x + r * .93 * math.cos(a), y + r * .93 * math.sin(a), z + (.09 if i % 2 else -.06)), .042, fruit, n=5, m=3)


def tree_small(k):      # elma
    k.cyl((0, 0, 0), (.03, 0, .42), .06, "bark", r1=.045, n=5)
    crown(k, [(0, 0, .62, .31, "leaf"), (.16, -.10, .74, .19, "leaf_light")], "banner")


def tree_large(k):      # cinar
    k.cyl((0, 0, 0), (0, 0, .62), .095, "bark", r1=.065, n=6)
    crown(k, [(0, .02, .88, .37, "leaf_dark"), (-.20, -.10, .98, .24, "leaf"), (.20, -.06, 1.02, .24, "leaf"), (0, -.04, 1.20, .19, "leaf_light")])


def tree_pine(k):       # kavak
    k.cyl((0, 0, 0), (0, 0, .30), .05, "bark", n=5)
    k.lathe_at((0, 0, .22), [(.09, 0), (.21, .22), (.22, .55), (.14, .98), (0, 1.28)], ["leaf_dark", "leaf_dark", "leaf", "leaf_light"], n=8, jit=.06)


def tree_hay(k):        # saman balyasi / ot yigini
    k.lathe([(.30, 0), (.34, .16), (.24, .40), (.08, .60), (0, .64)], ["thatch_dark", "thatch", "thatch", "thatch_dark"], n=9, jit=.04)
    k.cyl((0, 0, .5), (0, 0, .80), .018, "timber_dark", n=4)
    with k.part(0, nohull=True):
        k.cyl((.30, -.18, 0), (.20, -.12, .62), .014, "timber", n=4)


def rock_small(k):
    k.lathe([(.24, 0), (.26, .10), (.15, .27)], ["stone", "stone_light"], n=7, jit=.13, cap1="stone_light")
    k.lathe_at((.24, -.10, 0), [(.12, 0), (.11, .07), (.06, .13)], "stone", n=6)
    with k.part(0, nohull=True):
        k.ball((-.10, -.20, .05), (.10, .08, .06), "leaf", n=6, m=3)


def rock_large(k):
    k.lathe([(.34, 0), (.36, .18), (.27, .42), (.12, .54)], ["stone_dark", "stone", "stone_light"], n=8, jit=.12, cap1="stone_light")
    k.lathe_at((-.25, -.18, 0), [(.16, 0), (.15, .12), (.08, .20)], ["stone", "stone_light"], n=6)
    with k.part(0, nohull=True):
        k.ball((.05, -.02, .53), (.15, .13, .05), "leaf", n=7, m=3)


def rock_flat(k):       # yikik tas duvar parcasi
    for i, (x, z, w, c) in enumerate([(-.24, .07, .24, "stone"), (.0, .07, .25, "stone_light"), (.25, .07, .23, "stone_dark"),
                                       (-.14, .20, .25, "stone_light"), (.12, .20, .24, "stone"), (-.02, .32, .22, "cobble")]):
        k.box((x, (.02 if i % 2 else -.02), z), (w, .22, .12), c, top=.9, rot=(0, 0, (i * 7) % 11 - 5))


def bush(a, b, berry=None):
    def f(k):
        k.ball((0, 0, .13), (.21, .19, .17), a, n=7, m=4, jit=.06), k.ball((.15, -.07, .10), .12, b, n=6, m=4)
        if berry:
            with k.part(0, nohull=True):
                for x, y, z in ((-.08, -.16, .17), (.04, -.14, .25), (.17, -.17, .14), (-.15, -.08, .22)):
                    k.ball((x, y, z), .03, berry, n=5, m=3)
    return f


def flowers(c, core="wasp", n=3):
    def f(k):
        with k.part(0, nohull=True):
            for i in range(n):
                x, y, h = [(0, 0, .22), (.13, .06, .17), (-.11, .08, .15), (.03, -.12, .13)][i]
                k.cyl((x, y, 0), (x, y, h), .010, "leaf_dark", n=3, caps=False)
                k.lathe_at((x, y, h), [(.02, -.01), (.065, .025)], c, n=6), k.disc((x, y, h + .03), .026, core, n=5)
    return f


def grass(n):
    def f(k):
        with k.part(0, nohull=True):
            for i in range(n):
                a = 2 * math.pi * i / n
                k.cyl((.03 * math.cos(a), .03 * math.sin(a), 0), (.09 * math.cos(a), .09 * math.sin(a), .15 + .05 * (i % 2)), .022,
                      ("leaf_light", "leaf")[i % 2], r1=0, n=3, caps=False)
    return f


def fence(k):           # ahsap cit
    for x in (-.42, 0, .42):
        k.cyl((x, 0, 0), (x, 0, .34), .034, "timber", n=5, r1=.026, cap_key="wood_light")
    for z in (.13, .25):
        k.box((0, -.01, z), (1.0, .03, .05), "wood_light", rot=(0, 2 if z < .2 else -2, 0))


def signpost(k):
    k.cyl((0, 0, 0), (0, 0, .62), .035, "timber_dark", n=5)
    k.box((.09, -.03, .52), (.34, .035, .11), "wood_light", rot=(0, 0, 8)), k.box((-.08, -.03, .37), (.30, .035, .10), "timber", rot=(0, 0, -10))
    k.stones([(.10, .02, .07), (-.08, -.05, .06)])


def ob_well(k):
    k.lathe([(.27, 0), (.27, .24), (.19, .24), (.19, .10)], lambda g, i: "stone_light" if (g + i) % 2 else "stone", n=10, cap1="water")
    for s in (-1, 1):
        k.box((s * .23, 0, .40), (.05, .05, .56), "timber")
    k.cyl((-.23, 0, .50), (.23, 0, .50), .03, "timber_dark", n=5)
    k.gable((0, 0, .66), (.52, .42, .20), "tile", "timber", over=.03, ridge="tile_dark")


def ob_cart(k):
    k.box((0, .04, .30), (.40, .56, .06), "wood_light", rot=(8, 0, 0))
    for s in (-1, 1):
        k.box((s * .20, .04, .38), (.03, .56, .13), "timber", rot=(8, 0, 0))
        k.cyl((s * .24, .06, .20), (s * .29, .06, .20), .20, "timber_dark", n=10, cap_key="wood_light")
        k.cyl((s * .14, -.22, .26), (s * .14, -.56, .10), .022, "timber", n=4)
    for x, y, z, r in ((-.07, 0, .44, .15), (.09, .16, .47, .15), (.02, -.12, .41, .12)):
        k.ball((x, y, z), r, "thatch", n=7, m=4, jit=.06)


def ob_scarecrow(k):
    k.cyl((0, 0, 0), (0, 0, .74), .03, "timber", n=5), k.cyl((-.34, 0, .52), (.34, 0, .52), .028, "timber", n=5)
    k.lathe_at((0, 0, .26), [(.17, 0), (.11, .28), (.06, .33)], ["banner", "banner"], n=7)
    k.ball((0, 0, .70), .11, "canvas", n=8, m=5)
    k.lathe_at((0, 0, .75), [(.21, 0), (.10, .05), (.08, .14), (0, .18)], ["thatch", "banner", "thatch"], n=8)
    with k.part(0, nohull=True):
        for s in (-1, 1):
            k.ball((s * .04, -.10, .71), .017, "outline", n=4, m=2)
    for x, y in ((-.28, -.24), (.28, -.20), (.24, .24), (-.22, .26)):
        k.ball((x, y, .08), (.10, .10, .08), "fire_out", n=7, m=4)


def ob_shed(k):
    k.box((0, 0, .20), (.56, .46, .40), "timber"), k.gable((0, 0, .40), (.56, .46, .24), "thatch", "timber", over=.06, ridge="thatch_dark")
    with k.part(0, nohull=True):
        k.box((-.08, -.235, .16), (.20, .03, .30), "timber_dark"), k.box((.17, -.235, .22), (.10, .03, .10), "fire_mid")
    k.box((.38, -.10, .07), (.14, .22, .14), "wood_light")


def ob_fountain(k):     # koy cesmesi
    k.box((0, .16, .28), (.56, .16, .56), "whitewash"), k.box((0, .16, .58), (.64, .22, .06), "tile")
    k.box((0, -.08, .07), (.60, .34, .14), "stone_light")
    with k.part(0, nohull=True):
        k.box((0, -.08, .142), (.50, .24, .01), "water"), k.box((0, .075, .34), (.26, .02, .26), "stone"), k.box((0, .05, .30), (.05, .09, .04), "brass")
        k.cyl((0, .01, .29), (0, -.02, .14), .015, "cold_mid", n=4)


def poplar(k, x, y, z, s):
    with k.at((x, y, z), s=s):
        k.lathe([(.10, 0), (.24, .25), (.22, .62), (0, 1.25)], ["leaf_dark", "leaf_dark", "leaf"], n=6)


def cottage(k, x, y, z, s, roof="tile", r=0):
    with k.at((x, y, z), (0, 0, r), s):
        k.box((0, 0, .22), (.62, .46, .44), "whitewash"), k.gable((0, 0, .44), (.62, .46, .30), roof, "whitewash", over=.07, ridge=roof + "_dark")
        k.box((-.10, -.235, .16), (.14, .03, .28), "timber_dark"), k.box((.16, -.235, .24), (.11, .03, .11), "fire_mid"), k.box((.2, .08, .70), (.10, .10, .28), "stone")


def hill(k, x, y, r, h, a="grass", b="grass_light", n=12):
    k.lathe_at((x, y, -.05), [(r, 0), (r * .92, h * .35), (r * .66, h * .75), (r * .30, h)], [a, a, b], n=n, jit=.05)


def mountain_a(k):      # tepe + kavaklar
    hill(k, 0, 0, 1.25, .95), hill(k, .85, -.35, .70, .50, "grass_dark", "grass")
    for x, y, z, s in ((-.35, .10, .75, .8), (-.10, .30, .82, 1.0), (.20, .12, .82, .75), (.95, -.35, .40, .7), (-.75, -.35, .40, .7)):
        poplar(k, x, y, z, s)


def mountain_b(k):      # tepede ev + tarla
    hill(k, 0, 0, 1.30, .72), hill(k, -.80, .30, .75, .85, "grass_dark", "grass")
    cottage(k, .15, -.10, .62, .95, r=12)
    for i in range(3):
        k.box((.70, -.42 + .16 * i, .43 - .03 * i), (.45, .09, .05), ("thatch", "leaf_light", "thatch_dark")[i], rot=(-12, 14, 0))
    poplar(k, -.50, .20, .72, .85), poplar(k, -.85, .15, .66, .7), poplar(k, .62, .35, .45, .8)


def mountain_c(k):      # kayalik tepe
    hill(k, 0, 0, 1.25, .80, "grass_dark", "grass")
    k.lathe_at((.10, .10, .40), [(.62, 0), (.52, .45), (.30, .85), (.10, 1.05)], ["stone_dark", "stone", "stone_light"], n=8, jit=.12)
    k.lathe_at((-.52, -.15, .30), [(.38, 0), (.30, .35), (.12, .55)], ["stone", "stone_light"], n=7, jit=.12)
    poplar(k, .80, -.25, .32, .75), poplar(k, -.15, -.62, .42, .65)


A = [("tree_small", "trees", tree_small, 420, .018), ("tree_large", "trees", tree_large, 500, .02), ("tree_pine", "trees", tree_pine, 200, .02), ("tree_hay", "trees", tree_hay, 200, .018),
     ("rock_small", "rocks", rock_small, 200, .018), ("rock_large", "rocks", rock_large, 260, .02), ("rock_flat", "rocks", rock_flat, 200, .016),
     ("bush_a", "bushes", bush("leaf", "leaf_light"), 320, .016), ("bush_b", "bushes", bush("leaf_dark", "leaf", "banner"), 420, .016), ("bush_c", "bushes", bush("leaf", "hopper", "wasp"), 420, .016),
     ("flower_a", "flowers", flowers("banner"), 200, 0), ("flower_b", "flowers", flowers("snow"), 200, 0), ("flower_c", "flowers", flowers("royal", n=4), 200, 0),
     ("grass_a", "grass", grass(5), 60, 0), ("grass_b", "grass", grass(7), 60, 0),
     ("cliff_a", "cliffs", fence, 200, .014), ("cliff_b", "cliffs", signpost, 200, .014),
     ("ob_well", "obstacles", ob_well, 500, .02), ("ob_cart", "obstacles", ob_cart, 700, .018), ("ob_scarecrow", "obstacles", ob_scarecrow, 900, .018),
     ("ob_shed", "obstacles", ob_shed, 300, .02), ("ob_fountain", "obstacles", ob_fountain, 300, .02),
     ("mountain_a", "mountains", mountain_a, 700, 0), ("mountain_b", "mountains", mountain_b, 700, 0), ("mountain_c", "mountains", mountain_c, 500, 0)]


def build():
    out = {}
    for i, (name, group, fn, tris, hull) in enumerate(A):
        k = K(20 + i)
        fn(k)
        out[name] = export(k, name, group, outline=hull, sharp=45, max_tris=tris, centered=True)
    import nature                                       # krater: onceki setten aynen (toprak cukur)
    for n in ("crater_a", "crater_b"):
        c = fl.fresh_collection("K_" + n)
        getattr(nature, n)(c)
        out[n] = fl.export_fbx(c.objects, n, "craters", outline=0, sharp_angle=60, max_tris=150)
    return out


def preview(r, pv):
    small = [o for n, o in r.items() if not n.startswith("mountain")]
    h = len(small) // 2 + 1
    fl.preview(small[:h - 1], os.path.join(pv, "nature1.png"), spacing=1.0, size=(2000, 420), eye=(0, -1, .9), zoom=2.4)
    fl.preview(small[h - 1:], os.path.join(pv, "nature2.png"), spacing=1.0, size=(2000, 420), eye=(0, -1, .9), zoom=2.4)
    fl.preview([r["mountain_a"], r["mountain_b"], r["mountain_c"]], os.path.join(pv, "hills.png"), spacing=3.2, size=(1500, 560), eye=(0, -1, .9), zoom=1.6)
