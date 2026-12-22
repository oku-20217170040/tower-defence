"""Frontline asset kutuphanesi - ortak altyapi.

Butun asset'ler TEK bir ana dosyada yasar: frontline_assets.blend
(bu klasorde). Her sprite parcasi kendi koleksiyonundadir; ayni palet,
ayni toon malzeme, ayni isik ve ayni kamera kullanilir. Yeni bir asset
eklemek icin bu dosyadaki yardimcilari kullanan bir uretici script yaz
(ornek: tower_mg.py), calistir, sonra save_library() cagir.

Kullanim (Blender icinden):
    import sys; sys.path.insert(0, r"<repo>/tools/blender/library")
    import fl_lib, tower_mg
    fl_lib.open_library()      # varsa ana dosyayi acar, yoksa kurar
    tower_mg.build_all()       # koleksiyonlari (yeniden) kurar + render alir
    fl_lib.save_library()      # ana dosyayi diske yazar

Kurallar:
- Namlu yerel -Y'ye bakar (resimde asagi). TowerTurret'in taban kurali.
- Donme ekseni dunya orijinidir; kaide ve taret AYNI kadrajla render
  edilir ki Unity'de ust uste tam otursunlar.
- Tuval 1,4 birim genisliginde: 1 birim = 1 harita hucresi.
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Vector

import palette_data as pd

LIB_DIR = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(os.path.dirname(LIB_DIR)))
LIB_BLEND = os.environ.get("FL_BLEND") or os.path.join(LIB_DIR, "frontline_assets.blend")
OUT_TOWERS = os.path.join(REPO, "Assets", "Frontline", "Art", "TowerSet")
# Cevre, efekt ve mermi gorselleri: sahne kurucunun zaten okudugu klasor.
OUT_SPRITES = os.path.join(REPO, "Assets", "Sprites", "Frontline")
# 3D (FBX) ciktisi Assets/ DISINDA; Unity tarafi buradan alir.
# v2 (gorsel yon, 64 hucreli palet) ciktisi out3d_v2/; eski out3d/ dokunulmaz.
OUT3D = os.environ.get("FL_OUT3D") or os.path.join(REPO, "tools", "blender", "out3d_v2")

ROOT = "FL_ASSETS"          # butun asset koleksiyonlarinin ebeveyni
CANVAS = 1.4                # kameranin gordugu genislik (birim)
RESOLUTION = 512
OUTLINE_PX = 5.0

# Ortak palet (sRGB hex): palette_data.py'de (bpy'siz, PIL scripti de okur).
# Yeni renk gerekiyorsa oraya ekle; uretici script'e gomme - butun asset'ler
# ayni paleti paylasmali.
PALETTE = pd.PALETTE
TEX_ORDER = pd.TEX_ORDER


def _lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rgb(key):
    h = PALETTE[key].lstrip("#")
    return tuple(_lin(int(h[i:i + 2], 16) / 255.0) for i in (0, 2, 4))


# ---------------------------------------------------------------- dosya

def open_library():
    """Ana dosya varsa acar; yoksa bos bir sahne kurup rig'i hazirlar."""
    if os.path.exists(LIB_BLEND):
        if os.path.normcase(bpy.data.filepath) != os.path.normcase(LIB_BLEND):
            bpy.ops.wm.open_mainfile(filepath=LIB_BLEND)
    else:
        for ob in list(bpy.data.objects):
            bpy.data.objects.remove(ob, do_unlink=True)
    setup_rig()


def save_library():
    os.makedirs(LIB_DIR, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=LIB_BLEND, check_existing=False)
    return LIB_BLEND


# ------------------------------------------------------------------ rig

