"""Koy Yolu seti - ortak modelleme cekirdegi (Aralik 2026).
Spec: docs/specs/2026-12-22-koy-yolu-konsepti.md

K = parca toplayici: her cagri (uv1, nohull) kovasina yuz ekler; build() kova
basina tek nesne uretir. Donusum yigini (at) ile alt parcalar dondurulur.
Birim: 1 = 1 hucre, +Z yukari, burun / namlu -Y.
"""
import math
import os
import random
from contextlib import contextmanager

import bpy
from mathutils import Matrix, Vector

import fl_lib as fl

# UV1.x parca kimlikleri (FrontlineToon.shader WalkAnimate)
BODY, LEG_A, LEG_B, WING, ARM, FLAG, TENT, BUG_A, BUG_B = range(9)


def rad(d):
    return math.radians(d)


class K:
    def __init__(self, seed=1):
        self.b = {}
        self.m = [Matrix.Identity(4)]
        self.uv = (0.0, 0.0)
        self.nohull = False
        self.rng = random.Random(seed)

    # ---- durum
    @contextmanager
    def at(self, loc=(0, 0, 0), rot=(0, 0, 0), s=1.0):
        sc = (s, s, s) if not hasattr(s, "__len__") else s
        m = Matrix.Translation(loc)
        m = m @ Matrix.Rotation(rad(rot[2]), 4, "Z") @ Matrix.Rotation(rad(rot[1]), 4, "Y") \
            @ Matrix.Rotation(rad(rot[0]), 4, "X") @ Matrix.Diagonal((sc[0], sc[1], sc[2], 1))
        self.m.append(self.m[-1] @ m)
        yield self
        self.m.pop()

    @contextmanager
    def part(self, pid=0, hinge=0.0, nohull=None):
        old = (self.uv, self.nohull)
        self.uv = (float(pid), float(hinge))
        if nohull is not None:
            self.nohull = nohull
        yield self
        self.uv, self.nohull = old

    # ---- yuz
    def face(self, pts, key, ref=None):
        p = [Vector(q) for q in pts]
        if ref is not None:
            n = Vector()
            for i in range(len(p)):
                a, b = p[i], p[(i + 1) % len(p)]
                n += Vector(((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)))
            c = sum(p, Vector()) / len(p)
            if n.dot(c - Vector(ref)) < 0:
                p.reverse()
        m = self.m[-1]
        v, f, k = self.b.setdefault((self.uv, self.nohull), ([], [], []))
        o = len(v)
        v += [tuple(m @ q) for q in p]
        f.append(list(range(o, o + len(p))))
        k.append(key)

    def loft(self, rings, keys, cap0=None, cap1=None):
        """rings: [[(x,y,z)...]...]; tek noktali halka = tepe. keys: bant basina
        anahtar ya da fn(bant, i)."""
        cs = [sum((Vector(q) for q in r), Vector()) / len(r) for r in rings]
        for g in range(len(rings) - 1):
            a, b = rings[g], rings[g + 1]
            ref = (cs[g] + cs[g + 1]) / 2
            n = max(len(a), len(b))
            for i in range(n):
                j = (i + 1) % n
                key = keys(g, i) if callable(keys) else keys[g] if isinstance(keys, (list, tuple)) else keys
                if len(a) == 1:
                    q = [a[0], b[j], b[i]]
                elif len(b) == 1:
                    q = [a[i], a[j], b[0]]
                else:
                    q = [a[i], a[j], b[j], b[i]]
                self.face(q, key, ref)
        if cap0:
            self.face(rings[0], cap0, cs[1])
        if cap1:
            self.face(rings[-1], cap1, cs[-2])

    # ---- ilkeller
    def box(self, c, size, key, top=1.0, topy=None, rot=(0, 0, 0), tkey=None, bottom=True):
        """c = merkez. top/topy: ust yuz orani (kesik piramit)."""
        topy = top if topy is None else topy
        x, y, z = (s / 2 for s in size)
        with self.at(c, rot):
            b = [(-x, -y, -z), (x, -y, -z), (x, y, -z), (-x, y, -z)]
            t = [(px * top, py * topy, z) for px, py, _ in b]
            for i in range(4):
                j = (i + 1) % 4
                self.face([b[i], b[j], t[j], t[i]], key, (0, 0, 0))
            self.face(t, tkey or key, (0, 0, -z))
            if bottom:
                self.face(b, key, (0, 0, z))

    def lathe(self, prof, keys, n=8, spin=0.0, cap0=None, cap1=None, jit=0.0, sx=1.0, sy=1.0):
        """prof: [(r, z)]; r=0 tepe."""
        rings = []
        for r, z in prof:
            if r < 1e-5:
                rings.append([(0, 0, z)])
                continue
            rings.append([(r * sx * math.cos(spin + 2 * math.pi * i / n) * (1 + self.rng.uniform(-jit, jit)),
                           r * sy * math.sin(spin + 2 * math.pi * i / n) * (1 + self.rng.uniform(-jit, jit)), z)
                          for i in range(n)])
        # Yuz yonu profil yonunden: (r, z) asagidan yukari disaridan cizilir -> normal (dz, -dr).
        for g in range(len(rings) - 1):
            a, b = rings[g], rings[g + 1]
            dr, dz = prof[g + 1][0] - prof[g][0], prof[g + 1][1] - prof[g][1]
            for i in range(n):
                j = (i + 1) % n
                key = keys(g, i) if callable(keys) else keys[g] if isinstance(keys, (list, tuple)) else keys
                q = [a[0], b[j], b[i]] if len(a) == 1 else [a[i], a[j], b[0]] if len(b) == 1 else [a[i], a[j], b[j], b[i]]
                c = sum((Vector(p) for p in q), Vector()) / len(q)
                d = Vector((c.x, c.y, 0))
                d = d.normalized() if d.length > 1e-6 else Vector((1, 0, 0))
                self.face(q, key, c - Vector((d.x * dz, d.y * dz, -dr)))
        for cap, r, s in ((cap0, rings[0], 1), (cap1, rings[-1], -1)):
            if cap and len(r) > 1:
                c = sum((Vector(p) for p in r), Vector()) / len(r)
                self.face(r, cap, c + Vector((0, 0, s)))

    def cyl(self, p0, p1, r, key, r1=None, n=6, caps=True, cap_key=None):
        a, b = Vector(p0), Vector(p1)
        d = (b - a).normalized()
        h = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
        u = d.cross(h).normalized()
        v = d.cross(u)
        r1 = r if r1 is None else r1
        ring = lambda c, q: [tuple(c + (u * math.cos(2 * math.pi * i / n) + v * math.sin(2 * math.pi * i / n)) * q)
                             for i in range(n)] if q > 1e-5 else [tuple(c)]
        ck = cap_key or key
        self.loft([ring(a, r), ring(b, r1)], [key], ck if caps and r > 1e-5 else None,
                  ck if caps and r1 > 1e-5 else None)

    def ball(self, c, r, key, n=8, m=5, jit=0.0, top=None, rot=(0, 0, 0), zmin=None):
        """Elipsoid. r: sayi ya da (rx, ry, rz). top: (esik 0..1, anahtar) ust bant rengi."""
        rx, ry, rz = (r, r, r) if not hasattr(r, "__len__") else r
        rings = []
        for g in range(m + 1):
            a = math.pi * g / m - math.pi / 2
            q, z = math.cos(a), math.sin(a)
            if zmin is not None:
                z = max(z, zmin)
            if q < 1e-5:
                rings.append([(0, 0, z * rz)])
            else:
                rings.append([(q * rx * math.cos(2 * math.pi * (i + 0.5 * (g % 2)) / n) * (1 + self.rng.uniform(-jit, jit)),
                               q * ry * math.sin(2 * math.pi * (i + 0.5 * (g % 2)) / n) * (1 + self.rng.uniform(-jit, jit)),
                               z * rz * (1 + self.rng.uniform(-jit, jit) * 0.5)) for i in range(n)])
        with self.at(c, rot):
            kf = key if top is None else (lambda g, i: top[1] if (g + 1) / m > top[0] else key)
            self.loft(rings, kf)

    def gable(self, c, size, key, end_key, over=0.05, th=0.045, ridge=None, axis="x"):
        """Besik cati. c = sacak merkezi (z = sacak), size = (boy, en, yukseklik); mahya axis boyunca."""
        L, W, H = size
        with self.at(c, (0, 0, 0 if axis == "x" else 90)):
            x, y = L / 2, W / 2
            for s in (-1, 1):       # alinlik ucgenleri
                self.face([(s * x, -y, 0), (s * x, y, 0), (s * x, 0, H)], end_key, (0, 0, 0))
            xo, yo = x + over, y + over
            drop = H * over / y
            for s in (-1, 1):       # kalin cati levhasi
                a = [(-xo, s * yo, -drop), (xo, s * yo, -drop), (xo, 0, H), (-xo, 0, H)]
                b = [(p[0], p[1], p[2] + th) for p in a]
                ref = tuple(sum(Vector(p).lerp(Vector(q), 0.5)[i] for p, q in zip(a, b)) / 4 for i in range(3))
                self.face(b, key, ref)
                self.face(a, key, ref)
                for i in (0, 1, 3):
                    j = (i + 1) % 4
                    self.face([a[i], a[j], b[j], b[i]], key, ref)
            if ridge:
                self.box((0, 0, H + th), (2 * xo + 0.02, 0.06, 0.05), ridge)

    def disc(self, c, r, key, n=10, rot=(0, 0, 0), sy=1.0):
        with self.at(c, rot):
            self.face([(r * math.cos(2 * math.pi * i / n), r * sy * math.sin(2 * math.pi * i / n), 0)
                       for i in range(n)], key, (0, 0, -1))

    # ---- hazir parcalar
    def villager(self, c, shirt, hat="thatch", rotz=0.0, s=1.0, arms="fwd", skin="skin"):
        """Sevimli iri basli koylu (boy ~0.42 * s). Yuzu -Y."""
        with self.at(c, (0, 0, rotz), s):
            self.lathe([(0.085, 0.0), (0.095, 0.05), (0.065, 0.19)], ["timber_dark", shirt], n=7, cap1=shirt)
            self.ball((0, -0.005, 0.265), 0.088, skin, n=8, m=4)
            if hat == "veil":
                self.lathe([(0.105, 0.20), (0.11, 0.31)], ["canvas"], n=8)
                self.lathe([(0.17, 0.31), (0.09, 0.335), (0.075, 0.395), (0.0, 0.41)], ["thatch", "thatch_dark", "thatch"], n=9, cap0="thatch_dark")
            elif hat:
                self.lathe([(0.165, 0.285), (0.085, 0.325), (0.06, 0.39), (0.0, 0.405)], [hat, "banner" if hat == "thatch" else hat, hat], n=9, cap0="thatch_dark")
            if hat != "veil":
                for x in (-0.034, 0.034):
                    self.ball((x, -0.083, 0.262), 0.015, "outline", n=4, m=2)
            for sx in (-1, 1):
                if arms == "fwd":
                    self.cyl((sx * 0.075, 0, 0.17), (sx * 0.055, -0.13, 0.15), 0.024, shirt, n=5, cap_key=skin)
                elif arms == "up":
                    self.cyl((sx * 0.075, 0, 0.17), (sx * 0.12, -0.03, 0.31), 0.024, shirt, n=5, cap_key=skin)

    def flag(self, c, h, key="banner", w=0.16):
        x, y, z = c
        self.cyl(c, (x, y, z + h), 0.012, "timber_dark", n=5)
        with self.part(FLAG, z + h, nohull=True):
            for d in (0.004, -0.004):
                self.face([(x + 0.01, y + d, z + h - 0.01), (x + w, y + d, z + h - 0.05), (x + 0.01, y + d, z + h - 0.10)], key,
                          (x, y - d * 9, z + h - 0.05))

    def stones(self, pts, keys=("stone", "stone_light", "stone_dark")):
        """[(x, y, r)] - zemine oturan yassi taslar."""
        for i, (x, y, r) in enumerate(pts):
            self.lathe_at((x, y, 0), [(r, 0), (r * 0.92, r * 0.45), (r * 0.55, r * 0.75)], keys[i % len(keys)], n=6)

    def lathe_at(self, c, prof, keys, n=8, rot=(0, 0, 0), **kw):
        with self.at(c, rot):
            ks = [keys] * (len(prof) - 1) if isinstance(keys, str) else keys
            self.lathe(prof, ks, n=n, cap1=ks[-1] if prof[-1][0] > 1e-5 else None, **kw)

    # ---- cikti
    def build(self, coll):
        out = []
        for i, ((uv, nh), (v, f, k)) in enumerate(self.b.items()):
            me = bpy.data.meshes.new("%s_%d" % (coll.name, i))
            me.from_pydata(v, [], f)
            me.update()
            ks = list(dict.fromkeys(k))
            for q in ks:
                me.materials.append(fl.toon(q))
            for p, q in zip(me.polygons, k):
                p.material_index = ks.index(q)
                p.use_smooth = True
            ob = bpy.data.objects.new(me.name, me)
            coll.objects.link(ob)
            if uv != (0.0, 0.0):
                ob[fl.UV1_PROP] = uv
            if nh:
                ob[fl.NOHULL_PROP] = 1
            out.append(ob)
        return out


def export(k, name, group, outline=0.02, sharp=38.0, max_tris=2000, empties=None, centered=False, max_height=None):
    c = fl.fresh_collection("K_" + name)
    k.build(c)
    return fl.export_fbx(c.objects, name, group, outline=outline, sharp_angle=sharp, max_tris=max_tris,
                         max_height=max_height, empties=empties, centered=centered)
