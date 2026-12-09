"""Kule v2 (3D): "mevzi" kaideleri + yeniden boyanmis/sadelestirilmis taretler.
Spec: docs/specs/2026-12-10-gorsel-yon.md bolum 10 (sira 3-4), bolum 8 (olcek).

Kaide (her kuleye kendi mevzisi, z 0..0.36, genislik <= 0.90, Mount = (0, 0, 0.36)):
  mg  kum torbasi halkasi            cn  tas-toprak tabya
  sn  ahsap gozetleme platformu      tm  tas dikili (menhir) halkasi
  rd  ahsap direk + cadir
Taretler eski uretici fonksiyonlardan (tower_mg/towers) gelir; burada
  - hazard serit / civata / havalandirma silinir,
  - anahtarlar yeni oyuncu paletine boyanir (REMAP),
  - her seviyeye KULE GOVDESI (pedestal) eklenir: toplam boy L1 0.9 / L2 1.1 / L3 1.3
    (spec 8; seviye boyla okunur). Govde donen tarete dahildir (silindirik).
UV1.x = 5 (WIND_FLAG): kaide bayragi ruzgar alir.
Cikti: tools/blender/out3d_v2/towers/<kod>_base.fbx (+Mount), <kod>_L{1,2,3}.fbx (+Muzzle).
"""
import math
import os

import bpy

import fl_lib as fl
import tower3d
from base_v2 import MB, frust4, cyl_axis, loft, circle, WIND_FLAG

MOUNT_Z = tower3d.MOUNT_Z           # 0.36
RING_TOP = tower3d.RING_TOP
BASE_MAX_TRIS = 700
TURRET_MAX_TRIS = 1500
TOTAL_H = {1: 0.90, 2: 1.10, 3: 1.30}
DEL = ("stripe", "bolt", "vent", "rivet")

# eski anahtar -> yeni anahtar (None = sil). Yalniz bu kulenin taretleri icin.
REMAP = {
    "mg": {"hazard": None, "olive_light": "roof"},
    "cn": {"rust": "steel_mid", "rust_dark": "steel_dark", "rust_light": "roof", "hazard": None},
    "sn": {"ice": "timber", "ice_dark": "timber_dark", "ice_light": "steel_light",
           "lens": "snow", "hazard": None},
    "tm": {"crimson": "stone", "crimson_dark": "stone_dark", "crimson_light": "stone_light",
           "glow_red": "cold_mid", "steel_mid": "stone_dark"},
    "rd": {"white": "canvas", "white_dark": "timber", "signal": "brass", "steel_mid": "timber_dark",
           "hazard": None},
}
COLLAR = {"mg": "olive_dark", "cn": "steel_dark", "sn": "timber_dark", "tm": "stone_light", "rd": "timber"}
DROP3D = {"mg": {3: ("_drumcap", "_fin1", "_hatchcap")}, "tm": {3: ("_ringin", "_pupil")}}


# ================================================================ kaideler

def _flag(c, x, y, z0, h=0.30):
    """Kaide bayragi: direk + kiremit/banner flama (ruzgar)."""
    pole = MB()
    cyl_axis(pole, (x, y, z0), (x, y, z0 + h), 0.012, 5, "timber_dark")
    o1 = pole.build(c, "flag_pole", nohull=True)
    cl = MB()
    zt = z0 + h
    for i in range(2):
        x0, x1 = 0.014 + 0.07 * i, 0.014 + 0.07 * (i + 1)
        top = (zt, zt - 0.01)
        bot = (zt - 0.10, zt - 0.06)
        pts = [(x + x0, y, bot[i]), (x + x1, y, bot[i + 1] if i == 0 else zt - 0.05),
               (x + x1, y, top[1] if i == 0 else zt - 0.03), (x + x0, y, top[i])]
        cl.face([(p[0], p[1] - 0.002, p[2]) for p in pts], "banner", (x, y - 1, zt))
        cl.face([(p[0], p[1] + 0.002, p[2]) for p in pts], "banner", (x, y + 1, zt))
    o2 = cl.build(c, "flag_cloth", nohull=True, uv1=(WIND_FLAG, z0 + h * 0.8))
    return [o1, o2]