def setup_rig():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = RESOLUTION
    scene.render.resolution_y = RESOLUTION
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"

    cam = bpy.data.objects.get("FL_Camera")
    if cam is None:
        cam = bpy.data.objects.new("FL_Camera", bpy.data.cameras.new("FL_Camera"))
        scene.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = CANVAS
    cam.location = (0.0, 0.0, 5.0)
    cam.rotation_euler = (0.0, 0.0, 0.0)
    scene.camera = cam

    # Isik resmin sol ustunden gelir (butun asset'lerde ayni).
    sun = bpy.data.objects.get("FL_Sun")
    if sun is None:
        sun = bpy.data.objects.new("FL_Sun", bpy.data.lights.new("FL_Sun", "SUN"))
        scene.collection.objects.link(sun)
    sun.data.energy = 3.2
    # Golge KAPALI: toon bantlari esik degerinde; dusen golge bir yuzeyi
    # rastgele alt banda itiyordu (L2 govdesi koyu cikmisti).
    sun.data.use_shadow = False
    sun.rotation_euler = Vector((0.45, -0.45, -0.77)).to_track_quat("-Z", "Y").to_euler()

    world = scene.world or bpy.data.worlds.new("FL_World")
    scene.world = world
    world.use_nodes = True
    bg = next((n for n in world.node_tree.nodes if n.type == "BACKGROUND"), None)
    if bg is not None:
        bg.inputs[0].default_value = (1.0, 1.0, 1.0, 1.0)
        bg.inputs[1].default_value = 0.25

    # Kontur: Freestyle, mutlak kalinlik.
    scene.render.use_freestyle = True
    scene.render.line_thickness_mode = "ABSOLUTE"
    scene.render.line_thickness = 1.0   # birim; asil kalinlik linestyle.thickness (carpilir)
    layer = bpy.context.view_layer
    layer.use_freestyle = True
    fs = layer.freestyle_settings
    ls = fs.linesets[0] if len(fs.linesets) else fs.linesets.new("FL_Outline")
    ls.select_silhouette = True
    ls.select_border = True
    ls.select_crease = True
    ls.select_contour = True
    ls.select_external_contour = True
    ls.linestyle.thickness = OUTLINE_PX
    ls.linestyle.color = rgb("outline")

    if ROOT not in bpy.data.collections:
        scene.collection.children.link(bpy.data.collections.new(ROOT))


# ------------------------------------------------------------- malzeme

def toon(key):
    """Paletteki renk icin 4 bantli toon malzeme (golge/orta/acik/parlak)."""
    name = "FL_" + key
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
    diff.inputs[0].default_value = (1.0, 1.0, 1.0, 1.0)
    to_rgb = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    bands = [(0.0, 0.50), (0.30, 0.74), (0.62, 1.0), (0.93, 1.22)]
    els = ramp.color_ramp.elements
    while len(els) < len(bands):
        els.new(0.5)
    for el, (pos, val) in zip(els, bands):
        el.position = pos
        el.color = (val, val, val, 1.0)
    mul = nt.nodes.new("ShaderNodeVectorMath")
    mul.operation = "MULTIPLY"
    mul.inputs[1].default_value = rgb(key)
    emit = nt.nodes.new("ShaderNodeEmission")

    nt.links.new(diff.outputs[0], to_rgb.inputs[0])
    nt.links.new(to_rgb.outputs[0], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], mul.inputs[0])
    nt.links.new(mul.outputs[0], emit.inputs[0])
    nt.links.new(emit.outputs[0], out.inputs[0])
    return mat


# ---------------------------------------------------------- koleksiyon

def fresh_collection(name):
    """Ayni adli koleksiyonu bosaltip geri verir (tekrar calistirilabilir)."""
    root = bpy.data.collections[ROOT]
    coll = bpy.data.collections.get(name)
    if coll is None:
        coll = bpy.data.collections.new(name)
        root.children.link(coll)
    for ob in list(coll.objects):
        mesh = ob.data
        bpy.data.objects.remove(ob, do_unlink=True)
        if mesh is not None and mesh.users == 0:
            bpy.data.meshes.remove(mesh)
    return coll


# ------------------------------------------------------------- geometri

