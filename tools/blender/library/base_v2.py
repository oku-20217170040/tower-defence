"""Us v2 (3D): "Vadi Karakolu" - at nali, tas-ahsap karakol.
Spec: docs/specs/2026-12-10-gorsel-yon.md bolum 9.

Eski base.py'ye (2D sprite + ilk 3D deneme) DOKUNULMAZ. Burasi sifirdan, dogrudan
hucre biriminde modellenir (S3 olcekleme hilesi YOK). Hicbir parca hazard/core/
armor/civata/anten kullanmaz.

Koordinat (BaseGateGeometry.cs ile sozlesme, o dosya DEGISMEZ):
  origin = yapinin zemin merkezi = us hucresi + CenterUp (0, 1.2); 1 birim = 1 hucre;
  kuzey +Y, yukari +Z. Door = (0, 1.0, 0); Inside = (0, 0.62) kapi gecidinin icinde;
  halka yol merkez elipsi (1.628 x 1.475), yarim genislik 0.26.

Cikti (tools/blender/out3d_v2/base/):
  home_castle.fbx      kale + bos objeler Door, Portcullis, FlagTop, Smoke0/1/2, HitFx
  home_portcullis.fbx  parmakli kapi (ayri parca; origin = alt orta; acilinca z +PORT_LIFT)
  home_ground.fbx      halka yol + kapi onu rampasi + cevre dekoru (kontursuz)
UV1 (ruzgar): UV1.x = WIND_FLAG (5) bayrak, WIND_TENT (6) cadir kanvasi; UV1.y = baglanti z.
"""
import math
import random

import bmesh
import bpy
from mathutils import Vector

import fl_lib as fl

# ---- BaseGateGeometry ile capraz sabitler
GATE_DOOR_UP = 1.0
INSIDE_UP = 0.62
ROAD_X, ROAD_Y = 1.628, 1.475
ROAD_HALF = 0.26
STRUCT_MAX_X = ROAD_X - ROAD_HALF - 0.10
STRUCT_MAX_Y = ROAD_Y - ROAD_HALF - 0.10
GATE_W, GATE_H = 0.72, 0.95
GATE_TOWER_X, GATE_TOWER_Y, GATE_TOWER_R = 0.62, 0.78, 0.22
PORT_LIFT = 0.90
WIND_FLAG, WIND_TENT = 5, 6
CASTLE_MAX, PORT_MAX, GROUND_MAX = 3700, 300, 600     # toplam <= 4600 (rapor: <= 4500 hedef)

TOP = 0.08            # holük (avlu) ust yuksekligi
WALL_A, WALL_B = 1.02, 0.88   # sur merkez elipsi
KEEP = (-0.42, -0.18)    # bati yana kaydirildi: oyun kamerasi kapiyi gorsun


# ============================================================ mesh kurucu

def _newell(pts):
    n = Vector((0, 0, 0))
    for i in range(len(pts)):
        a, b = Vector(pts[i]), Vector(pts[(i + 1) % len(pts)])
        n.x += (a.y - b.y) * (a.z + b.z)
        n.y += (a.z - b.z) * (a.x + b.x)
        n.z += (a.x - b.x) * (a.y + b.y)
    return n


class MB:
    """Duz yuzlu mesh toplayici; yuz yonu, katinin icindeki `ref` noktasindan disa."""

    def __init__(self):
        self.f, self.k = [], []
        self.v = []

    def face(self, pts, key, ref=None):
        pts = [tuple(p) for p in pts]
        if ref is not None:
            c = sum((Vector(p) for p in pts), Vector()) / len(pts)
            if _newell(pts).dot(c - Vector(ref)) < 0:
                pts = pts[::-1]
        base = len(self.v)
        self.v += pts
        self.f.append(list(range(base, base + len(pts))))
        self.k.append(key)

    def build(self, c, name, nohull=False, uv1=None):
        me = bpy.data.meshes.new(name)
        me.from_pydata(self.v, [], self.f)
        me.update()
        keys = []
        for k in self.k:
            if k not in keys:
                keys.append(k)
        for k in keys:
            me.materials.append(fl.toon(k))
        for p, k in zip(me.polygons, self.k):
            p.material_index = keys.index(k)
            p.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        c.objects.link(ob)
        if nohull:
            ob[fl.NOHULL_PROP] = 1
        if uv1:
            ob[fl.UV1_PROP] = (float(uv1[0]), float(uv1[1]))
        return ob


def frust4(mb, base, sx, sy, sz, key, ang=0.0, top=1.0, bottom=False, tkey=None):
    """Dikdortgen prizma/kesik piramit; tabani base'te (z ekseni), top=0 -> sivri uc.
    sz negatif = asagi dogru (sivri uc asagi)."""
    x, y, z = base
    ca, sa = math.cos(ang), math.sin(ang)

    def P(u, v, w, s):
        return (x + ca * u * s - sa * v * s, y + sa * u * s + ca * v * s, z + w)
    b = [P(-sx / 2, -sy / 2, 0, 1), P(sx / 2, -sy / 2, 0, 1), P(sx / 2, sy / 2, 0, 1), P(-sx / 2, sy / 2, 0, 1)]
    ref = (x, y, z + sz / 2)
    if top <= 1e-6:
        apex = (x, y, z + sz)
        for i in range(4):
            mb.face([b[i], b[(i + 1) % 4], apex], tkey or key, ref)
    else:
        t = [P(-sx / 2, -sy / 2, sz, top), P(sx / 2, -sy / 2, sz, top),
             P(sx / 2, sy / 2, sz, top), P(-sx / 2, sy / 2, sz, top)]
        for i in range(4):
            mb.face([b[i], b[(i + 1) % 4], t[(i + 1) % 4], t[i]], key, ref)
        mb.face(t, tkey or key, ref)
    if bottom:
        mb.face(b, key, ref)


