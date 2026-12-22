"""Koy Yolu - 5 kule x 3 seviye + kaideler. Namlu -Y. Kaide z 0..0.36, Mount (0,0,0.36).
  mg Ok Kulesi     ahsap gozcu kulesi, kundakli yay + okcu koylu
  cn Mancinik      tas tabya ustunde mancinik
  sn Gunes Aynasi  tas ayak ustunde pirinc cerceveli ayna
  tm Dumanlik      ari kovani + koruk (yavaslatan duman)
  rd Can Kulesi    ciftekatli can kulesi (destek)
Govde yuvarlak/sekizgen: taret doner, kaide sabit. Boy (kaide dahil) L1 ~0.95, L2 ~1.15, L3 ~1.35."""
import math
import os
import fl_lib as fl
from koy_lib import K, FLAG, TENT, export

MOUNT = 0.36


def ringpts(r, n, spin=0.0):
    return [(r * math.cos(spin + 2 * math.pi * i / n), r * math.sin(spin + 2 * math.pi * i / n)) for i in range(n)]


# ------------------------------------------------------------ kaideler
def stone_foot(k, top="cobble", r=0.41, courses=3):
    prof = [(r + .02, 0)] + [(r - 0.012 * i, 0.12 * i) for i in range(1, courses + 1)]
    pal = ("stone", "stone_light", "stone", "stone_dark")
    k.lathe(prof, lambda g, i: pal[(i * 3 + g * 2) % 4], n=11, spin=.1, cap1=top)


def grass_tufts(k, pts):
    with k.part(0, nohull=True):
        for x, y in pts:
            for d in (-0.03, 0.0, 0.03):
                k.cyl((x + d, y, 0), (x + d * 2.2, y - .01, 0.10 - abs(d)), 0.018, "leaf_light" if d else "leaf", r1=0, n=3, caps=False)


def base_mg(k):
    stone_foot(k, "wood_light", .40, 3)
    for i in range(3):                                   # tas basamak
        k.box((0.0, -0.40 - .035 * (2 - i) + .02, 0.05 + .1 * i), (0.22, 0.09, 0.10), "stone_light")
    grass_tufts(k, [(.38, .22), (-.40, .14), (.30, -.36)])


def base_cn(k):
    stone_foot(k, "dirt", .44, 3)
    for x, y in ringpts(.40, 6, .5):                     # kazik
        if y > -.3:
            k.cyl((x, y, 0.2), (x * 1.02, y * 1.02, .47), .042, "timber", r1=.03, n=5, cap_key="wood_light")
    with k.at((.30, -.30, .0)):
        k.ball((0, 0, .07), .08, "stone_dark", n=6, m=4), k.ball((.10, .10, .06), .07, "stone", n=6, m=4)
        k.ball((.03, .06, .17), .07, "stone_light", n=6, m=4)


def base_sn(k):
    k.lathe([(.43, 0), (.42, .10), (.36, .10), (.35, .22), (.29, .22), (.28, .36)],
            lambda g, i: "stone_light" if g % 2 else ("plaster" if (i + g) % 2 else "whitewash"), n=12, cap1="stone_light")
    for x, y in ringpts(.39, 4, .78):                    # ayciçegi saksilari
        k.lathe_at((x, y, .10), [(.045, 0), (.06, .09)], "tile", n=6)
        with k.part(0, nohull=True):
            k.cyl((x, y, .18), (x, y, .34), .01, "leaf", n=3, caps=False)
            k.cyl((x, y - .01, .34), (x, y - .035, .35), .055, "wasp", n=7), k.cyl((x, y - .035, .35), (x, y - .045, .353), .028, "bark", n=6)


def base_tm(k):
    k.lathe([(.43, 0), (.42, .13), (.40, .20)], ["dirt_dark", "grass_dark"], n=11, cap1="grass", jit=.03)
    k.lathe_at((0, 0, .18), [(.27, 0), (.26, .18)], "stone", n=9)
    for a, s in ((205, 1), (335, .85), (80, .9)):        # hasir kovan
        x, y = .33 * math.cos(math.radians(a)), .33 * math.sin(math.radians(a))
        with k.at((x, y, .17), s=s):
            k.lathe([(.105, 0), (.115, .05), (.105, .10), (.075, .15), (.03, .185), (0, .19)],
                    ["thatch", "thatch_dark", "thatch", "thatch_dark", "thatch"], n=8)
            with k.part(0, nohull=True):
                k.ball((0, -.105, .045), (.028, .018, .024), "pit", n=6, m=3)