def _finish(name, bm, key, coll, loc, rot, bevel, smooth_sides=False):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    if smooth_sides == "all":
        for poly in mesh.polygons:
            poly.use_smooth = True
    elif smooth_sides:
        for poly in mesh.polygons:
            poly.use_smooth = abs(poly.normal.z) < 0.5
    mesh.materials.append(toon(key))
    ob = bpy.data.objects.new(name, mesh)
    coll.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = rot
    if bevel > 0.0:
        mod = ob.modifiers.new("bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 1
        mod.limit_method = "ANGLE"
        mod.angle_limit = math.radians(40.0)
    return ob


def box(coll, name, size, loc, key, bevel=0.02, rot=(0.0, 0.0, 0.0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]
        v.co.y *= size[1]
        v.co.z *= size[2]
    return _finish(name, bm, key, coll, loc, rot, bevel)


def cyl(coll, name, radius, depth, loc, key, verts=24, bevel=0.0,
        rot=(0.0, 0.0, 0.0), radius2=None, smooth=None):
    """Z ekseninde silindir. Yatay namlu icin along_y() kullan."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=verts,
                          radius1=radius,
                          radius2=radius if radius2 is None else radius2,
                          depth=depth)
    if smooth is None:
        smooth = verts >= 12
    return _finish(name, bm, key, coll, loc, rot, bevel, smooth_sides=smooth)


def ball(coll, name, radius, loc, key, squash=1.0, subdiv=2):
    """Yumusak kure (agac yapragi, toz bulutu). squash: Z ezme orani."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
    for v in bm.verts:
        v.co.z *= squash
    return _finish(name, bm, key, coll, loc, (0.0, 0.0, 0.0), 0.0, smooth_sides="all")


def rock(coll, name, radius, loc, key, seed=0, squash=0.7, rough=0.22):
    """Koseli tas: dusuk cozunurluklu kure + tohumlu rastgele bozma."""
    rng = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=radius)
    for v in bm.verts:
        v.co *= 1.0 + rng.uniform(-rough, rough)
        v.co.z *= squash
    return _finish(name, bm, key, coll, loc, (0.0, 0.0, rng.uniform(0.0, 6.28)), 0.0)


def star(coll, name, points, r_out, r_in, loc, key, rot_z=0.0, stretch_y=1.0):
    """Duz yildiz (namlu cakmasi, patlama). Yuzu +Z'ye bakar."""
    bm = bmesh.new()
    verts = []
    for i in range(points * 2):
        a = math.pi * i / points + rot_z
        r = r_out if i % 2 == 0 else r_in
        verts.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r * stretch_y, 0.0)))
    face = bm.faces.new(verts)
    bm.normal_update()
    if face.normal.z < 0:
        bmesh.ops.reverse_faces(bm, faces=[face])
    return _finish(name, bm, key, coll, loc, (0.0, 0.0, 0.0), 0.0)


def along_y():
    """cyl() icin: silindiri Y eksenine yatirir (namlu)."""
    return (math.radians(90.0), 0.0, 0.0)


def scale_collection(coll, factor):
    """Koleksiyondaki her parcayi orijine gore buyutur (taret/kaide orani)."""
    for ob in coll.objects:
        ob.location = ob.location * factor
        ob.scale = (factor, factor, factor)


# --------------------------------------------------------------- render

def render_collection(name, path, canvas=None, resolution=None):
    """Yalnizca verilen koleksiyonu render eder.

    canvas: kameranin gordugu genislik (birim). Kuleler ortak CANVAS'i
    kullanir (kaide ile taret ust uste otursun diye); cevre ve efektler
    kendi boyutuna gore kadraj verir.
    """
    root = bpy.data.collections[ROOT]
    for coll in root.children:
        coll.hide_render = coll.name != name
    os.makedirs(os.path.dirname(path), exist_ok=True)
    scene = bpy.context.scene
    scene.camera.data.ortho_scale = canvas or CANVAS
    scene.render.resolution_x = resolution or RESOLUTION
    scene.render.resolution_y = resolution or RESOLUTION
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    scene.camera.data.ortho_scale = CANVAS
    scene.render.resolution_x = RESOLUTION
    scene.render.resolution_y = RESOLUTION
    return path