def cyl_axis(mb, p0, p1, r, n, key, caps=True, r1=None, rot=0.0):
    """p0 -> p1 eksenli silindir (r1: p1 ucundaki yaricap)."""
    a, b = Vector(p0), Vector(p1)
    ax = (b - a).normalized()
    helper = Vector((0, 0, 1)) if abs(ax.z) < 0.9 else Vector((1, 0, 0))
    u = ax.cross(helper).normalized()
    v = ax.cross(u).normalized()
    r1 = r if r1 is None else r1
    ring0 = [a + (u * math.cos(rot + 2 * math.pi * i / n) + v * math.sin(rot + 2 * math.pi * i / n)) * r for i in range(n)]
    ring1 = [b + (u * math.cos(rot + 2 * math.pi * i / n) + v * math.sin(rot + 2 * math.pi * i / n)) * r1 for i in range(n)]
    ref = (a + b) / 2
    for i in range(n):
        j = (i + 1) % n
        mb.face([ring0[i], ring0[j], ring1[j], ring1[i]], key, ref)
    if caps:
        mb.face(ring0, key, ref)
        if r1 > 1e-6:
            mb.face(ring1, key, ref)


def loft(mb, rings, keyfn, axis_xy, cap_top=None, cap_bottom=None):
    """rings = [(z, [(x, y)...]), ...] ayni kose sayisi. keyfn(band, i) -> anahtar."""
    cx, cy = axis_xy
    for g in range(len(rings) - 1):
        z0, p0 = rings[g]
        z1, p1 = rings[g + 1]
        n = len(p0)
        ref = (cx, cy, (z0 + z1) / 2)
        for i in range(n):
            j = (i + 1) % n
            mb.face([(p0[i][0], p0[i][1], z0), (p0[j][0], p0[j][1], z0),
                     (p1[j][0], p1[j][1], z1), (p1[i][0], p1[i][1], z1)], keyfn(g, i), ref)
    if cap_top:
        z, p = rings[-1]
        mb.face([(x, y, z) for x, y in p], cap_top, (cx, cy, z - 0.01))
    if cap_bottom:
        z, p = rings[0]
        mb.face([(x, y, z) for x, y in p], cap_bottom, (cx, cy, z + 0.01))


def circle(cx, cy, r, n, spin=0.0):
    return [(cx + r * math.cos(spin + 2 * math.pi * i / n), cy + r * math.sin(spin + 2 * math.pi * i / n))
            for i in range(n)]


def csq(cx, cy, h, ch):
    """Kose pahli kare (8 nokta)."""
    return [(cx + h - ch, cy - h), (cx + h, cy - h + ch), (cx + h, cy + h - ch), (cx + h - ch, cy + h),
            (cx - h + ch, cy + h), (cx - h, cy + h - ch), (cx - h, cy - h + ch), (cx - h + ch, cy - h)]


def ell(a, b, t):
    return (a * math.cos(t), b * math.sin(t))


def enorm(a, b, t):
    x, y = math.cos(t) / a, math.sin(t) / b
    m = math.hypot(x, y)
    return (x / m, y / m)


def masonry(j, row):
    """Taş sirasi: 3 blokta 1'i acik (stone_light), yoksa stone."""
    return "stone_light" if (j + 2 * row) % 3 == 0 else "stone"


# ================================================================ parcalar

def mound(c):
    """1. Holuk: tas kapli toprak set. Ust cobble, sev stone_dark/stone, 2 sira."""
    mb = MB()
    n = 28
    rng = random.Random(3)
    base = (1.26, 1.10)
    topr = (1.16, 1.00)
    midr = (1.215, 1.05)
    rings = []
    for (a, b, z) in ((base[0], base[1], 0.0), (midr[0], midr[1], TOP * 0.5), (topr[0], topr[1], TOP)):
        rings.append((z, [(a * math.cos(2 * math.pi * i / n) * (1 + rng.uniform(-0.012, 0.012)),
                           b * math.sin(2 * math.pi * i / n) * (1 + rng.uniform(-0.012, 0.012))) for i in range(n)]))
    # jitter: ust halka sabit (duvar tabani ile cakisma), alt iki halka oynak
    rings[2] = (TOP, [(topr[0] * math.cos(2 * math.pi * i / n), topr[1] * math.sin(2 * math.pi * i / n)) for i in range(n)])
    loft(mb, rings, lambda g, i: ("stone_dark" if (i + g) % 2 == 0 else "stone"), (0, 0))
    # ust yuz: yelpaze ucgen, cobble (iki tonlu)
    z, p = rings[2]
    for i in range(n):
        j = (i + 1) % n
        mb.face([(0, 0, z), (p[i][0], p[i][1], z), (p[j][0], p[j][1], z)],
                "stone_dark" if i in (3, 11, 19) else "cobble", (0, 0, z - 0.01))
    return mb.build(c, "mound", nohull=True)