def base_rd(k):
    stone_foot(k, "cobble", .40, 3)
    for i in range(3):
        k.box((.40 + .03 * (2 - i) - .02, 0, 0.05 + .1 * i), (0.09, 0.2, 0.10), "stone_light")
    with k.part(0, nohull=True):                         # sarmasik
        for a, z in ((100, .1), (108, .22), (118, .14), (125, .28), (230, .12), (238, .24)):
            k.ball((.40 * math.cos(math.radians(a)), .40 * math.sin(math.radians(a)), z), .06, "leaf" if z < .2 else "leaf_dark", n=6, m=3)


# ------------------------------------------------------------ taretler
def timber_drum(k, h, r=.24, bands=1, key="timber"):
    """Dikey tahtali sekizgen govde."""
    k.lathe([(r + .015, 0), (r - .01, h)], lambda g, i: key if i % 2 else "wood_light", n=10, cap1="timber_dark")
    for b in range(bands):
        z = h * (b + 1) / (bands + 1)
        k.lathe([(r + .025, z - .022), (r + .025, z + .022)], ["timber_dark"], n=10, cap0="timber_dark", cap1="timber_dark")


def deck(k, z, r, rail=True, key="wood_light"):
    k.lathe_at((0, 0, z), [(r, 0), (r, .045)], key, n=8, spin=math.pi / 8)
    k.lathe([(r - .08, z - .06), (r, z)], ["timber_dark"], n=8, spin=math.pi / 8)
    if rail:
        for i, (x, y) in enumerate(ringpts(r - .025, 8, math.pi / 8)):
            if y > -r * .6:
                k.cyl((x, y, z + .04), (x, y, z + .15), .018, "timber_dark", n=4)
        p = [q for q in ringpts(r - .025, 8, math.pi / 8)]
        for i in range(8):
            a, b = p[i], p[(i + 1) % 8]
            if a[1] > -r * .6 and b[1] > -r * .6:
                k.cyl((a[0], a[1], z + .14), (b[0], b[1], z + .14), .016, "timber", n=4, caps=False)


def crossbow(k, z, s, y=-.05, dbl=False):
    with k.at((0, y, z), s=s):
        k.box((0, -.06, 0), (.065, .52, .055), "timber")
        k.cyl((0, .02, -.14), (0, .02, 0), .04, "timber_dark", n=6)
        for sx in (-1, 1):
            k.cyl((0, -.24, .01), (sx * .17, -.20, .02), .028, "steel_mid", n=4)
            k.cyl((sx * .17, -.20, .02), (sx * .27, -.09, .02), .026, "steel_mid", r1=.012, n=4)
            with k.part(0, nohull=True):
                k.cyl((sx * .265, -.095, .025), (0, .06, .04), .007, "canvas", n=3, caps=False)
        for ox in ((-.028, .028) if dbl else (0,)):
            with k.part(0, nohull=True):
                k.cyl((ox, .06, .045), (ox, -.34, .045), .012, "wood_light", n=4)
                k.cyl((ox, -.34, .045), (ox, -.42, .045), .028, "steel_light", r1=0, n=4)


def mg(k, lv):
    h = {1: .20, 2: .34, 3: .44}[lv]
    timber_drum(k, h, .23 + .01 * lv, bands=min(lv, 2))
    deck(k, h, .34 + .02 * lv)
    zd = h + .045
    crossbow(k, zd + .17, .92 + .1 * lv, dbl=lv == 3)
    k.villager((0, .17, zd), {1: "leaf_dark", 2: "cold_mid", 3: "banner"}[lv], s=.86, hat="thatch")
    if lv >= 2:
        for sx in (-1, 1):                                # kalkan + sadak
            k.cyl((sx * (.31 + .02 * lv), .06, zd + .08), (sx * (.345 + .02 * lv), .06, zd + .08), .09, "banner" if lv == 3 else "brass", n=8, cap_key="whitewash")
    if lv == 3:
        k.flag((.24, .27, zd), .52), k.flag((-.24, .27, zd), .46, "wasp")
    return [("Muzzle", (0, -.05 - .42 * (.92 + .1 * lv), zd + .2))]