def _bag_ring(c, n=14):
    """Kum torbasi halkasi (mg)."""
    mb = MB()
    rows = [(0.0, 0.44), (0.11, 0.43), (0.22, 0.415), (0.30, 0.385)]
    loft(mb, [(z, circle(0, 0, r, n, 0.1)) for z, r in rows],
         lambda g, i: "canvas" if (i + g) % 2 == 0 else "sandbag", (0, 0))
    top_o, top_i = circle(0, 0, 0.385, n, 0.1), circle(0, 0, 0.27, n, 0.1)
    for i in range(n):
        j = (i + 1) % n
        mb.face([(top_o[i][0], top_o[i][1], 0.30), (top_o[j][0], top_o[j][1], 0.30),
                 (top_i[j][0], top_i[j][1], 0.30), (top_i[i][0], top_i[i][1], 0.30)], "sandbag", (0, 0, 0.0))
    loft(mb, [(0.30, circle(0, 0, 0.27, n, 0.1)), (MOUNT_Z, circle(0, 0, 0.27, n, 0.1))],
         lambda g, i: "timber_dark", (0, 0), cap_top="timber")
    mb.build(c, "bag_ring")
    cr = MB()
    frust4(cr, (0.12, -0.33, 0.30), 0.11, 0.11, 0.10, "timber", ang=0.4)
    cr.build(c, "crate", nohull=True)
    _flag(c, -0.30, 0.30, 0.30)


def _bastion(c, n=10):
    """Tas-toprak tabya (cn)."""
    mb = MB()
    rows = [(0.0, 0.45), (0.12, 0.44), (0.27, 0.385)]
    loft(mb, [(z, circle(0, 0, r, n, 0.2)) for z, r in rows],
         lambda g, i: "stone_dark" if g == 0 else ("stone_light" if i % 3 == 0 else "stone"), (0, 0))
    top_o, top_i = circle(0, 0, 0.385, n, 0.2), circle(0, 0, 0.28, n, 0.2)
    for i in range(n):
        j = (i + 1) % n
        mb.face([(top_o[i][0], top_o[i][1], 0.27), (top_o[j][0], top_o[j][1], 0.27),
                 (top_i[j][0], top_i[j][1], 0.27), (top_i[i][0], top_i[i][1], 0.27)],
                "dirt_dark" if i % 2 else "dirt", (0, 0, 0.0))
    loft(mb, [(0.27, circle(0, 0, 0.28, n, 0.2)), (MOUNT_Z, circle(0, 0, 0.28, n, 0.2))],
         lambda g, i: "timber_dark", (0, 0), cap_top="timber")
    mb.build(c, "bastion")
    ba = MB()
    cyl_axis(ba, (0.30, -0.16, 0.27), (0.30, -0.16, 0.39), 0.055, 7, "timber_dark")
    cyl_axis(ba, (0.30, -0.16, 0.33), (0.30, -0.16, 0.35), 0.06, 7, "steel_dark", caps=False)
    ba.build(c, "barrel", nohull=True)
    _flag(c, -0.30, 0.22, 0.27)


def _lookout(c):
    """Ahsap gozetleme platformu: 4 ayak (hafif acik), capraz destek, merdiven (sn)."""
    mb = MB()
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl_axis(mb, (sx * 0.34, sy * 0.34, 0.0), (sx * 0.25, sy * 0.25, 0.30), 0.045, 5, "timber_dark")
    for (a, b) in (((-0.31, -0.31, 0.05), (0.27, -0.27, 0.27)), ((0.31, 0.31, 0.05), (-0.27, 0.27, 0.27)),
                   ((-0.31, 0.31, 0.05), (-0.27, -0.27, 0.27)), ((0.31, -0.31, 0.05), (0.27, 0.27, 0.27))):
        cyl_axis(mb, a, b, 0.014, 4, "timber")
    frust4(mb, (0, 0, 0.30), 0.62, 0.62, 0.06, "timber_dark", tkey="timber")
    for k in range(3):
        frust4(mb, (0, -0.16 + 0.16 * k, MOUNT_Z), 0.60, 0.012, 0.004, "timber_dark")
    mb.build(c, "lookout")
    ld = MB()
    for sx in (-0.07, 0.07):
        cyl_axis(ld, (sx, -0.42, 0.0), (sx, -0.31, 0.31), 0.016, 4, "timber")
    for k in range(4):
        z = 0.06 + 0.07 * k
        y = -0.42 + (0.11 * z / 0.31)
        cyl_axis(ld, (-0.07, y, z), (0.07, y, z), 0.011, 4, "timber_dark")
    ld.build(c, "ladder", nohull=True)
    _flag(c, 0.31, 0.31, MOUNT_Z, 0.26)