def render_tilted(name, path, canvas, tilt_deg, target_y=0.0, resolution=None):
    """Koleksiyonu EGIK kamerayla render eder (2.5D yapilar icin).

    Kamera hedefin KUZEYINDE durur ve guneye-asagi bakar: yapilarin kuzey
    (+Y) cepheleri gorunur, catilar resimde asagi kayar. Oyunda dusman
    kuzeyden geldigi icin bu, ussun dusmana bakan cephesini gosterir.
    Resimde kuzey yine YUKARIDADIR.

    target_y: kameranin baktigi zemin noktasi (birim). Yuksek yapilarda
    catilar asagi kaydigi icin kadraji ortalamak uzere negatif verilir.
    Zemin Y ekseninde cos(tilt) kadar sikisir; ayni tilt ve ayni target_y
    ile render edilen iki katman ust uste TAM oturur.
    """
    root = bpy.data.collections[ROOT]
    for coll in root.children:
        coll.hide_render = coll.name != name
    os.makedirs(os.path.dirname(path), exist_ok=True)

    scene = bpy.context.scene
    cam = scene.camera
    old = (cam.location.copy(), cam.rotation_euler.copy(), cam.data.ortho_scale)
    tilt = math.radians(tilt_deg)

    cam.data.ortho_scale = canvas
    cam.rotation_euler = (-tilt, 0.0, 0.0)
    cam.location = (0.0, target_y + 5.0 * math.sin(tilt), 5.0 * math.cos(tilt))
    scene.render.resolution_x = resolution or RESOLUTION
    scene.render.resolution_y = resolution or RESOLUTION
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)

    cam.location, cam.rotation_euler, cam.data.ortho_scale = old
    scene.render.resolution_x = RESOLUTION
    scene.render.resolution_y = RESOLUTION
    return path


# ================================================================== 3D
# Spec: docs/specs/2026-12-09-3d-dunya-tasarimi.md bolum 4-5.
# Boru hatti: kaynak koleksiyon -> export_fbx():
#   modifier'lari uygula + tek mesh'e birlestir -> ters govde kontur ->
#   palet UV -> tek malzeme -> FBX (tools/blender/out3d/<grup>/<ad>.fbx).

PREVIEW_COLL = "FL_OUT3D"
PALETTE_PNG = os.path.join(OUT3D, "palette.png")
SHARED_MAT = "FL_palette"
UV_NAME = "UV0"
UV1_NAME = "UV1"            # birlik yuruyusu: (x = parca kimligi, y = mentese z); bkz. units.py
NOHULL_PROP = "fl_nohull"   # nesne ozel ozelligi: 1 -> kontur kabugu EKLENMEZ (kucuk detay / zemine yatik)
UV1_PROP = "uv1"            # nesne ozel ozelligi (kimlik, mentese) -> merge'de UV1'e yazilir
COL_NAME = "Col"            # kose rengi; alfa 1 = govde, 0 = kontur kabugu


def _eval_meshes(objs):
    dg = bpy.context.evaluated_depsgraph_get()
    for ob in objs:
        if ob.type != "MESH":
            continue
        ev = ob.evaluated_get(dg)
        me = bpy.data.meshes.new_from_object(ev, depsgraph=dg)
        me.transform(ob.matrix_world)
        yield ob, me


def tri_count(objs):
    """Ucgen sayisi (modifier'lar uygulanmis, n-gon = n-2)."""
    if isinstance(objs, bpy.types.Object):
        objs = [objs]
    n = 0
    for _, me in _eval_meshes(objs):
        n += sum(len(p.vertices) - 2 for p in me.polygons)
        bpy.data.meshes.remove(me)
    return n


def bounds(objs):
    """Dunya sinirlari (min, max) Vector ikilisi."""
    if isinstance(objs, bpy.types.Object):
        objs = [objs]
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for _, me in _eval_meshes(objs):
        for v in me.vertices:
            for i in range(3):
                lo[i] = min(lo[i], v.co[i])
                hi[i] = max(hi[i], v.co[i])
        bpy.data.meshes.remove(me)
    return lo, hi


def assert_budget(objs, max_tris, max_height=None, label=""):
    """Ucgen (ve istege bagli yukseklik) tavanini zorlar; asarsa hata firlatir."""
    n = tri_count(objs)
    _, hi = bounds(objs)
    ok = n <= max_tris and (max_height is None or hi.z <= max_height + 1e-6)
    print("  [butce] %-16s %4d / %4d tri   yukseklik %.2f%s  %s" % (
        label, n, max_tris, hi.z,
        "" if max_height is None else " / %.2f" % max_height,
        "OK" if ok else "ASILDI"))
    if not ok:
        raise AssertionError("%s butce asildi: %d tri (tavan %d), z=%.2f (tavan %s)"
                             % (label, n, max_tris, hi.z, max_height))
    return n