def cn(k, lv):
    s = .84 + .08 * lv
    k.lathe_at((0, 0, 0), [(.31, 0), (.31, .06)], "timber", n=12)
    k.lathe([(.32, .015), (.32, .045)], ["steel_dark"], n=12)
    with k.at((0, .02, .06), s=s):
        for sx in (-1, 1):                                # yan sase + A ayak
            k.box((sx * .16, 0, .04), (.07, .60, .08), "timber")
            k.cyl((sx * .16, -.18, .06), (sx * .16, 0, .38), .034, "wood_light", n=4)
            k.cyl((sx * .16, .18, .06), (sx * .16, 0, .38), .034, "wood_light", n=4)
            if lv >= 2:
                k.cyl((sx * .16, 0, .38), (sx * .22, 0, .38), .055, "brass" if lv == 3 else "steel_mid", n=7)
        k.box((0, -.24, .04), (.30, .06, .06), "timber_dark"), k.box((0, .24, .04), (.30, .06, .06), "timber_dark")
        k.cyl((-.19, 0, .38), (.19, 0, .38), .03, "timber_dark", n=6)
        # kol: arkada kasik, onde agirlik
        k.cyl((0, -.20, .30), (0, .34, .56), .036, "timber", r1=.028, n=5)
        k.lathe_at((0, .36, .56), [(.03, 0), (.10, .03), (.115, .075)], ["timber_dark", "wood_light"], n=8)
        k.ball((0, .36, .65), .085, "fire_mid" if lv == 3 else "stone_light", n=7, m=4, jit=.05)
        if lv == 3:
            with k.part(TENT, .60, nohull=True):
                for x, y, q in ((0, .36, .22), (.05, .38, .15), (-.05, .35, .16)):
                    k.cyl((x, y, .68), (x * 1.2, y + .01, .68 + q), .055, "fire_out" if x else "fire_mid", r1=0, n=5, caps=False)
        w = .07 + .025 * lv
        k.box((0, -.23, .27), (w * 1.7, w * 1.3, w * 1.7), "steel_dark" if lv > 1 else "stone_dark", top=.85)
    k.villager((.27, .16, .06), "timber" if lv == 1 else "tile", s=.72, hat="thatch" if lv < 3 else "banner", rotz=-15)
    return [("Muzzle", (0, -.25, .55 * s))]


def sn(k, lv):
    h = {1: .12, 2: .22, 3: .30}[lv]
    k.lathe([(.22, 0), (.17, h * .5), (.20, h)], ["whitewash", "plaster"], n=10, cap1="brass")
    k.lathe([(.215, h - .02), (.215, h + .03)], ["brass"], n=10, cap1="brass", cap0="brass")
    r = .20 + .035 * lv
    zc = h + .06 + r + .05
    for sx in (-1, 1):                                    # catal
        k.cyl((sx * .10, 0, h), (sx * (r + .05), 0, zc - .06), .03, "brass", n=5)
        k.ball((sx * (r + .05), 0, zc), .045, "brass", n=6, m=3)
    with k.at((0, 0, zc), (90 - 22, 0, 0)):               # ayna: yuzu -Y ve biraz yukari (yerel +Z)
        n = 14
        k.lathe([(r + .045, -.035), (r + .045, .03), (r - .01, .03), (r - .02, .008)], ["brass", "brass", "timber_dark"], n=n, cap0="timber", cap1="cold_mid")
        with k.part(0, nohull=True):
            k.disc((0, 0, .012), r - .05, "snow", n=n)
            k.disc((-.01, .01, .016), r * .45, "fire_core", n=10)
        if lv >= 2:                                       # gunes isinlari
            for i in range(8 if lv == 2 else 12):
                a = 2 * math.pi * i / (8 if lv == 2 else 12)
                c, s = math.cos(a), math.sin(a)
                k.cyl((c * (r + .03), s * (r + .03), 0), (c * (r + .12 + .02 * lv), s * (r + .12 + .02 * lv), 0), .036, "wasp", r1=0, n=4)
    if lv == 3:                                           # odak mercegi
        k.cyl((0, -.05, h + .02), (0, -.33, zc - .10), .02, "brass", n=5)
        k.ball((0, -.36, zc - .02), (.085, .05, .085), "cold_mid", n=8, m=5)
    k.villager((.0, .24, 0.0), "whitewash", s=.70, hat="tile")
    return [("Muzzle", (0, -.40 if lv == 3 else -.12, zc))]