def mound_rocks(c):
    """Holuk eteginde dokulmus tas (kucuk, kontursuz)."""
    mb = MB()
    spots = []
    for tdeg, r in ((205, 0.07), (222, 0.06), (338, 0.07), (352, 0.05), (165, 0.06), (300, 0.05)):
        t = math.radians(tdeg)
        spots.append((1.19 * math.cos(t), 1.03 * math.sin(t), r))
    for i, (x, y, r) in enumerate(spots):
        frust4(mb, (x, y, 0.0), r * 2.0, r * 1.6, r * 1.1, "stone" if i % 2 else "stone_dark",
               ang=i * 0.9, top=0.55)
    return mb.build(c, "mound_rocks", nohull=True)


def _wall_ring(A, B, t, H):
    cx, cy = ell(A, B, t)
    nx, ny = enorm(A, B, t)
    mid = (0.10 + H) / 2

    def P(d, z):
        return (cx + nx * d, cy + ny * d, z)
    return [P(0.11, 0.0), P(0.105, 0.10), P(0.095, mid), P(0.085, H), P(-0.085, H), P(-0.105, 0.0)]


def wall_arc(mb, c, t0, t1, nseg, H, caps=(False, False), merlon=True, seed=0):
    """Konik kesitli, tas sirali sur yayi (merkez elips WALL_A x WALL_B)."""
    for j in range(nseg):
        ta = math.radians(t0 + (t1 - t0) * j / nseg)
        tb = math.radians(t0 + (t1 - t0) * (j + 1) / nseg)
        ra, rb = _wall_ring(WALL_A, WALL_B, ta, H), _wall_ring(WALL_A, WALL_B, tb, H)
        tm = (ta + tb) / 2
        mcx, mcy = ell(WALL_A, WALL_B, tm)
        ref = (mcx, mcy, H / 2)
        keys = ["stone_dark", masonry(j + seed, 0), masonry(j + seed, 1), "stone_light", "stone"]
        for q in range(5):
            mb.face([ra[q], rb[q], rb[q + 1], ra[q + 1]], keys[q], ref)
        if j == 0 and caps[0]:
            mb.face(ra, "stone", ref)
        if j == nseg - 1 and caps[1]:
            mb.face(rb, "stone", ref)
        if merlon and H >= 0.56:
            nx, ny = enorm(WALL_A, WALL_B, tm)
            tang = math.atan2(WALL_B * math.cos(tm), -WALL_A * math.sin(tm))
            frust4(mb, (mcx + nx * 0.055, mcy + ny * 0.055, H), 0.11, 0.06, 0.11, "stone", ang=tang,
                   tkey="stone_light")


def walls(c):
    """2-3. Kuzey sur (h 0.75, mazgalli) + yan surlar guneye 0.75 -> 0.575 -> 0.40."""
    mb = MB()
    # dogu: guney ucundan kuzeye; bati: ayna
    east = [(-55, -29, 2, 0.40), (-29, -3, 2, 0.575), (-3, 23, 2, 0.75), (23, 66, 3, 0.75)]
    west = [(114, 157, 3, 0.75), (157, 183, 2, 0.75), (183, 209, 2, 0.575), (209, 235, 2, 0.40)]
    for k, (t0, t1, ns, H) in enumerate(east):
        wall_arc(mb, c, t0, t1, ns, H, caps=(k == 0 or k > 0, False), seed=k)
    for k, (t0, t1, ns, H) in enumerate(west):
        wall_arc(mb, c, t0, t1, ns, H, caps=(False, k == len(west) - 1 or True), seed=k + 1)
    return mb.build(c, "walls")


def south_closure(c):
    """4. Guney kapanis: kum torbasi + palisat; ortada 0.49'luk aciklik ve 3 basamak."""
    mb = MB()

    def bag_ring(t):
        cx, cy = ell(WALL_A, WALL_B, t)
        nx, ny = enorm(WALL_A, WALL_B, t)
        prof = [(0.11, 0.0), (0.10, 0.10), (0.09, 0.20), (0.075, 0.30), (-0.075, 0.30), (-0.11, 0.0)]
        return [(cx + nx * d, cy + ny * d, z) for d, z in prof]
    arms = [(235, 245.5, "bag"), (245.5, 256, "stake"), (284, 294.5, "stake"), (294.5, 305, "bag")]
    for k, (t0, t1, kind) in enumerate(arms):
        ta, tb = math.radians(t0), math.radians(t1)
        ra, rb = bag_ring(ta), bag_ring(tb)
        tm = (ta + tb) / 2
        mcx, mcy = ell(WALL_A, WALL_B, tm)
        ref = (mcx, mcy, 0.15)
        if kind == "bag":
            keys = ["canvas" if k % 2 else "sandbag", "sandbag", "canvas", "sandbag", "sandbag"]
            for q in range(5):
                mb.face([ra[q], rb[q], rb[q + 1], ra[q + 1]], keys[q], ref)
            if k == 0:
                mb.face(ra, "sandbag", ref)
            else:
                mb.face(rb, "sandbag", ref)
        else:
            # palisat: uc kazik + alcak kum torbasi tabani
            mb.face([ra[0], rb[0], rb[1], ra[1]], "sandbag", ref)
            mb.face([ra[1], rb[1], rb[2], ra[2]], "canvas", ref)
            mb.face([ra[2], rb[2], rb[5], ra[5]], "sandbag", ref)
            for s in range(3):
                tt = ta + (tb - ta) * (s + 0.5) / 3
                cx, cy = ell(WALL_A, WALL_B, tt)
                h = (0.42, 0.50, 0.45)[(s + k) % 3]
                frust4(mb, (cx, cy, 0.12), 0.05, 0.05, h, "timber", ang=tt, tkey="timber")
                frust4(mb, (cx, cy, 0.12 + h), 0.05, 0.05, 0.10, "timber_dark", ang=tt, top=0.0)
    # aciklik kenar direkleri
    for tt in (math.radians(256), math.radians(284)):
        cx, cy = ell(WALL_A, WALL_B, tt)
        frust4(mb, (cx, cy, 0.0), 0.07, 0.07, 0.55, "timber_dark", ang=tt)
        frust4(mb, (cx, cy, 0.55), 0.07, 0.07, 0.09, "timber", ang=tt, top=0.0)
    # 3 basamak (guneye inen)
    cx, cy = ell(WALL_A, WALL_B, math.radians(270))
    for s in range(3):
        frust4(mb, (cx, cy - 0.03 - 0.05 * s, 0.0), 0.46, 0.08, 0.026 * (3 - s) + 0.01, "timber")
    return mb.build(c, "south_closure")


