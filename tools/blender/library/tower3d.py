"""Kule 3D (FBX) ortak boru hatti: tower_mg.py ve towers.py build_3d() bunu kullanir.

Kaynak model = MEVCUT 2D koleksiyonlarin ayni uretici fonksiyonlari
(TW_<kod>_base, TW_<kod>_L<n>_turret). Sifirdan modelleme yok; yalniz 3D
icin (a) ucgen butcesine inmek icin silindir kenar sayisi ve kucuk kutu
pahlari kisilir (lean), (b) kaideye yukseklik veren bir yukselti gövdesi
eklenir, (c) taret donme ekseni kaidenin baglanti yuksekligine alinir.
2D koleksiyonlara DOKUNULMAZ: lean modda uretim T3_<ad> koleksiyonlarina
yonlendirilir.

Cikti: tools/blender/out3d/towers/<kod>_base.fbx  (+ bos obje 'Mount')
       tools/blender/out3d/towers/<kod>_L{1,2,3}.fbx (+ 'Muzzle'; destekte yok)
Kaide z=0 zemin; Mount = (0, 0, MOUNT_Z). Taret FBX'inin origin'i = donme
ekseni; kaide+taret birlesik yukseklik = MOUNT_Z + taret yuksekligi.
"""
import contextlib
import math

import bpy
from mathutils import Vector

import fl_lib as fl

RING_TOP = 0.14      # 2D kaidenin ust yuzu (ring: z 0.11-0.14); taret buradan baslar
MOUNT_Z = 0.36       # 3D kaide ust yuksekligi (yukselti gövdesi dahil)
BASE_MAX_TRIS = 700
TURRET_MAX_TRIS = 1100
HEIGHT_CAP = 1.4

LEAN = dict(cyl_cap=12, cyl_cap_small=8, small_r=0.05, bevel_min_dim=0.10)


@contextlib.contextmanager
def lean(prefix_map=None, cyl_cap=None, bevel_min_dim=None):
    """fl.cyl/box/fresh_collection'i gecici olarak 3D-lean davranisina sarar."""
    prefix_map = prefix_map or {"TW_": "T3_", "BS_": "B3_"}
    cap = cyl_cap or LEAN["cyl_cap"]
    bmin = LEAN["bevel_min_dim"] if bevel_min_dim is None else bevel_min_dim
    o_cyl, o_box, o_fc = fl.cyl, fl.box, fl.fresh_collection

    def cyl(coll, name, radius, depth, loc, key, verts=24, bevel=0.0, rot=(0, 0, 0),
            radius2=None, smooth=None):
        v = min(verts, LEAN["cyl_cap_small"] if radius < LEAN["small_r"] else cap)
        v = max(v, 6) if verts >= 6 else verts
        return o_cyl(coll, name, radius, depth, loc, key, verts=v, bevel=0.0,
                     rot=rot, radius2=radius2, smooth=(v >= 10) if smooth is None else smooth)

    def box(coll, name, size, loc, key, bevel=0.02, rot=(0, 0, 0)):
        if min(size) < bmin:
            bevel = 0.0
        return o_box(coll, name, size, loc, key, bevel=bevel, rot=rot)

    def fc(name):
        for a, b in prefix_map.items():
            if name.startswith(a):
                name = b + name[len(a):]
        return o_fc(name)

    fl.cyl, fl.box, fl.fresh_collection = cyl, box, fc
    try:
        yield
    finally:
        fl.cyl, fl.box, fl.fresh_collection = o_cyl, o_box, o_fc


def _objs(c, subs):
    return [o for o in c.objects if any(s in o.name for s in subs)]


def muzzle_points(c):
    """Namlu ucu (barrel/muzzle/brake parcalarinin -Y ucu). {ad: (x,y,z)}."""
    parts = _objs(c, ("barrel", "muzzle", "brake"))
    if not parts:
        return {}
    lo, hi = fl.bounds(parts)
    out = {"Muzzle": ((lo.x + hi.x) / 2, lo.y, (lo.z + hi.z) / 2)}
    for tag, nm in (("_gl_", "MuzzleL"), ("_gr_", "MuzzleR")):
        sub = _objs(c, (tag,))
        if sub:
            l2, h2 = fl.bounds([o for o in sub if "barrel" in o.name or "muzzle" in o.name])
            out[nm] = ((l2.x + h2.x) / 2, l2.y, (l2.z + h2.z) / 2)
    return out