# 3D'de palet dokusu 64 hucre (spec 2026-12-10). 2D'ye ozel kule/us renkleri
# (rust, ice, crimson, armor, pave...) dokuda yok: export'ta en yakin doku
# anahtarina eslenir (yalnizca _key_of; 2D render'lar toon(key) ile kendi rengini korur).
ALIAS3D = {
    "rust": "dirt", "rust_dark": "dirt_dark", "rust_light": "brass",
    "ice": "water", "ice_dark": "water_deep", "ice_light": "stone_light",
    "lens": "snow",
    "crimson": "roof", "crimson_dark": "roof_dark", "crimson_light": "banner",
    "glow_red": "fire_mid",
    "white": "plaster", "white_dark": "stone", "signal": "brass",
    "core": "brass", "core_dark": "brass", "gate": "rubber",
    "armor": "olive", "armor_dark": "olive_dark", "armor_light": "olive_light",
    "pave": "cobble", "pave_dark": "stone_dark", "pave_light": "stone_light",
    # dusman birlikleri (units.py): foe_light/foe_glow artik kendi hucrelerinde
    "hazard": "brass", "pod": "foe_light", "pod_dark": "foe_dark", "tread": "rubber",
    "plate": "foe_dark", "plate_light": "foe", "rotor": "foe_light",
}


def _key_of(mat):
    k = mat.name[3:] if mat is not None and mat.name.startswith("FL_") else "stone"
    return ALIAS3D.get(k, k)


def merge_for_export(objs, name, sharp_angle=None):
    """Nesneleri (modifier + dunya donusumu uygulanmis) TEK mesh nesnesine
    toplar. Malzeme slotlari palet anahtarlari olarak kalir. Origin = dunya
    orijini. sharp_angle (derece): bu aciyi asan kenarlar keskin olur; None =
    hepsi yumusak."""
    verts, faces, fkeys, fsm, fuv1, fnh = [], [], [], [], [], []
    for ob, me in _eval_meshes(objs):
        keys = [_key_of(m) for m in ob.data.materials] or ["stone"]
        u1 = ob.get(UV1_PROP)
        u1 = (float(u1[0]), float(u1[1])) if u1 is not None else (0.0, 0.0)
        off = len(verts)
        verts += [tuple(v.co) for v in me.vertices]
        for p in me.polygons:
            faces.append([i + off for i in p.vertices])
            fkeys.append(keys[min(p.material_index, len(keys) - 1)])
            fsm.append(p.use_smooth)
            fuv1.append(u1)
            fnh.append(1 if ob.get(NOHULL_PROP) else 0)
        bpy.data.meshes.remove(me)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    used = []
    for k in fkeys:
        if k not in used:
            used.append(k)
    for k in used:
        mesh.materials.append(toon(k))
    for p, k, s in zip(mesh.polygons, fkeys, fsm):
        p.material_index = used.index(k)
        p.use_smooth = s
    if any(fnh):
        nh = mesh.attributes.new("nohull", "INT", "FACE")
        nh.data.foreach_set("value", fnh)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    if any(u != (0.0, 0.0) for u in fuv1):
        # Ikinci UV kanali (birlik yuruyusu): UV0 once acilir ki FBX'te 0. kanal
        # palet olsun, UV1 ikinci kanal. Her kose: (parca kimligi, menteşe z).
        bm.loops.layers.uv.new(UV_NAME)
        l1 = bm.loops.layers.uv.new(UV1_NAME)
        bm.faces.ensure_lookup_table()
        for f, u in zip(bm.faces, fuv1):
            for lp in f.loops:
                lp[l1].uv = u
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    if sharp_angle is not None:
        lim = math.radians(sharp_angle)
        for e in bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = e.calc_face_angle(0.0) <= lim
            else:
                e.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    ob = bpy.data.objects.new(name, mesh)
    coll = bpy.data.collections.get(PREVIEW_COLL)
    if coll is None:
        coll = bpy.data.collections.new(PREVIEW_COLL)
        bpy.context.scene.collection.children.link(coll)
    coll.objects.link(ob)
    return ob