def gate_towers(c):
    """5. Kapi kuleleri x2: konik tas govde, ahsap cikma, uc basamakli kiremit cati."""
    mb = MB()
    n = 10
    for sx in (-1, 1):
        cx, cy = sx * GATE_TOWER_X, GATE_TOWER_Y
        r0, r1 = GATE_TOWER_R, 0.19
        zs = [0.0, 0.12, 0.564, 1.007, 1.45]
        rs = [r0 + 0.01, r0, r0 * 0.95 + r1 * 0.05, (r0 + r1) / 2 - 0.0, r1]
        rings = [(z, circle(cx, cy, r, n)) for z, r in zip(zs, rs)]
        loft(mb, rings, lambda g, i: "stone_dark" if g == 0 else
             ("stone_light" if (i + 2 * g + (sx > 0)) % 3 == 0 else "stone"), (cx, cy))
        # okcu mazgali (guneye bakan, koyu)
        frust4(mb, (cx, cy - r0 * 0.93, 0.80), 0.045, 0.02, 0.17, "rubber")
        # ahsap cikma
        h_rings = [(1.43, circle(cx, cy, 0.195, n)), (1.50, circle(cx, cy, 0.245, n)),
                   (1.60, circle(cx, cy, 0.245, n))]
        loft(mb, h_rings, lambda g, i: "timber_dark" if g == 0 else ("timber" if i % 2 else "timber_dark"), (cx, cy))
        # cati: uc basamak
        tiers = [((1.58, 0.25), (1.70, 0.21), "roof"), ((1.68, 0.225), (1.80, 0.15), "roof_dark"),
                 ((1.78, 0.165), (1.85, 0.0), "roof")]
        for (z0, ra), (z1, rb), key in tiers:
            if rb <= 1e-6:
                ring = circle(cx, cy, ra, n)
                for i in range(n):
                    j = (i + 1) % n
                    mb.face([(ring[i][0], ring[i][1], z0), (ring[j][0], ring[j][1], z0), (cx, cy, z1)],
                            key, (cx, cy, z0 - 0.01))
            else:
                loft(mb, [(z0, circle(cx, cy, ra, n)), (z1, circle(cx, cy, rb, n))],
                     lambda g, i, key=key: key, (cx, cy))
    return mb.build(c, "gate_towers")


def _arch_pts(w, z_sh, n=6):
    """Kemer: (x, z) noktalari sol omuzdan sag omuza; yaricap w/2."""
    r = w / 2
    return [(-r * math.cos(math.pi * k / n), z_sh + r * math.sin(math.pi * k / n)) for k in range(n + 1)]