def _lean_turret(make_turret, lv, drop):
    """Butceye (kontur dahil x2) girene kadar silindir kenarini 12 -> 10 -> 8 dusurur,
    sonra `drop` altdizgili parcalari atar. (koleksiyon, kenar_sayisi, atilanlar)"""
    lim = TURRET_MAX_TRIS - 80
    for cap in (12, 10, 8):
        with lean(cyl_cap=cap):
            t = make_turret(lv)
        if fl.tri_count(list(t.objects)) * 2 <= lim:
            return t, cap, []
        gone = []
        for o in list(t.objects):
            if any(d in o.name for d in drop):
                gone.append(o.name)
                bpy.data.objects.remove(o, do_unlink=True)
        if gone and fl.tri_count(list(t.objects)) * 2 <= lim:
            return t, cap, gone
    return t, cap, gone


def build_tower(prefix, make_base, make_turret, support=False, riser="steel_mid",
                drop=None):
    """Bir kulenin kaide + 3 taret FBX'ini uretir. Dondurur (sonuc, finals)."""
    res, finals = {}, {}
    with lean():
        base = make_base()
        c = base
        n = prefix + "_base"
        fl.cyl(c, n + "_riser", 0.20, MOUNT_Z - RING_TOP, (0, 0, (MOUNT_Z + RING_TOP) / 2),
               riser, verts=12)
        fl.cyl(c, n + "_bearing", 0.23, 0.012, (0, 0, RING_TOP + 0.04), "steel_light", verts=12)
        bf = fl.export_fbx(base.objects, prefix + "_base", "towers", outline=0.02,
                           sharp_angle=35.0, max_tris=BASE_MAX_TRIS, tag=prefix + "_base",
                           empties=[("Mount", (0.0, 0.0, MOUNT_Z))])
        finals["base"] = bf
        res["base"] = fl.tri_count(bf)
        for lv in (1, 2, 3):
            t, cap, gone = _lean_turret(make_turret, lv, (drop or {}).get(lv, ()))
            res["L%d_cap" % lv] = (cap, gone)
            for o in t.objects:
                o.location.z -= RING_TOP
            mz = {} if support else muzzle_points(t)
            tf = fl.export_fbx(t.objects, "%s_L%d" % (prefix, lv), "towers", outline=0.02,
                               sharp_angle=35.0, max_tris=TURRET_MAX_TRIS,
                               max_height=HEIGHT_CAP - MOUNT_Z, tag="%s_L%d" % (prefix, lv),
                               empties=list(mz.items()))
            finals[lv] = tf
            res[lv] = fl.tri_count(tf)
            lo, hi = fl.bounds(tf)
            res["L%d_ext" % lv] = (round(hi.z + MOUNT_Z, 3), round(max(abs(lo.x), hi.x, abs(lo.y), hi.y), 3))
            if mz:
                res["L%d_muzzle" % lv] = {k: tuple(round(x, 3) for x in v) for k, v in mz.items()}
    return res, finals


def joined(base, turret, name="pv_join"):
    """Onizleme icin kaide + taret (Mount'ta) tek nesne."""
    b = base.copy()
    b.data = base.data.copy()
    t = turret.copy()
    t.data = turret.data.copy()
    t.location = (0, 0, MOUNT_Z)
    coll = bpy.data.collections[fl.PREVIEW_COLL]
    for o in (b, t):
        o.parent = None
        coll.objects.link(o)
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    b.select_set(True)
    t.select_set(True)
    bpy.context.view_layer.objects.active = b
    with bpy.context.temp_override(selected_objects=[b, t], active_object=b,
                                   selected_editable_objects=[b, t]):
        bpy.ops.object.join()
    b.name = name
    return b


def preview_levels(finals, path, **kw):
    objs = [joined(finals["base"], finals[lv], "pv_L%d" % lv) for lv in (1, 2, 3)]
    return fl.preview(objs, path, **kw)


def build_all(preview_dir=None):
    """5 kulenin butun 3D FBX'leri. preview_dir: kule basina 3 seviye seridi +
    'towers_all.png' (5 kule L3, yan yana). Dondurur {kod: sonuc}."""
    import os
    import tower_mg
    import towers
    allres, l3 = {}, []
    for code in ("mg", "cn", "sn", "tm", "rd"):
        if code == "mg":
            r, f = tower_mg.build_3d(preview_dir)
        else:
            r, f = towers.build_3d(code, preview_dir)
        allres[code] = r
        if preview_dir:
            l3.append(joined(f["base"], f[3], "pv_%s_L3" % code))
    if preview_dir:
        fl.preview(l3, os.path.join(preview_dir, "towers_all.png"), spacing=1.25,
                   size=(1500, 520))
    return allres
