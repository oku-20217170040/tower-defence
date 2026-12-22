"""Koy Yolu - dusman kolonisi: 7 bocek. Burun -Y, taban z=0.
Bacak: UV1 kimlik 7/8 (ucayak yuruyusu; ayak suruklenir + kalkar), kanat 3."""
import math
from koy_lib import K, BODY, WING, ARM, BUG_A, BUG_B, export


def legs(k, spec, key, foot, r=0.022):
    """spec: [(y, govde_x, diz(x,y,z), ayak(x,y))] - iki yana aynalanir; ucayak fazi."""
    for i, (y, bx, bz, knee, ft) in enumerate(spec):
        for s in (-1, 1):
            pid = BUG_A if (i + (s > 0)) % 2 == 0 else BUG_B
            with k.part(pid, knee[2], nohull=True):
                kp = (s * knee[0], knee[1], knee[2])
                k.cyl((s * bx, y, bz), kp, r * 1.15, key, n=4, caps=False)
                k.cyl(kp, (s * ft[0], ft[1], 0.0), r * 1.1, foot, r1=r * 0.55, n=4, caps=False)


def eyes(k, x, y, z, r, white="egg", look=(0, -1, 0.35), pupil="outline", brow=None):
    """Iri cizgi-film gozu: ak + bebek; brow: kizgin kas rengi."""
    n = math.sqrt(sum(v * v for v in look))
    lx, ly, lz = (v / n for v in look)
    with k.part(BODY, nohull=True):
        for s in (-1, 1):
            k.ball((s * x, y, z), r, white, n=8, m=4)
            k.ball((s * x * 0.93 + lx * r * .62, y + ly * r * .62, z + lz * r * .62), r * 0.56, pupil, n=6, m=3)
            if brow:
                k.box((s * x, y - r * 0.40, z + r * 1.0), (r * 2.0, r * 1.1, r * 0.38), brow, rot=(20, -s * 22, 0))


def antenna(k, pts, key, tip, s=1):
    with k.part(BODY, nohull=True):
        for sx in (-1, 1):
            p = [(sx * x, y, z) for x, y, z in pts]
            for a, b in zip(p, p[1:]):
                k.cyl(a, b, 0.012, key, n=4, caps=False)
            if tip:
                k.ball(p[-1], 0.024, tip, n=5, m=3)


def mandible(k, x, y, z, L, key, w=0.03):
    with k.part(BODY, nohull=True):
        for s in (-1, 1):
            k.cyl((s * x, y, z), (s * x * 1.25, y - L * 0.6, z), w, key, r1=w * 0.8, n=5)
            k.cyl((s * x * 1.25, y - L * 0.6, z), (s * x * 0.35, y - L, z), w * 0.8, key, r1=0.0, n=5)


def infantry(k):                                   # KARINCA
    k.ball((0, 0.17, 0.19), (0.125, 0.16, 0.115), "ant", n=8, m=5, top=(0.7, "tile"))
    k.ball((0, 0.02, 0.17), (0.07, 0.09, 0.07), "ant_dark", n=7, m=4)
    k.ball((0, -0.145, 0.225), (0.135, 0.12, 0.115), "ant", n=8, m=5, top=(0.7, "tile"))
    eyes(k, 0.068, -0.215, 0.265, 0.046, brow="ant_dark")
    mandible(k, 0.045, -0.24, 0.175, 0.09, "ant_dark", 0.022)
    antenna(k, [(0.05, -0.16, 0.32), (0.09, -0.21, 0.41), (0.12, -0.28, 0.42)], "ant_dark", None)
    legs(k, [(-0.04, .04, .16, (.16, -.10, .2), (.23, -.16)), (0.02, .05, .16, (.17, .03, .21), (.26, .04)),
             (0.07, .04, .16, (.16, .15, .2), (.23, .25))], "ant_dark", "ant_dark", 0.02)


def scout(k):                                      # CEKIRGE
    k.cyl((0, -0.12, 0.23), (0, 0.27, 0.17), 0.085, "hopper", r1=0.03, n=7)
    k.box((0, 0.10, 0.275), (0.11, 0.34, 0.035), "hopper_dark", top=0.5, rot=(-8, 0, 0))
    k.ball((0, -0.17, 0.28), (0.092, 0.09, 0.10), "hopper", n=8, m=5, top=(0.75, "leaf_light"))
    eyes(k, 0.075, -0.20, 0.32, 0.045, look=(0, -1, 0.3))
    antenna(k, [(0.03, -0.2, 0.36), (0.07, -0.18, 0.50), (0.12, -0.10, 0.56)], "hopper_dark", None)
    for s in (-1, 1):                              # iri arka bacak
        with k.part(BUG_A if s < 0 else BUG_B, 0.40):
            k.cyl((s * 0.08, 0.02, 0.20), (s * 0.16, 0.20, 0.42), 0.045, "hopper", r1=0.022, n=5)
            k.cyl((s * 0.16, 0.20, 0.42), (s * 0.18, 0.27, 0.0), 0.018, "hopper_dark", n=4)
    legs(k, [(-0.11, .05, .2, (.14, -.15, .2), (.17, -.22)), (-0.03, .05, .2, (.15, -.03, .2), (.19, -.03))],
         "hopper_dark", "hopper_dark", 0.017)