def gatehouse(c):
    """6-7. Kapi evi: iki kule arasi, on yuz y = 1.0, kemerli 0.72 x 0.95 aciklik +
    karanlik gecit (y 0.62..1.0) + ahsap galeri."""
    mb = MB()
    hw = GATE_TOWER_X - GATE_TOWER_R * 0.0 - 0.22       # kule yuzleri arasi: +-0.40
    hw = 0.40
    H = 1.15
    y_front, y_back = 1.0, INSIDE_UP
    r = GATE_W / 2
    z_sh = GATE_H - r
    arch = _arch_pts(GATE_W, z_sh, 6)
    for y, sgn in ((y_front, 1), (y_back, -1)):
        ref = (0, y - sgn * 0.19, 0.5)
        # payeler (aciklik ile kule arasindaki 0.04'luk seritler)
        mb.face([(-hw, y, 0), (-r, y, 0), (-r, y, z_sh), (-hw, y, z_sh)], "stone", ref)
        mb.face([(r, y, 0), (hw, y, 0), (hw, y, z_sh), (r, y, z_sh)], "stone", ref)
        # kemer ustu: omuz seviyesinden tepeye dikey seritler (alternatif acik = kemer taslari)
        xs = [p[0] for p in arch]
        edges = [-hw] + [x for x in xs] + [hw]
        # sol omuz ust blok, sag omuz ust blok
        mb.face([(-hw, y, z_sh), (-r, y, z_sh), (-r, y, H), (-hw, y, H)], "stone", ref)
        mb.face([(r, y, z_sh), (hw, y, z_sh), (hw, y, H), (r, y, H)], "stone", ref)
        for k in range(len(arch) - 1):
            (x0, z0), (x1, z1) = arch[k], arch[k + 1]
            mb.face([(x0, y, z0), (x1, y, z1), (x1, y, H), (x0, y, H)],
                    "stone_light" if k % 2 == 0 else "stone", ref)
    # gecit: yan duvarlar, kemer tavani, zemin (hepsi karanlik)
    ref = (0, 0.81, 0.4)
    mb.face([(-r, y_back, 0), (-r, y_front, 0), (-r, y_front, z_sh), (-r, y_back, z_sh)], "rubber", ref)
    mb.face([(r, y_back, 0), (r, y_front, 0), (r, y_front, z_sh), (r, y_back, z_sh)], "rubber", ref)
    for k in range(len(arch) - 1):
        (x0, z0), (x1, z1) = arch[k], arch[k + 1]
        mb.face([(x0, y_back, z0), (x1, y_back, z1), (x1, y_front, z1), (x0, y_front, z0)], "rubber", ref)
    mb.face([(-r, y_back, 0.0), (r, y_back, 0.0), (r, y_front, 0.0), (-r, y_front, 0.0)], "rubber", ref)
    # cati yuzu (duz) + saçak
    mb.face([(-hw, y_back, H), (hw, y_back, H), (hw, y_front, H), (-hw, y_front, H)], "stone_light",
            (0, 0.81, H - 0.1))
    # ahsap galeri: on yuz ustunde cikinti
    frust4(mb, (0, y_front + 0.02, H), 0.84, 0.12, 0.05, "timber")
    for x in (-0.36, -0.12, 0.12, 0.36):
        frust4(mb, (x, y_front + 0.02, H + 0.05), 0.045, 0.06, 0.12, "timber_dark")
    frust4(mb, (0, y_front + 0.02, H + 0.17), 0.84, 0.12, 0.04, "timber")
    # kemer altinda isik: giris esigi
    frust4(mb, (0, y_front + 0.07, 0.0), 0.60, 0.14, 0.012, "cobble")
    return mb.build(c, "gatehouse")


def keep(c):
    """9. Ic kale (donjon): tas alt kat, ahsap balkon, sivali ust kat + kirisler,
    uc basamakli piramit kiremit cati."""
    mb = MB()
    kx, ky = KEEP
    lo_rings = [(0.0, csq(kx, ky, 0.395, 0.06)), (0.10, csq(kx, ky, 0.38, 0.06)),
                (0.34, csq(kx, ky, 0.37, 0.06)), (0.57, csq(kx, ky, 0.36, 0.06)),
                (0.80, csq(kx, ky, 0.35, 0.06))]
    loft(mb, lo_rings, lambda g, i: "stone_dark" if g == 0 else
         ("stone_light" if (i + 2 * g) % 3 == 0 else "stone"), (kx, ky))
    # balkon plakasi
    bal = [(0.80, csq(kx, ky, 0.43, 0.065)), (0.86, csq(kx, ky, 0.43, 0.065))]
    loft(mb, bal, lambda g, i: "timber_dark", (kx, ky), cap_top="timber")
    for sx in (-1, 1):
        for sy in (-1, 1):
            frust4(mb, (kx + sx * 0.395, ky + sy * 0.395, 0.86), 0.04, 0.04, 0.13, "timber_dark")
    for (dx, dy, sx_, sy_) in ((0, -0.395, 0.79, 0.025), (-0.395, 0, 0.025, 0.79), (0.395, 0, 0.025, 0.79)):
        frust4(mb, (kx + dx, ky + dy, 0.97), sx_, sy_, 0.03, "timber")
    # ust kat: siva
    up = [(0.86, csq(kx, ky, 0.335, 0.05)), (1.23, csq(kx, ky, 0.33, 0.05)), (1.60, csq(kx, ky, 0.315, 0.05))]
    loft(mb, up, lambda g, i: "plaster", (kx, ky))
    # ahsap kirisler (guney/bati/dogu yuzler)
    for sx in (-1, 0, 1):
        frust4(mb, (kx + sx * 0.28, ky - 0.335, 0.88), 0.04, 0.025, 0.72, "timber_dark")
    frust4(mb, (kx, ky - 0.335, 1.18), 0.62, 0.025, 0.04, "timber_dark")
    for sx in (-1, 1):
        frust4(mb, (kx + sx * 0.335, ky, 0.88), 0.025, 0.04, 0.72, "timber_dark")
        frust4(mb, (kx + sx * 0.335, ky, 1.18), 0.025, 0.62, 0.04, "timber_dark")
    # pencereler
    for sx in (-0.16, 0.16):
        frust4(mb, (kx + sx, ky - 0.345, 1.28), 0.09, 0.015, 0.14, "rubber")
    frust4(mb, (kx, ky - 0.372, 0.40), 0.12, 0.015, 0.20, "rubber")      # alt kat kapi
    # cati: uc basamak
    roof = [(1.58, 0.46, 1.70, 0.39, "roof"), (1.68, 0.38, 1.82, 0.27, "roof_dark"),
            (1.80, 0.27, 2.00, 0.0, "roof")]
    for z0, h0, z1, h1, key in roof:
        frust4(mb, (kx, ky, z0), h0 * 2, h0 * 2, z1 - z0, key, top=(h1 / h0) if h1 > 0 else 0.0)
    return mb.build(c, "keep")