def tm(k, lv):
    """Dumanlik: tas ocak + koruk; ari ustasi. Destek kulesi, donmez."""
    h = {1: .20, 2: .30, 3: .38}[lv]
    k.lathe([(.25, 0), (.23, h), (.13, h + .12)], lambda g, i: ("tile" if (i + g) % 2 else "tile_dark") if g else ("stone" if i % 2 else "stone_light"), n=9)
    k.lathe([(.13, h + .10), (.15, h + .15 + .03 * lv), (.12, h + .15 + .03 * lv)], ["steel_dark", "pit"], n=9, cap1="pit")
    with k.part(0, nohull=True):                          # ocak agzi
        k.box((0, -.235, .09), (.17, .05, .13), "pit", top=.8), k.box((0, -.25, .06), (.11, .04, .06), "fire_mid", top=.5)
    zt = h + .15 + .03 * lv
    with k.part(TENT, zt):                                # duman bulutlari
        for i, (x, y, z, r) in enumerate([(0, 0, .06, .10), (.07, .03, .19, .115), (-.05, 0, .31, .09), (.06, .02, .41, .065)][:lv + 1]):
            k.ball((x, y, zt + z), r, "whitewash" if i % 2 else "stone_light", n=8, m=5, jit=.03)
    k.box((.30, .10, .10), (.17, .22, .12), "timber", rot=(0, 0, 20)), k.box((.30, .10, .19), (.13, .18, .07), "canvas", top=.7, rot=(0, 0, 20))
    k.villager((-.31, .0, -.17), "canvas", hat="veil", s=.84, rotz=20)
    if lv == 3:
        for sx in (-1, 1):
            k.lathe_at((sx * .17, .19, h - .02), [(.07, 0), (.08, .05), (.06, .11), (0, .15)], ["thatch", "thatch_dark", "thatch"], n=7)
    return []


def rd(k, lv):
    """Can Kulesi: tas govde, acik can kati, kiremit kulah. Destek, donmez."""
    h = {1: .16, 2: .28, 3: .40}[lv]
    w = .36
    k.box((0, 0, h / 2), (w, w, h), "whitewash", top=.96)
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.box((sx * w * .48, sy * w * .48, h / 2), (.06, .06, h), "stone")
    k.box((0, 0, h + .02), (w + .08, w + .08, .05), "timber")
    b = h + .045
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.box((sx * .155, sy * .155, b + .13), (.045, .045, .26), "timber_dark")
    bells = [(0, 1.0)] if lv < 3 else [(0, 1.18)]
    for x, s in bells:
        with k.at((x, 0, b + .06), s=s * (.92 + .04 * lv)):
            k.lathe([(.115, 0), (.095, .03), (.075, .11), (.045, .16), (0, .175)], ["brass"] * 4, n=9, cap0="pit")
            k.ball((0, 0, -.01), .028, "steel_dark", n=5, m=3)
    r0 = b + .26
    k.lathe_at((0, 0, r0), [(.33, -.02), (.29, .03), (.15, .17), (0, .29 + .03 * lv)], ["tile_dark", "tile", "tile"], n=4, spin=math.pi / 4)
    k.ball((0, 0, r0 + .31 + .03 * lv), .035, "brass", n=6, m=3)
    with k.part(0, nohull=True):
        k.box((0, -w * .49, h * .45), (.10, .03, min(.18, h * .7)), "timber_dark")
    if lv >= 2:
        k.flag((0, 0, r0 + .30), .30, "banner" if lv == 3 else "wasp")
    if lv == 3:
        for sx in (-1, 1):
            k.gable((sx * .20, 0, .16), (.18, .20, .10), "tile", "whitewash", over=.02, th=.03, axis="y")
            k.box((sx * .20, 0, .08), (.16, .18, .16), "whitewash")
    k.villager((-.27, -.20, -.0), "royal", s=.62, hat="thatch", arms="up")
    return []


T = {"mg": (base_mg, mg), "cn": (base_cn, cn), "sn": (base_sn, sn), "tm": (base_tm, tm), "rd": (base_rd, rd)}


def build():
    out = {}
    for code, (bf, tf) in T.items():
        k = K(5)
        bf(k)
        out[code, 0] = export(k, code + "_base", "towers", outline=.02, max_tris=1300, empties=[("Mount", (0, 0, MOUNT))])
        for lv in (1, 2, 3):
            k = K(7)
            e = tf(k, lv)
            if code == "mg" and lv == 3:
                x, y, z = e[0][1]
                e += [("MuzzleL", (-.03, y, z)), ("MuzzleR", (.03, y, z))]
            out[code, lv] = export(k, "%s_L%d" % (code, lv), "towers", outline=.02, max_tris=2300, empties=e, centered=True)
    return out


def preview(r, pv):
    from base_v2 import _compose
    w = [_compose([(r[c, 0], (0, 0, 0)), (r[c, lv], (0, 0, MOUNT))], "pv_%s%d" % (c, lv)) for c in T for lv in (1, 2, 3)]
    fl.preview(w, os.path.join(pv, "towers.png"), spacing=1.15, size=(2000, 460), eye=(0, -1, 0.9), zoom=2.3)
    fl.preview([w[2], w[5], w[8], w[11], w[14]], os.path.join(pv, "towers3.png"), spacing=1.15, size=(1800, 700), eye=(0, -1, 0.9), zoom=1.75)