def add_outline_hull(ob, thickness=0.025):
    """Ters govde kontur (spec 4): govdenin cevrik yuzlu, yumusatilmis
    normal boyunca `thickness` kadar sisirilmis kopyasi AYNI mesh'e eklenir.
    Kose rengi alfasi: govde 1, kabuk 0 (shader alfa 0'i ucuz 'outline'
    rengiyle boyar). thickness <= 0: yalniz alfa katmani eklenir (kontursuz).
    Cikan ucgenler butceye dahildir. Konumdan anahtarlanan ortak normal,
    keskin kenarlarda kabugun kopmasini onler."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    nhl = bm.faces.layers.int.get("nohull")
    col = bm.loops.layers.color.get(COL_NAME) or bm.loops.layers.color.new(COL_NAME)
    for f in bm.faces:
        for l in f.loops:
            l[col] = (1.0, 1.0, 1.0, 1.0)
    hull_faces = [f for f in bm.faces if not (nhl is not None and f[nhl])]
    if thickness > 0.0 and hull_faces:
        def key(co):
            return (round(co.x * 1e4), round(co.y * 1e4), round(co.z * 1e4))
        acc = {}
        for f in hull_faces:
            w = f.calc_area()
            for v in f.verts:
                k = key(v.co)
                acc[k] = acc.get(k, Vector()) + f.normal * w
        geom = set(hull_faces)
        for f in hull_faces:
            geom.update(f.verts)
            geom.update(f.edges)
        ret = bmesh.ops.duplicate(bm, geom=list(geom))["geom"]
        nverts = [g for g in ret if isinstance(g, bmesh.types.BMVert)]
        nfaces = [g for g in ret if isinstance(g, bmesh.types.BMFace)]
        bmesh.ops.reverse_faces(bm, faces=nfaces)
        for v in nverts:
            n = acc.get(key(v.co))
            if n is not None and n.length > 1e-9:
                v.co += n.normalized() * thickness
        for f in nfaces:
            for l in f.loops:
                l[col] = (1.0, 1.0, 1.0, 0.0)
    if nhl is not None:
        bm.faces.layers.int.remove(nhl)
    bm.to_mesh(me)
    bm.free()
    return ob


def shared_material():
    """Onizleme icin paylasilan malzeme (Unity'de shader bunun yerini alir):
    palet dokusu x 4 bant + alfa 0 -> kontur rengi."""
    mat = bpy.data.materials.get(SHARED_MAT) or bpy.data.materials.new(SHARED_MAT)
    mat.use_nodes = True
    mat.use_backface_culling = True   # ters kabuk yalniz govdenin disinda gorunur
    nt = mat.node_tree
    nt.nodes.clear()
    N = nt.nodes.new
    out = N("ShaderNodeOutputMaterial")
    emit = N("ShaderNodeEmission")
    tex = N("ShaderNodeTexImage")
    if os.path.exists(PALETTE_PNG):
        tex.image = bpy.data.images.load(PALETTE_PNG, check_existing=True)
        tex.image.reload()
    tex.interpolation = "Closest"
    uv = N("ShaderNodeUVMap")
    uv.uv_map = UV_NAME
    diff = N("ShaderNodeBsdfDiffuse")
    diff.inputs[0].default_value = (1.0, 1.0, 1.0, 1.0)
    to_rgb = N("ShaderNodeShaderToRGB")
    ramp = N("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    bands = [(0.0, 0.62), (0.18, 0.84), (0.55, 1.0)]      # spec 3: 3 bant
    els = ramp.color_ramp.elements
    while len(els) < len(bands):
        els.new(0.5)
    for el, (pos, val) in zip(els, bands):
        el.position = pos
        el.color = (val, val, val, 1.0)
    mul = N("ShaderNodeVectorMath")
    mul.operation = "MULTIPLY"
    vc = N("ShaderNodeVertexColor")
    vc.layer_name = COL_NAME
    mix = N("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs[6].default_value = rgb("outline") + (1.0,)   # A: alfa 0 (kontur)
    L = nt.links.new
    L(uv.outputs[0], tex.inputs[0])
    L(diff.outputs[0], to_rgb.inputs[0])
    L(to_rgb.outputs[0], ramp.inputs[0])
    L(ramp.outputs[0], mul.inputs[0])
    L(tex.outputs[0], mul.inputs[1])
    L(vc.outputs[1], mix.inputs[0])          # alfa 1 -> govde, 0 -> kontur
    L(mul.outputs[0], mix.inputs[7])         # B: alfa 1 (govde)
    L(mix.outputs[2], emit.inputs[0])
    L(emit.outputs[0], out.inputs[0])
    return mat


def bake_palette_uv(ob):
    """Her yuzun UV0'ini, malzeme anahtarinin palet hucresi merkezine yazar
    (u = (i+0.5)/64, v = 0.5) ve butun slotlari TEK paylasilan malzemede
    birlestirir. Atlas/UV acma yok."""
    me = ob.data
    keys = [_key_of(m) for m in me.materials]
    n = len(TEX_ORDER)
    uvl = me.uv_layers.get(UV_NAME) or me.uv_layers.new(name=UV_NAME)
    for p in me.polygons:
        k = keys[p.material_index]
        if k not in TEX_ORDER:
            raise KeyError("palet dokusunda yok: " + k)
        u = (TEX_ORDER.index(k) + 0.5) / n
        for li in p.loop_indices:
            uvl.data[li].uv = (u, 0.5)
    me.materials.clear()
    me.materials.append(shared_material())
    for p in me.polygons:
        p.material_index = 0
    return ob


def export_fbx(objs, name, group, outline=0.025, sharp_angle=None,
               max_tris=None, max_height=None, tag=None, empties=None, centered=False):
    """empties: [(ad, (x, y, z))] -> mesh'in cocugu bos objeler (Mount, Muzzle,
    Door); FBX'e dahil edilir. Kaynak nesneleri tek mesh'e toplayip FBX'e yazar.

    Dosya: OUT3D/<group>/<name>.fbx. Ciktida nesne sahnede kalir
    (FL_OUT3D koleksiyonu) ki onizleme alinabilsin; cleanup_out3d() siler.
    Ayarlar spec 5: apply_scale FBX_SCALE_ALL, bake_space_transform True,
    modifier'lar uygulanir, animasyon yok. Eksen: Blender varsayilani
    (forward -Z, up Y); Unity postprocessor'u olcumle duzeltir."""
    objs = list(objs)
    final = merge_for_export(objs, name, sharp_angle)
    add_outline_hull(final, outline)
    bake_palette_uv(final)
    lo, hi = bounds(final)
    if lo.z < -0.1 and not centered:   # centered: efektler, origin = merkez; 0.1'e kadar gomulme (kaya/cali) serbest; zemin onu gizler
        raise AssertionError("%s zeminin altina iniyor: z=%.3f" % (name, lo.z))
    assert_budget(final, max_tris or 10 ** 9, max_height, tag or name)
    kids = []
    for en, loc in (empties or []):
        e = bpy.data.objects.new(en, None)
        e.empty_display_type = "PLAIN_AXES"
        e.empty_display_size = 0.05
        coll_o = bpy.data.collections[PREVIEW_COLL]
        coll_o.objects.link(e)
        e.parent = final
        e.location = loc
        kids.append(e)
    path = os.path.join(OUT3D, group, name + ".fbx")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    final.select_set(True)
    for e in kids:
        e.select_set(True)
    bpy.context.view_layer.objects.active = final
    sel = [final] + kids
    with bpy.context.temp_override(selected_objects=sel, active_object=final,
                                   selected_editable_objects=sel):
        bpy.ops.export_scene.fbx(
            filepath=path, use_selection=True, object_types={"MESH", "EMPTY"},
            apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
            use_mesh_modifiers=True, bake_anim=False, add_leaf_bones=False,
            mesh_smooth_type="FACE", use_triangles=True, path_mode="STRIP",
            axis_forward="-Z", axis_up="Y")
    print("  [fbx] %s  %.2f x %.2f x %.2f  (%d bayt)" % (
        os.path.relpath(path, OUT3D), hi.x - lo.x, hi.y - lo.y, hi.z - lo.z,
        os.path.getsize(path)))
    return final