def flag(c):
    """10. Bayrak: direk + dalgalanan flama (UV1.x = WIND_FLAG, y = baglanti z)."""
    kx, ky = KEEP
    pole = MB()
    cyl_axis(pole, (kx, ky, 1.99), (kx, ky, 2.55), 0.014, 5, "timber_dark")
    ob = pole.build(c, "flag_pole")
    fm = MB()
    z_top = 2.48
    cols = [0.0, 0.11, 0.23, 0.35]
    hi = [z_top, z_top - 0.005, z_top - 0.02, z_top - 0.06]
    lo = [z_top - 0.20, z_top - 0.18, z_top - 0.13, z_top - 0.07]
    for i in range(3):
        ptsf = [(kx + 0.014 + cols[i], ky, lo[i]), (kx + 0.014 + cols[i + 1], ky, lo[i + 1]),
                (kx + 0.014 + cols[i + 1], ky, hi[i + 1]), (kx + 0.014 + cols[i], ky, hi[i])]
        fm.face([(p[0], p[1] - 0.002, p[2]) for p in ptsf], "banner", (kx, ky - 1, z_top))   # on (guney) yuz
        fm.face([(p[0], p[1] + 0.002, p[2]) for p in ptsf], "banner", (kx, ky + 1, z_top))  # arka yuz
    fo = fm.build(c, "flag_cloth", nohull=False, uv1=(WIND_FLAG, 2.30))
    return [ob, fo]


def _tent(mb, x, y, ang, key, wind_dummy=None):
    L, W, Hh = 0.34, 0.30, 0.22
    ca, sa = math.cos(ang), math.sin(ang)

    def P(u, v, z):
        return (x + ca * u - sa * v, y + sa * u + ca * v, TOP + z)
    a0, a1 = P(-W / 2, -L / 2, 0), P(-W / 2, L / 2, 0)
    b0, b1 = P(W / 2, -L / 2, 0), P(W / 2, L / 2, 0)
    r0, r1 = P(0, -L / 2, Hh), P(0, L / 2, Hh)
    ref = (x, y, TOP + 0.08)
    mb.face([a0, a1, r1, r0], key, ref)
    mb.face([b0, b1, r1, r0], key, ref)
    mb.face([a0, b0, r0], key, ref)
    mb.face([a1, b1, r1], key, ref)
    f0, f1 = P(-0.05, -L / 2 - 0.004, 0), P(0.05, -L / 2 - 0.004, 0)
    mb.face([f0, f1, P(0.03, -L / 2 - 0.004, 0.12), P(-0.03, -L / 2 - 0.004, 0.12)], "rubber", (x, y, TOP + 0.08))


def yard(c):
    """11. Avlu sahnesi (8-10 obje, hepsi <= 0.35): iki cadir, sandik yigini, kum torbali
    top mevzisi, fici, kamp atesi. Kapi ekseni (|x| < 0.2, y > 0.17) bos."""
    out = []
    tm = MB()
    _tent(tm, 0.68, -0.12, 0.35, "canvas")
    out.append(tm.build(c, "yard_tentA", uv1=(WIND_TENT, TOP + 0.20)))
    tm2 = MB()
    _tent(tm2, 0.38, -0.58, -0.45, "olive")
    out.append(tm2.build(c, "yard_tentB", uv1=(WIND_TENT, TOP + 0.20)))
    cr = MB()
    frust4(cr, (-0.62, 0.52, TOP), 0.15, 0.15, 0.15, "timber", ang=0.2)
    frust4(cr, (-0.80, 0.46, TOP), 0.13, 0.13, 0.13, "timber_dark", ang=-0.3)
    frust4(cr, (-0.65, 0.52, TOP + 0.15), 0.11, 0.11, 0.11, "timber", ang=0.9)
    out.append(cr.build(c, "yard_crates"))
    # top mevzisi: kum torbasi yayi + top (kuzeye bakar)
    sb = MB()
    cx, cy = 0.52, 0.40
    for i, t in enumerate((200, 225, 250, 290, 315, 340)):
        bx, by = cx + 0.17 * math.cos(math.radians(t)), cy + 0.15 * math.sin(math.radians(t))
        frust4(sb, (bx, by, TOP), 0.12, 0.07, 0.06, "sandbag" if i % 2 else "canvas",
               ang=math.radians(t + 90), top=0.85)
    out.append(sb.build(c, "yard_emplacement_bags", nohull=True))
    gn = MB()
    cyl_axis(gn, (cx, cy - 0.04, TOP + 0.07), (cx, cy + 0.20, TOP + 0.09), 0.032, 8, "brass", r1=0.026)
    cyl_axis(gn, (cx - 0.075, cy - 0.02, TOP + 0.05), (cx - 0.045, cy - 0.02, TOP + 0.05), 0.05, 8, "timber_dark")
    cyl_axis(gn, (cx + 0.045, cy - 0.02, TOP + 0.05), (cx + 0.075, cy - 0.02, TOP + 0.05), 0.05, 8, "timber_dark")
    frust4(gn, (cx, cy - 0.09, TOP + 0.04), 0.07, 0.10, 0.045, "steel_dark")
    out.append(gn.build(c, "yard_cannon"))
    br = MB()
    cyl_axis(br, (0.80, 0.10, TOP), (0.80, 0.10, TOP + 0.17), 0.062, 8, "timber")
    cyl_axis(br, (0.80, 0.10, TOP + 0.07), (0.80, 0.10, TOP + 0.09), 0.068, 8, "steel_dark", caps=False)
    out.append(br.build(c, "yard_barrel", nohull=True))
    # kamp atesi
    fm = MB()
    fx, fy = 0.05, -0.66
    for i in range(5):
        a = 2 * math.pi * i / 5
        frust4(fm, (fx + 0.07 * math.cos(a), fy + 0.07 * math.sin(a), TOP), 0.05, 0.04, 0.035, "stone",
               ang=a, top=0.6)
    frust4(fm, (fx, fy, TOP), 0.07, 0.07, 0.15, "fire_mid", top=0.0, tkey="fire_mid")
    frust4(fm, (fx, fy, TOP), 0.035, 0.035, 0.09, "fire_core", top=0.0)
    out.append(fm.build(c, "yard_campfire", nohull=True))
    return out