def soldier(k):                                    # GERGEDAN BOCEGI
    k.ball((0, 0.08, 0.17), (0.235, 0.25, 0.23), "chitin", n=10, m=6, top=(0.82, "chitin_light"), zmin=-0.55)
    with k.part(BODY, nohull=True):                # kanat kini cizgisi
        k.box((0, 0.11, 0.395), (0.02, 0.34, 0.025), "outline")
    k.ball((0, -0.17, 0.20), (0.185, 0.12, 0.155), "chitin_light", n=9, m=5)
    k.ball((0, -0.265, 0.17), (0.11, 0.08, 0.09), "chitin", n=8, m=4)
    k.cyl((0, -0.29, 0.21), (0, -0.40, 0.33), 0.042, "brass", r1=0.030, n=6)
    k.cyl((0, -0.40, 0.33), (0, -0.37, 0.47), 0.030, "brass", r1=0.0, n=6)
    eyes(k, 0.085, -0.315, 0.205, 0.036, brow="outline")
    legs(k, [(-0.12, .12, .13, (.27, -.17, .17), (.31, -.24)), (0.03, .16, .13, (.29, .04, .17), (.34, .04)),
             (0.17, .13, .13, (.26, .22, .17), (.30, .30))], "chitin", "outline", 0.032)


def blind(k):                                      # TESPIH BOCEGI (gozsuz, zirh halkalari)
    prof = [(-0.25, .11, .13), (-0.16, .18, .20), (-0.05, .22, .25), (0.06, .22, .25), (0.17, .18, .20), (0.25, .11, .13)]
    for i in range(len(prof)):
        y, rx, rz = prof[i]
        key = "steel_mid" if i % 2 else "steel_light"
        k.ball((0, y, 0.07), (rx, 0.095, rz), key, n=9, m=5, zmin=-0.15)
    antenna(k, [(0.05, -0.31, 0.13), (0.10, -0.37, 0.16)], "steel_dark", "steel_dark")
    legs(k, [(y, .14, .08, (.235, y, .09), (.265, y - 0.02)) for y in (-0.19, -0.065, 0.065, 0.19)],
         "steel_dark", "steel_dark", 0.018)


def brood(k):                                      # YUMURTA TASIYAN ORUMCEK
    k.ball((0, 0.12, 0.23), (0.17, 0.18, 0.15), "royal", n=9, m=5)
    with k.part(BODY):
        for x, y, z, r in ((0, 0.12, .40, .075), (-.10, .08, .36, .062), (.10, .08, .36, .062), (-.07, .20, .35, .062), (.08, .20, .355, .06)):
            k.ball((x, y, z), (r, r, r * 1.15), "egg", n=7, m=4)
    k.ball((0, -0.12, 0.21), (0.115, 0.11, 0.095), "royal_dark", n=8, m=5)
    eyes(k, 0.052, -0.20, 0.245, 0.042)
    with k.part(BODY, nohull=True):
        for s in (-1, 1):
            k.ball((s * 0.105, -0.165, 0.275), 0.022, "egg", n=5, m=3)
            k.cyl((s * 0.035, -0.21, 0.17), (s * 0.03, -0.25, 0.09), 0.022, "egg", r1=0.0, n=5)
    legs(k, [(-0.15, .08, .2, (.19, -.24, .33), (.23, -.33)), (-0.09, .09, .2, (.25, -.10, .35), (.33, -.12)),
             (-0.04, .09, .2, (.25, .06, .35), (.33, .09)), (0.0, .08, .2, (.2, .2, .33), (.25, .31))],
         "royal_dark", "royal", 0.019)