def _menhirs(c, n=10):
    """Tas dikili halkasi (tm): ortada rune halkali platform, etrafinda 5 dikili tas."""
    mb = MB()
    loft(mb, [(0.0, circle(0, 0, 0.43, 12, 0.1)), (0.04, circle(0, 0, 0.41, 12, 0.1))],
         lambda g, i: "stone_dark", (0, 0), cap_top="stone_dark")
    rows = [(0.04, 0.26), (0.20, 0.25), (MOUNT_Z, 0.245)]
    loft(mb, [(z, circle(0, 0, r, n, 0.2)) for z, r in rows],
         lambda g, i: "stone_light" if (i + g) % 3 == 0 else "stone", (0, 0), cap_top="stone_light")
    for k in range(5):
        a = math.radians(90 + 72 * k)
        r = 0.355
        h = 0.34 if k != 2 else 0.24
        x, y = r * math.cos(a), r * math.sin(a)
        frust4(mb, (x, y, 0.04), 0.15, 0.09, h, "stone", ang=a + math.pi / 2, top=0.7, tkey="stone_light")
    mb.build(c, "menhirs")
    gl = MB()
    ring_o, ring_i = circle(0, 0, 0.215, n, 0.2), circle(0, 0, 0.17, n, 0.2)
    for i in range(n):
        j = (i + 1) % n
        gl.face([(ring_o[i][0], ring_o[i][1], MOUNT_Z + 0.002), (ring_o[j][0], ring_o[j][1], MOUNT_Z + 0.002),
                 (ring_i[j][0], ring_i[j][1], MOUNT_Z + 0.002), (ring_i[i][0], ring_i[i][1], MOUNT_Z + 0.002)],
                "cold_mid", (0, 0, 0.0))
    for k in range(5):
        a = math.radians(90 + 72 * k)
        x, y = 0.30 * math.cos(a), 0.30 * math.sin(a)
        frust4(gl, (x, y, 0.20), 0.035, 0.012, 0.07, "cold_mid", ang=a + math.pi / 2)
    gl.build(c, "runes", nohull=True)
    _flag(c, -0.33, -0.30, 0.04, 0.26)


def _tent(mb, x, y, ang, key):
    L, W, H = 0.30, 0.26, 0.20
    ca, sa = math.cos(ang), math.sin(ang)

    def P(u, v, z):
        return (x + ca * u - sa * v, y + sa * u + ca * v, z)
    a0, a1, b0, b1 = P(-W / 2, -L / 2, 0), P(-W / 2, L / 2, 0), P(W / 2, -L / 2, 0), P(W / 2, L / 2, 0)
    r0, r1 = P(0, -L / 2, H), P(0, L / 2, H)
    ref = (x, y, 0.08)
    mb.face([a0, a1, r1, r0], key, ref)
    mb.face([b0, b1, r1, r0], key, ref)
    mb.face([a0, b0, r0], key, ref)
    mb.face([a1, b1, r1], key, ref)


def _radar_post(c):
    """Ahsap direk + cadir (rd)."""
    mb = MB()
    loft(mb, [(0.30, circle(0, 0, 0.30, 10, 0.2)), (MOUNT_Z, circle(0, 0, 0.30, 10, 0.2))],
         lambda g, i: "timber_dark", (0, 0), cap_top="timber")
    cyl_axis(mb, (0, 0, 0.0), (0, 0, 0.30), 0.085, 6, "timber_dark", r1=0.07)
    for k in range(3):
        a = math.radians(90 + 120 * k)
        cyl_axis(mb, (0.40 * math.cos(a), 0.40 * math.sin(a), 0.0), (0.20 * math.cos(a), 0.20 * math.sin(a), 0.30),
                 0.03, 5, "timber")
    mb.build(c, "post")
    tn = MB()
    _tent(tn, 0.30, -0.24, 0.5, "canvas")
    frust4(tn, (-0.30, -0.26, 0.0), 0.12, 0.12, 0.12, "timber", ang=0.5)
    tn.build(c, "tent", nohull=True, uv1=(WIND_FLAG + 1, 0.2))
    _flag(c, -0.28, 0.24, 0.30, 0.26)


BASES = {"mg": _bag_ring, "cn": _bastion, "sn": _lookout, "tm": _menhirs, "rd": _radar_post}


# ================================================================ taretler

def _repaint(code, t):
    mp = REMAP.get(code, {})
    for o in list(t.objects):
        if any(s in o.name for s in DEL):
            bpy.data.objects.remove(o, do_unlink=True)
            continue
        if not o.data.materials:
            continue
        key = o.data.materials[0].name[3:]
        new = mp.get(key, key)
        if new is None:
            bpy.data.objects.remove(o, do_unlink=True)
        elif new != key:
            o.data.materials[0] = fl.toon(new)