def portcullis(c):
    """8. Parmakli kapi (ayri FBX). origin = alt orta; kapaliyken z 0, acikken z +PORT_LIFT."""
    mb = MB()
    t = 0.045
    for sx in (-1, 1):
        frust4(mb, (sx * 0.355, 0, 0.0), 0.05, t, 0.98, "timber_dark")
    frust4(mb, (0, 0, 0.93), 0.76, t, 0.05, "timber_dark")
    for i, x in enumerate((-0.24, -0.12, 0.0, 0.12, 0.24)):
        frust4(mb, (x, 0, 0.13), 0.028, 0.028, 0.80, "steel_dark")
        frust4(mb, (x, 0, 0.13), 0.028, 0.028, -0.13, "steel_dark", top=0.0)
    for z in (0.34, 0.60, 0.84):
        frust4(mb, (0, 0, z), 0.70, 0.03, 0.03, "steel_dark")
    return mb.build(c, "portcullis")


def _ring_pt(t, u):
    xo, yo = ROAD_X + ROAD_HALF, ROAD_Y + ROAD_HALF
    xi, yi = ROAD_X - ROAD_HALF, ROAD_Y - ROAD_HALF
    ox, oy = xo * math.cos(t), yo * math.sin(t)
    ix, iy = xi * math.cos(t), yi * math.sin(t)
    return (ix + (ox - ix) * u, iy + (oy - iy) * u)


def ground(c):
    """13+12+14. Halka yol (toprak + seyrek kaldirim), kapi onu rampasi, cevre dekoru."""
    mb = MB()
    N = 28
    for i in range(N):
        ta = 2 * math.pi * i / N
        tb = 2 * math.pi * (i + 1) / N
        tm = (ta + tb) / 2
        if abs(math.degrees(tm) - 90.0) < 13.0:
            continue
        up = (0, 0, 1)
        z = 0.012

        def strip(u0, u1, zz, key):
            pa0, pa1 = _ring_pt(ta, u0), _ring_pt(ta, u1)
            pb0, pb1 = _ring_pt(tb, u0), _ring_pt(tb, u1)
            mb.face([(pa0[0], pa0[1], zz), (pa1[0], pa1[1], zz), (pb1[0], pb1[1], zz), (pb0[0], pb0[1], zz)],
                    key, (pa0[0], pa0[1], zz - 1))
        strip(0.0, 0.1, z + 0.002, "dirt_dark")
        strip(0.1, 0.9, z, "dirt")
        strip(0.9, 1.0, z + 0.002, "dirt_dark")
        if i % 4 == 1:
            strip(0.30, 0.70, z + 0.005, "cobble")
    # rampa
    w, y0, y1, zr = 0.70, 0.995, 1.445, 0.02
    mb.face([(-w / 2, y0, zr), (w / 2, y0, zr), (w / 2, y1, zr), (-w / 2, y1, zr)], "cobble", (0, 1.2, zr - 1))
    for sx in (-1, 1):
        for k in range(4):
            yy = y0 + 0.06 + k * 0.105
            frust4(mb, (sx * (w / 2 + 0.03), yy, 0.0), 0.09, 0.09, 0.05, "stone" if k % 2 else "stone_light",
                   ang=0.3 * k, top=0.8)
    ob = mb.build(c, "road_ramp", nohull=True)
    objs = [ob]
    # cevre dekoru (doga paleti)
    import nature
    before = set(c.objects)

    def place(make, x, y, s, rot=0.0):
        pre = set(c.objects)
        make(c)
        for o in set(c.objects) - pre:
            lx, ly, lz = o.location
            o.location = (x + s * (lx * math.cos(rot) - ly * math.sin(rot)),
                          y + s * (lx * math.sin(rot) + ly * math.cos(rot)), s * lz)
            o.scale = tuple(v * s for v in o.scale)
            o.rotation_euler.z += rot
    place(nature.tree_pine, -1.62, -0.95, 0.70)
    place(nature.bush_a, -1.38, -1.22, 0.9)
    place(nature.bush_b, 1.55, -1.02, 0.9, 0.7)
    place(nature.rock_small, 1.68, -0.62, 0.8)
    place(nature.rock_small, -1.78, 0.05, 0.6, 1.2)
    # tabela diregi
    sg = MB()
    cyl_axis(sg, (0.98, 1.62, 0.0), (0.98, 1.62, 0.55), 0.022, 5, "timber_dark")
    frust4(sg, (0.98, 1.62, 0.36), 0.22, 0.03, 0.13, "timber")
    frust4(sg, (0.98, 1.62, 0.45), 0.22, 0.032, 0.025, "roof")
    objs.append(sg.build(c, "signpost", nohull=True))
    return list(c.objects)