def queen(k):                                      # KRALICE KARINCA
    k.ball((0, 0.27, 0.38), (0.27, 0.32, 0.26), "royal", n=10, m=6)
    with k.part(BODY, nohull=True):                # altin halkalar
        for y, r in ((0.14, 0.262), (0.27, 0.283), (0.40, 0.262)):
            k.cyl((0, y - 0.02, 0.38), (0, y + 0.02, 0.38), r, "brass", n=12, caps=False)
    k.ball((0, -0.07, 0.40), (0.15, 0.16, 0.15), "royal_dark", n=8, m=5)
    k.ball((0, -0.30, 0.50), (0.21, 0.18, 0.18), "royal", n=9, m=5)
    eyes(k, 0.105, -0.405, 0.555, 0.070, brow="royal_dark")
    mandible(k, 0.075, -0.44, 0.41, 0.15, "brass", 0.036)
    with k.at((0, -0.27, 0.66), (-8, 0, 0)):       # tac
        k.lathe([(0.12, 0), (0.135, 0.06)], ["brass"], n=10, cap1="brass")
        for i in range(5):
            a = math.radians(-90 + 72 * i)
            x, y = 0.11 * math.cos(a), 0.11 * math.sin(a)
            k.cyl((x, y, 0.05), (x * 1.18, y * 1.18, 0.18), 0.036, "brass", r1=0, n=4)
        k.ball((0, -0.135, 0.035), 0.028, "banner", n=5, m=3)
    antenna(k, [(0.10, -0.33, 0.64), (0.20, -0.42, 0.78), (0.25, -0.53, 0.78)], "royal_dark", "brass")
    with k.part(WING, 0.55, nohull=True):          # kisa saltanat kanatlari
        for s in (-1, 1):
            p = [(s * 0.05, 0.0, 0.56), (s * 0.30, 0.12, 0.70), (s * 0.34, 0.34, 0.68), (s * 0.12, 0.30, 0.62)]
            k.face(p, "snow", (0, 0.2, 0)), k.face([(x, y, z - 0.004) for x, y, z in p], "snow", (0, 0.2, 2))
    legs(k, [(-0.17, .10, .37, (.33, -.27, .42), (.44, -.38)), (-0.07, .12, .37, (.38, -.02, .44), (.50, -.02)),
             (0.05, .10, .37, (.34, .24, .42), (.45, .38))], "royal_dark", "royal_dark", 0.036)


def flyer(k):                                      # YABAN ARISI
    z = 0.44
    rings, keys = [], []
    for i, (y, r) in enumerate([(-0.02, .05), (0.05, .105), (0.13, .12), (0.21, .10), (0.28, .06), (0.36, 0)]):
        zz = z - max(0, y - 0.05) * 0.45
        rings.append([(r * math.cos(2 * math.pi * j / 8), y, zz + r * math.sin(2 * math.pi * j / 8)) for j in range(8)] if r else [(0, y, zz)])
        keys.append("wasp" if i % 2 == 0 else "outline")
    k.loft(rings, keys, cap0="wasp")
    k.ball((0, -0.07, z + 0.01), (0.095, 0.095, 0.09), "outline", n=8, m=4)
    k.ball((0, -0.195, z + 0.02), (0.10, 0.085, 0.09), "wasp", n=8, m=5)
    eyes(k, 0.062, -0.245, z + 0.05, 0.042, brow="outline")
    antenna(k, [(0.035, -0.22, z + .10), (0.07, -0.29, z + .18)], "outline", "outline")
    with k.part(WING, z + 0.09, nohull=True):
        for s in (-1, 1):
            for y0, L, w in ((-0.09, 0.31, 0.13), (0.0, 0.22, 0.10)):
                p = [(s * 0.03, y0, z + .09), (s * L * .7, y0 - w * .35, z + .13), (s * L, y0 + w * .25, z + .14), (s * L * .75, y0 + w * .8, z + .13)]
                k.face(p, "snow", (0, 0, 0)), k.face([(a, b, c - .004) for a, b, c in p], "cold_mid", (0, 0, 2))
    with k.part(BODY, nohull=True):
        for s in (-1, 1):
            for y in (-0.10, -0.03):
                k.cyl((s * .04, y, z - .06), (s * .08, y + .05, z - .18), 0.012, "outline", n=4, caps=False)


UNITS = [("infantry", infantry, 0.018, 1100, 0.72), ("scout", scout, 0.018, 1100, 0.72), ("soldier", soldier, 0.02, 1100, 0.82),
         ("blind", blind, 0.018, 1200, 0.75), ("brood", brood, 0.018, 1200, 0.78), ("queen", queen, 0.024, 1700, 1.3),
         ("flyer", flyer, 0.016, 900, 0.7)]


def build():
    out = []
    for name, fn, hull, tris, ext in UNITS:
        k = K(3)
        fn(k)
        out.append(export(k, name, "units", outline=hull, sharp=50, max_tris=tris))
        lo, hi = __import__("fl_lib").bounds(out[-1])
        assert max(hi.x - lo.x, hi.y - lo.y) <= ext, (name, hi - lo)
    return out