def _pedestal(c, code, h):
    """Kule govdesi: silindirik tas govde + kiremit serit + ust yaka."""
    mb = MB()
    n = 8
    nrow = 2
    zc = h - 0.10                      # yaka baslangici
    r_top = 0.225
    zs = [0.0, 0.06] + [0.06 + (zc - 0.06) * (k + 1) / nrow for k in range(nrow)]
    rs = [0.265, 0.26] + [0.26 + (r_top - 0.26) * (k + 1) / nrow for k in range(nrow)]
    rings = [(z, circle(0, 0, r, n, 0.2)) for z, r in zip(zs, rs)]
    keys = ["stone_dark"] + ["stone"] * nrow
    loft(mb, rings, lambda g, i: keys[g] if g == 0 else ("stone_light" if (i + 2 * g) % 3 == 0 else "stone"), (0, 0))
    col = COLLAR[code]
    top = [(zc, circle(0, 0, r_top, n, 0.2)), (zc + 0.03, circle(0, 0, r_top + 0.005, n, 0.2)),
           (h - 0.045, circle(0, 0, 0.275, n, 0.2)), (h, circle(0, 0, 0.27, n, 0.2))]
    ck = ["roof", col, col]
    loft(mb, top, lambda g, i: ck[g], (0, 0), cap_top=col)
    return mb.build(c, "pedestal")


def _make_turret(code, make_turret, lv, cap):
    with tower3d.lean(cyl_cap=cap):
        t = make_turret(lv)
    _repaint(code, t)
    for o in t.objects:
        o.location.z -= RING_TOP
    return t


def _fit(code, make_turret, lv, drop):
    """Butceye (kontur dahil) girene kadar kenar sayisini dusur, sonra parca at."""
    best = None
    for cap in (12, 10, 8):
        t = _make_turret(code, make_turret, lv, cap)
        ped_h = _ped_height(t, lv)
        n = fl.tri_count(list(t.objects)) * 2 + 210
        if n <= TURRET_MAX_TRIS - 60:
            return t, cap, [], ped_h
        gone = []
        for o in list(t.objects):
            if any(d in o.name for d in drop):
                gone.append(o.name)
                bpy.data.objects.remove(o, do_unlink=True)
        if gone and fl.tri_count(list(t.objects)) * 2 + 210 <= TURRET_MAX_TRIS - 60:
            return t, cap, gone, ped_h
        best = (t, cap, gone, ped_h)
    return best


def _ped_height(t, lv):
    _, hi = fl.bounds(list(t.objects))
    return round(TOTAL_H[lv] - MOUNT_Z - hi.z, 3)


def build_tower(code, make_turret, support=False):
    res, finals = {}, {}
    bc = fl.fresh_collection("T2_%s_base" % code)
    BASES[code](bc)
    bf = fl.export_fbx(bc.objects, code + "_base", "towers", outline=0.022, sharp_angle=35.0,
                       max_tris=BASE_MAX_TRIS, tag=code + "_base",
                       empties=[("Mount", (0.0, 0.0, MOUNT_Z))])
    finals["base"] = bf
    res["base"] = fl.tri_count(bf)
    for lv in (1, 2, 3):
        t, cap, gone, ped_h = _fit(code, make_turret, lv, DROP3D.get(code, {}).get(lv, ()))
        for o in t.objects:
            o.location.z += ped_h
        _pedestal(t, code, ped_h)
        mz = {} if support else tower3d.muzzle_points(t)
        tf = fl.export_fbx(t.objects, "%s_L%d" % (code, lv), "towers", outline=0.022, sharp_angle=35.0,
                           max_tris=TURRET_MAX_TRIS, max_height=tower3d.HEIGHT_CAP - MOUNT_Z,
                           tag="%s_L%d" % (code, lv), empties=list(mz.items()))
        finals[lv] = tf
        res[lv] = fl.tri_count(tf)
        lo, hi = fl.bounds(tf)
        res["L%d_total_h" % lv] = round(hi.z + MOUNT_Z, 3)
        res["L%d_halfwidth" % lv] = round(max(abs(lo.x), hi.x, abs(lo.y), hi.y), 3)
        res["L%d_cap" % lv] = (cap, len(gone))
        if mz:
            res["L%d_muzzle" % lv] = {k: tuple(round(x, 3) for x in v) for k, v in mz.items()}
    return res, finals


def build_all(preview_dir=None):
    import tower_mg
    import towers
    makers = {"mg": tower_mg.build_turret, "cn": towers._cannon_turret, "sn": towers._sniper_turret,
              "tm": towers._time_turret, "rd": towers._radar_turret}
    allres, all_finals, l3 = {}, {}, []
    for code in ("mg", "cn", "sn", "tm", "rd"):
        r, f = build_tower(code, makers[code], support=code in ("tm", "rd"))
        allres[code] = r
        all_finals[code] = f
        if preview_dir:
            tower3d.preview_levels(f, os.path.join(preview_dir, "v2_%s.png" % code))
            l3.append(tower3d.joined(f["base"], f[3], "pv_%s_L3" % code))
    if preview_dir:
        fl.preview(l3, os.path.join(preview_dir, "v2_towers_all.png"), spacing=1.25, size=(1500, 520))
    return allres