# ============================================================== kontrol

def _extent_check(final, label):
    """Yapi XY siniri STRUCT_MAX elipsi icinde (kapi evi + kuleler istisna)."""
    me = final.data
    worst = 0.0
    for v in me.vertices:
        x, y = v.co.x, v.co.y
        if abs(x) <= 0.85 and y >= 0.5:
            # istisna bolge: yolun ic kenari elipsinde (1.368 x 1.215) kalmali
            e = (x / (ROAD_X - ROAD_HALF)) ** 2 + (y / (ROAD_Y - ROAD_HALF - 0.0)) ** 2
            # y merkez CenterUp'a gore degil: yapi origin'i ayni elips merkezi (0,0)
            lim = 1.06
        else:
            e = (x / STRUCT_MAX_X) ** 2 + (y / STRUCT_MAX_Y) ** 2
            lim = 1.06   # kontur kabugu payi (0.026)
        worst = max(worst, e / lim)
        if e > lim:
            raise AssertionError("%s: yapi sinir disinda (%.3f,%.3f) e=%.3f" % (label, x, y, e))
    return worst


def build_3d(preview_dir=None):
    import os
    res = {}
    cc = fl.fresh_collection("B2_castle")
    mound(cc)
    mound_rocks(cc)
    walls(cc)
    south_closure(cc)
    gate_towers(cc)
    gatehouse(cc)
    keep(cc)
    flag(cc)
    yard(cc)
    empties = [("Door", (0.0, GATE_DOOR_UP, 0.0)), ("Portcullis", (0.0, 0.97, 0.0)),
               ("FlagTop", (KEEP[0], KEEP[1], 2.45)), ("Smoke0", (KEEP[0], KEEP[1], 1.7)),
               ("Smoke1", (-GATE_TOWER_X, GATE_TOWER_Y, 1.6)), ("Smoke2", (GATE_TOWER_X, GATE_TOWER_Y, 1.6)),
               ("HitFx", (0.0, 1.05, 0.5))]
    ho = fl.export_fbx(cc.objects, "home_castle", "base", outline=0.026, sharp_angle=35.0,
                       max_tris=CASTLE_MAX, tag="home_castle", empties=empties)
    res["extent_worst"] = round(_extent_check(ho, "castle"), 3)
    pc = fl.fresh_collection("B2_portcullis")
    portcullis(pc)
    hp = fl.export_fbx(pc.objects, "home_portcullis", "base", outline=0.02, sharp_angle=35.0,
                       max_tris=PORT_MAX, tag="home_portcullis")
    gc = fl.fresh_collection("B2_ground")
    ground(gc)
    hg = fl.export_fbx(gc.objects, "home_ground", "base", outline=0.0, sharp_angle=40.0,
                       max_tris=GROUND_MAX, tag="home_ground")
    for k, o in (("castle", ho), ("portcullis", hp), ("ground", hg)):
        res[k] = fl.tri_count(o)
    res["total"] = res["castle"] + res["portcullis"] + res["ground"]
    lo, hi = fl.bounds(ho)
    res["castle_bounds"] = [tuple(round(v, 3) for v in lo), tuple(round(v, 3) for v in hi)]
    res["gate_open_w_h"] = (GATE_W, GATE_H)
    res["door"] = (0.0, GATE_DOOR_UP, 0.0)
    res["inside_y"] = INSIDE_UP
    if preview_dir:
        whole = _compose([(hg, (0, 0, 0)), (ho, (0, 0, 0)), (hp, (0, 0.97, 0))], "pv_base")
        fl.preview([whole], os.path.join(preview_dir, "base_game.png"), size=(1200, 800),
                   eye=(0.0, -0.53, 0.85), fov=30.0, zoom=1.0)
        whole2 = _compose([(hg, (0, 0, 0)), (ho, (0, 0, 0)), (hp, (0, 0.97, PORT_LIFT))], "pv_base2")
        fl.preview([whole2], os.path.join(preview_dir, "base_34.png"), size=(1200, 800),
                   eye=(-0.55, -1.0, 0.75))
        whole3 = _compose([(hg, (0, 0, 0)), (ho, (0, 0, 0)), (hp, (0, 0.97, 0))], "pv_base3")
        fl.preview([whole3], os.path.join(preview_dir, "base_ne.png"), size=(1200, 800),
                   eye=(0.45, 1.0, 0.55))
    return res


def _compose(parts, name):
    coll = bpy.data.collections[fl.PREVIEW_COLL]
    cps = []
    for part in parts:
        o, loc = part[0], part[1]
        cp = o.copy()
        cp.data = o.data.copy()
        cp.parent = None
        cp.location = loc
        if len(part) > 2:
            cp.rotation_euler = (0, 0, part[2])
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