def cleanup_out3d():
    coll = bpy.data.collections.get(PREVIEW_COLL)
    if coll is None:
        return
    for ob in list(coll.objects):
        me = ob.data
        bpy.data.objects.remove(ob, do_unlink=True)
        if me is not None and me.users == 0:
            bpy.data.meshes.remove(me)
    bpy.data.collections.remove(coll)


def preview(finals, path, spacing=None, size=(1400, 560), eye=(-0.55, -1.0, 0.75),
            fov=32.0, extra=None, lifts=None, zoom=1.0):
    """Export edilen son nesneleri (kontur dahil) yan yana, perspektif 3/4
    acidan render eder. Zeminde 1x1 hucre karesi olcek verir. `extra`:
    (nesne, dx) listesi icin ek olcek referansi gerekirse."""
    scene = bpy.context.scene
    root = bpy.data.collections[ROOT]
    sp = spacing or max(1.4, max((bounds(o)[1].x - bounds(o)[0].x) for o in finals) + 0.5)
    tmp = []
    coll = bpy.data.collections[PREVIEW_COLL]
    hidden = [o for o in coll.objects if not o.hide_render]
    for o in hidden:
        o.hide_render = True        # orijindeki asil nesneler gorunmesin
    x0 = -sp * (len(finals) - 1) / 2.0
    gm = toon("grass")
    gl = toon("grass_light")
    gw = max(8.0, sp * len(finals) + 4.0)
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=gw / 2.0)
    me = bpy.data.meshes.new("pv_ground")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(gm)
    g = bpy.data.objects.new("pv_ground", me)
    g.location = (0, 0, -0.002)
    coll.objects.link(g)
    tmp.append(g)
    for i, o in enumerate(finals):
        cp = o.copy()
        cp.location = (x0 + i * sp, 0.0, (lifts[i] if lifts else 0.0))
        coll.objects.link(cp)
        tmp.append(cp)
        bm = bmesh.new()
        bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=0.5)
        m2 = bpy.data.meshes.new("pv_cell")
        bm.to_mesh(m2)
        bm.free()
        m2.materials.append(gl)
        cell = bpy.data.objects.new("pv_cell", m2)
        cell.location = (x0 + i * sp, 0.0, -0.001)
        coll.objects.link(cell)
        tmp.append(cell)
    # kamera
    cam = bpy.data.objects.new("pv_cam", bpy.data.cameras.new("pv_cam"))
    scene.collection.objects.link(cam)
    cam.data.angle = math.radians(fov)
    hmax = max(bounds(o)[1].z for o in finals)
    width = sp * len(finals)
    tgt = Vector((0.0, 0.0, max(0.3, hmax * 0.45)))
    d = Vector(eye).normalized()
    # yatay kadraj: genislik + pay; yatay FOV ~ aspect'e bagli
    aspect = size[0] / size[1]
    hfov = 2 * math.atan(math.tan(math.radians(fov) / 2) * 1.0)
    dist = max(width * 0.75 / math.tan(hfov / 2), hmax * 3.2 + 1.5) / zoom
    cam.location = tgt + d * dist
    cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
    old = dict(cam=scene.camera, fx=scene.render.use_freestyle,
               fxl=bpy.context.view_layer.use_freestyle,
               tr=scene.render.film_transparent, rx=scene.render.resolution_x,
               ry=scene.render.resolution_y, hr=root.hide_render,
               fp=scene.render.filepath, sun=bpy.data.objects["FL_Sun"].data.use_shadow)
    scene.camera = cam
    scene.render.use_freestyle = False
    bpy.context.view_layer.use_freestyle = False
    scene.render.film_transparent = False
    scene.render.resolution_x, scene.render.resolution_y = size
    root.hide_render = True
    coll.hide_render = False
    world = scene.world.node_tree.nodes
    bg = next(n for n in world if n.type == "BACKGROUND")
    oldbg = (tuple(bg.inputs[0].default_value), bg.inputs[1].default_value)
    bg.inputs[0].default_value = (0.62, 0.78, 0.9, 1.0)
    bg.inputs[1].default_value = 1.0
    scene.render.filepath = path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for o in tmp:
        o.hide_render = False
    try:
        bpy.ops.render.render(write_still=True)
    finally:
        for o in hidden:
            o.hide_render = False
        scene.camera = old["cam"]
        scene.render.use_freestyle = old["fx"]
        bpy.context.view_layer.use_freestyle = old["fxl"]
        scene.render.film_transparent = old["tr"]
        scene.render.resolution_x, scene.render.resolution_y = old["rx"], old["ry"]
        root.hide_render = old["hr"]
        scene.render.filepath = old["fp"]
        bg.inputs[0].default_value, bg.inputs[1].default_value = oldbg
        for o in tmp:
            m = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            if m.users == 0:
                bpy.data.meshes.remove(m)
        bpy.data.objects.remove(cam, do_unlink=True)
    return path
