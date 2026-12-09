"""Dusman birlikleri: yedi tur, kuleler ve usle ayni toon + kontur stili.

Tema askeri (docs/notes/2026-08-21-askeri-tema-sozlugu.md): birlikler bir
ordunun araclaridir. Dusman rengi MOR-LACIVERT + turuncu goz: oyuncunun
hicbir kulesiyle (zeytin, pas, buz mavisi, kirmizi, beyaz) karismaz ve
kum/cim zeminde net okunur.

Her tur silueti MEKANIGINI soyler:
  infantry  Piyade     kucuk tekerlekli arac - siradan birlik
  scout     Izci       dar, sivri, antenli - hizli ve kesif yapar
  soldier   Asker      paletli agir tank - dayanikli
  blind     Kor        penceresiz, kapali zirh + on kepce - izi ve yemi gormez
  brood     Kulucka    sirtinda kapsuller tasiyan arac - olunce bolunur
  queen     Kralice    buyuk komuta araci, parlayan kubbe - en iri hedef
  flyer     Ucan       dort pervaneli insansiz hava araci - koridor tanimaz

Burun yerel -Y'ye (resimde asagi) bakar; UnitAgent bu kurala gore dondurur.
Boyut farki kodda verilir (UnitSpawner: izci x0,7, asker x1,35, kralice
x1,8); burada hepsi kadraji benzer oranda doldurur.

Koleksiyonlar: UN_<tur>     Cikti: Assets/Sprites/Frontline/u_<tur>.png

3D (build_3d): koleksiyonlar U3_<tur>, cikti tools/blender/out3d/units/<tur>.fbx.
Yuruyus KEMIKSIZ, shader ile; parcalar ayri obje, export'ta tek mesh.

UV1 SEMASI (ikinci UV kanali, her kose icin; FBX'te UV1 = 2. kanal, UV0 = palet):
  UV1.x = parca kimligi
     0 govde (sabit: govde, bas, taret, anten tabani, kontur kabugu dahil)
     1 bacak A   (sol on / sag arka: ters fazli salinim, A ve B 180 derece fark)
     2 bacak B
     3 kanat / sallanan uzuv (flyer kanatlari, kulucka kapsulleri, izci anteni)
     4 kol (govde disi on uzuv: piyade kollari, kor kepce kollari, kralice kiskaclari)
  UV1.y = mentese yuksekligi (birim = hucre, taban z = 0): parcanin govdeye bagli
     oldugu nokta. Shader parcayi (y_yerel = 0, z = UV1.y) noktasindan gecen EKSEN
     etrafinda doner: bacak/kol icin eksen X (burun -Y yonunde one-arkaya salinim,
     kol yonu x isaretine gore ters), kanat icin eksen Y (yukari-asagi cirpma, x
     isaretine gore simetrik). Bacaklar mentesesine gore asagi uzanir (taban z=0).
  Bacaklar yerel Y=0'a yakin tutulur (|y| <= ~0.2): eksen y=0'dan gectigi icin
  uzak parcalar donerken hafif yukselir.
Kontur kabugu, kaynak yuzlerin UV1'ini aynen tasir (kabuk parcayla birlikte salinir).
"""
import math
import os

import fl_lib as fl

fl.PALETTE.update({          # foe/foe_dark/foe_light/foe_glow/foe_eye palette_data.py'de (v2)
    "pod":        "#e0a83a",
    "pod_dark":   "#a8761f",
    "tread":      "#23262a",
    "plate":      "#555b66",
    "plate_light": "#8a919c",
    "rotor":      "#c9d2dc",
})

Z = 0.12


def _wheels(c, t, xs, ys, size=(0.07, 0.15, 0.08)):
    i = 0
    for x in xs:
        for y in ys:
            fl.box(c, "%s_wheel%d" % (t, i), size, (x, y, 0.05), "tread", bevel=0.02)
            i += 1


def _eye(c, t, y, r=0.05, x=0.0, z=0.22):
    """One bakan 'goz': birligin nereye gittigini soyleyen tek sicak renk."""
    fl.cyl(c, t + "_eyering", r + 0.02, 0.02, (x, y, z), "foe_dark", verts=14)
    fl.cyl(c, t + "_eye", r, 0.02, (x, y, z + 0.015), "foe_eye", verts=14)


def infantry(c):
    t = "inf"
    _wheels(c, t, (-0.21, 0.21), (-0.16, 0.18))
    fl.box(c, t + "_hull", (0.34, 0.56, 0.14), (0, 0, Z), "foe", bevel=0.07)
    fl.box(c, t + "_cab", (0.24, 0.20, 0.07), (0, -0.10, 0.215), "foe_light", bevel=0.03)
    fl.box(c, t + "_bed", (0.24, 0.18, 0.05), (0, 0.16, 0.20), "foe_dark", bevel=0.02)
    _eye(c, t, -0.235, r=0.04, z=0.185)


def scout(c):
    t = "sct"
    _wheels(c, t, (-0.20, 0.20), (0.22,), size=(0.07, 0.17, 0.08))
    fl.box(c, t + "_fork", (0.07, 0.17, 0.08), (0, -0.24, 0.05), "tread", bevel=0.02)
    # Ok ucu govde: ucgen prizma, sivri ucu -Y'de (one). create_cone'un
    # ilk kosesi +Y'de dogdugu icin 180 derece cevrilir.
    fl.cyl(c, t + "_hull", 0.34, 0.12, (0, 0.02, Z), "foe", verts=3, bevel=0.04,
           rot=(0, 0, math.radians(180)), smooth=False)
    fl.box(c, t + "_tail", (0.34, 0.14, 0.10), (0, 0.24, 0.13), "foe_dark", bevel=0.03)
    fl.box(c, t + "_spine", (0.06, 0.36, 0.03), (0, 0.02, 0.195), "foe_light", bevel=0.0)
    fl.box(c, t + "_mast", (0.02, 0.22, 0.02), (0.12, 0.30, 0.20), "tread", bevel=0.0)
    fl.cyl(c, t + "_masttip", 0.03, 0.02, (0.12, 0.41, 0.21), "foe_eye", verts=10)
    _eye(c, t, -0.14, r=0.038, z=0.21)


def soldier(c):
    t = "sld"
    for i, x in enumerate((-0.30, 0.30)):
        fl.box(c, "%s_tread%d" % (t, i), (0.14, 0.78, 0.10), (x, 0, 0.05), "tread", bevel=0.03)
        for k in range(5):
            fl.box(c, "%s_link%d_%d" % (t, i, k), (0.15, 0.03, 0.012),
                   (x, -0.30 + 0.15 * k, 0.106), "plate", bevel=0.0)
    fl.box(c, t + "_hull", (0.48, 0.68, 0.14), (0, 0, Z + 0.02), "foe", bevel=0.06)
    fl.box(c, t + "_glacis", (0.40, 0.12, 0.05), (0, -0.27, 0.225), "foe_dark", bevel=0.02)
    fl.cyl(c, t + "_turret", 0.19, 0.08, (0, 0.06, 0.25), "foe_light", verts=8, bevel=0.025,
           rot=(0, 0, math.radians(22.5)), smooth=False)
    fl.cyl(c, t + "_gun", 0.045, 0.34, (0, -0.24, 0.25), "tread", verts=12, rot=fl.along_y())
    fl.cyl(c, t + "_muzzle", 0.06, 0.05, (0, -0.40, 0.25), "plate", verts=12, rot=fl.along_y())
    _eye(c, t, 0.06, r=0.045, z=0.30)


def blind(c):
    t = "bld"
    _wheels(c, t, (-0.25, 0.25), (-0.20, 0.0, 0.20), size=(0.08, 0.15, 0.08))
    # Kapali zirh: pencere yok, goz yok - "gormuyor".
    fl.box(c, t + "_hull", (0.44, 0.66, 0.16), (0, 0.03, Z + 0.01), "plate", bevel=0.05)
    fl.box(c, t + "_roof", (0.32, 0.50, 0.05), (0, 0.05, 0.235), "plate_light", bevel=0.03)
    # On kepce: onune ne cikarsa surer.
    fl.box(c, t + "_blade", (0.56, 0.08, 0.12), (0, -0.36, 0.09), "foe_dark", bevel=0.025)
    for i, x in enumerate((-0.17, 0.17)):
        fl.box(c, "%s_arm%d" % (t, i), (0.05, 0.12, 0.05), (x, -0.30, 0.13), "tread", bevel=0.01)
    # Capraz baglama plakalari: kapali, muhurlu arac.
    for i, a in enumerate((35.0, -35.0)):
        fl.box(c, "%s_x%d" % (t, i), (0.36, 0.045, 0.012), (0, 0.05, 0.265), "foe_dark",
               bevel=0.0, rot=(0, 0, math.radians(a)))
    for i, (x, y) in enumerate(((-0.12, -0.16), (0.12, -0.16), (-0.12, 0.26), (0.12, 0.26))):
        fl.cyl(c, "%s_rivet%d" % (t, i), 0.022, 0.015, (x, y, 0.265), "tread", verts=6, smooth=False)


def brood(c):
    t = "brd"
    _wheels(c, t, (-0.24, 0.24), (-0.22, 0.02, 0.26), size=(0.08, 0.15, 0.08))
    fl.box(c, t + "_hull", (0.42, 0.76, 0.13), (0, 0.02, Z), "foe", bevel=0.05)
    fl.box(c, t + "_cab", (0.30, 0.16, 0.07), (0, -0.26, 0.205), "foe_light", bevel=0.03)
    fl.box(c, t + "_rack", (0.36, 0.48, 0.03), (0, 0.11, 0.195), "foe_dark", bevel=0.01)
    # Sirtindaki kapsuller: olunce yavrulara bolunecegini soyler.
    spots = ((-0.09, -0.05), (0.09, -0.05), (-0.09, 0.11), (0.09, 0.11), (0.0, 0.27))
    for i, (x, y) in enumerate(spots):
        fl.ball(c, "%s_pod%d" % (t, i), 0.075, (x, y, 0.24), "pod", squash=0.7)
        fl.cyl(c, "%s_podcap%d" % (t, i), 0.028, 0.012, (x, y, 0.295), "pod_dark", verts=10)
    _eye(c, t, -0.345, r=0.038, z=0.20)


def queen(c):
    t = "qun"
    _wheels(c, t, (-0.33, 0.33), (-0.24, 0.0, 0.24), size=(0.10, 0.17, 0.09))
    fl.cyl(c, t + "_hull", 0.37, 0.14, (0, 0, Z + 0.01), "foe", verts=6, bevel=0.05,
           rot=(0, 0, math.radians(30)), smooth=False)
    fl.cyl(c, t + "_deck", 0.28, 0.05, (0, 0, 0.225), "foe_dark", verts=6, bevel=0.02,
           rot=(0, 0, math.radians(30)), smooth=False)
    # Parlayan komuta kubbesi: en iri, en degerli hedef.
    fl.cyl(c, t + "_ring", 0.17, 0.04, (0, 0, 0.27), "tread", verts=24)
    fl.ball(c, t + "_dome", 0.135, (0, 0, 0.29), "foe_eye", squash=0.6)
    fl.cyl(c, t + "_core", 0.055, 0.02, (0, 0, 0.375), "foe_glow", verts=16)
    # Tac: dort anten.
    for i in range(4):
        a = math.radians(45 + 90 * i)
        x, y = 0.27 * math.cos(a), 0.27 * math.sin(a)
        fl.cyl(c, "%s_post%d" % (t, i), 0.04, 0.06, (x, y, 0.27), "foe_light", verts=10)
        fl.cyl(c, "%s_tip%d" % (t, i), 0.022, 0.02, (x, y, 0.31), "foe_eye", verts=8)
    fl.box(c, t + "_prow", (0.20, 0.10, 0.08), (0, -0.37, 0.14), "foe_light", bevel=0.03)


def flyer(c):
    t = "fly"
    # X govde: dort kol, uclarinda pervane diski.
    for i in range(4):
        a = math.radians(45 + 90 * i)
        ca, sa = math.cos(a), math.sin(a)
        fl.box(c, "%s_arm%d" % (t, i), (0.36, 0.05, 0.04), (ca * 0.18, sa * 0.18, 0.20),
               "foe_dark", bevel=0.01, rot=(0, 0, a))
        fl.cyl(c, "%s_rotor%d" % (t, i), 0.15, 0.012, (ca * 0.33, sa * 0.33, 0.25), "rotor", verts=24)
        fl.box(c, "%s_blade%d" % (t, i), (0.28, 0.03, 0.008), (ca * 0.33, sa * 0.33, 0.262),
               "plate", bevel=0.0, rot=(0, 0, a + math.radians(60)))
        fl.cyl(c, "%s_hub%d" % (t, i), 0.035, 0.03, (ca * 0.33, sa * 0.33, 0.27), "tread", verts=10)
    fl.box(c, t + "_body", (0.20, 0.34, 0.10), (0, -0.01, 0.22), "foe", bevel=0.05)
    fl.box(c, t + "_nose", (0.12, 0.10, 0.07), (0, -0.20, 0.21), "foe_light", bevel=0.03)
    fl.box(c, t + "_fin", (0.24, 0.05, 0.03), (0, 0.17, 0.25), "foe_dark", bevel=0.01)
    _eye(c, t, -0.07, r=0.04, z=0.285)


UNITS = [
    ("infantry", infantry, 0.86),
    ("scout",    scout,    0.98),
    ("soldier",  soldier,  1.02),
    ("blind",    blind,    0.98),
    ("brood",    brood,    1.02),
    ("queen",    queen,    1.04),
    ("flyer",    flyer,    1.10),
]


def build_all(render=True):
    out = []
    for name, make, canvas in UNITS:
        c = fl.fresh_collection("UN_" + name)
        make(c)
        if render:
            out.append(fl.render_collection(
                c.name, os.path.join(fl.OUT_SPRITES, "u_%s.png" % name), canvas=canvas))
    return out


# ================================================================== 3D
# Birlik 3D: 1 birim = 1 hucre, birlik <= 0.7, kralice <= 1.1, yukseklik <= 0.6
# (kralice haric); origin zemin merkezi, burun -Y. UV1 semasi dosya basinda.
# Yuruyus icin birlikler bacakli yurur: sevimli ama tehditkar "bocek-robot".

UV1_BODY, UV1_LEG_A, UV1_LEG_B, UV1_WING, UV1_ARM = 0, 1, 2, 3, 4
OUT_GROUP = "units"


def _p(ob, pid, hinge=0.0):
    """Nesneyi yuruyus parcasi olarak etiketler (merge'de UV1'e yazilir)."""
    ob[fl.UV1_PROP] = (float(pid), float(hinge))
    return ob


def _box(c, name, size, loc, key, pid=0, hinge=0.0, rot=(0, 0, 0), bevel=0.0):
    return _p(fl.box(c, name, size, loc, key, bevel=bevel, rot=rot), pid, hinge)


def _cyl(c, name, r, depth, loc, key, verts=8, pid=0, hinge=0.0, rot=(0, 0, 0),
         radius2=None, smooth=None):
    return _p(fl.cyl(c, name, r, depth, loc, key, verts=verts, rot=rot,
                     radius2=radius2, smooth=smooth), pid, hinge)


def _blob(c, name, r, loc, key, scale=(1, 1, 1), pid=0, hinge=0.0, subdiv=1):
    ob = fl.ball(c, name, r, loc, key, squash=1.0, subdiv=subdiv)
    ob.scale = scale
    return _p(ob, pid, hinge)


def _leg(c, name, x, y, h, w, d, key, foot, pid, foot_w=1.3, foot_d=1.7, step=0.0):
    """Bacak: zeminden menteseye (z=h) uzanan kolon + yassi ayak. Mentese = h."""
    _box(c, name + "_up", (w, d, h + 0.03), (x, y, (h + 0.03) / 2), key, pid, h)
    _box(c, name + "_ft", (w * foot_w, d * foot_d, 0.045),
         (x, y - d * (foot_d - 1.0) * 0.5 + step, 0.0225), foot, pid, h)


def _eye3(c, name, loc, r=0.05, ring=True):
    """One bakan goz (eksen Y): halka + turuncu disk."""
    x, y, z = loc
    if ring:
        _cyl(c, name + "_ring", r + 0.02, 0.02, (x, y + 0.012, z), "foe_dark", verts=10,
             rot=fl.along_y())
    _cyl(c, name, r, 0.02, (x, y, z), "foe_eye", verts=10, rot=fl.along_y())


def infantry3(c):
    """Piyade: tombul govde + kask-bas, iki kisa bacak, iki kisa kol, tek goz."""
    t = "inf"
    _leg(c, t + "_la", -0.09, 0.0, 0.13, 0.10, 0.12, "foe_dark", "tread", UV1_LEG_A)
    _leg(c, t + "_lb", 0.09, 0.0, 0.13, 0.10, 0.12, "foe_dark", "tread", UV1_LEG_B)
    _cyl(c, t + "_torso", 0.17, 0.25, (0, 0.0, 0.265), "foe", verts=8, radius2=0.14)
    _box(c, t + "_belt", (0.31, 0.27, 0.035), (0, 0.0, 0.165), "foe_dark")
    _box(c, t + "_pack", (0.20, 0.09, 0.17), (0, 0.15, 0.30), "plate", bevel=0.02)
    _blob(c, t + "_head", 0.14, (0, -0.02, 0.43), "foe_light", scale=(1.1, 1.0, 0.82))
    _box(c, t + "_visor", (0.22, 0.06, 0.07), (0, -0.115, 0.435), "foe_dark")
    _eye3(c, t + "_eye", (0, -0.15, 0.435), r=0.04, ring=False)
    for i, x in enumerate((-0.235, 0.235)):
        _box(c, "%s_arm%d" % (t, i), (0.075, 0.09, 0.18), (x, -0.01, 0.285), "foe_dark",
             UV1_ARM, 0.365)
        _box(c, "%s_hand%d" % (t, i), (0.085, 0.10, 0.06), (x, -0.025, 0.175), "tread",
             UV1_ARM, 0.365)


def scout3(c):
    """Izci: dar ok-ucu govde one egik, uzun ince bacaklar, iki sallanan anten."""
    t = "sct"
    _leg(c, t + "_la", -0.10, 0.07, 0.27, 0.06, 0.08, "foe_dark", "tread", UV1_LEG_A,
         foot_w=1.5, foot_d=2.0)
    _leg(c, t + "_lb", 0.10, 0.07, 0.27, 0.06, 0.08, "foe_dark", "tread", UV1_LEG_B,
         foot_w=1.5, foot_d=2.0)
    _cyl(c, t + "_hull", 0.30, 0.12, (0, 0.02, 0.33), "foe", verts=3, smooth=False,
         rot=(0, 0, math.radians(180)))
    _box(c, t + "_tail", (0.26, 0.15, 0.10), (0, 0.22, 0.33), "foe_dark", bevel=0.03)
    _box(c, t + "_spine", (0.05, 0.40, 0.03), (0, 0.03, 0.405), "foe_light")
    _eye3(c, t + "_eye", (0, -0.17, 0.35), r=0.035, ring=False)
    for i, x in enumerate((-0.09, 0.09)):
        _box(c, "%s_ant%d" % (t, i), (0.018, 0.018, 0.20), (x, 0.24, 0.45), "tread",
             UV1_WING, 0.38, rot=(math.radians(-20), 0, 0))
        _cyl(c, "%s_ant%dtip" % (t, i), 0.026, 0.026, (x, 0.275, 0.545), "foe_eye",
             verts=6, pid=UV1_WING, hinge=0.38)


def soldier3(c):
    """Zirhli asker: yassi, genis, kalin bacaklar, genis omuz zirhi, buyuk top."""
    t = "sld"
    _leg(c, t + "_la", -0.19, 0.02, 0.17, 0.17, 0.22, "plate", "tread", UV1_LEG_A,
         foot_w=1.2, foot_d=1.3)
    _leg(c, t + "_lb", 0.19, 0.02, 0.17, 0.17, 0.22, "plate", "tread", UV1_LEG_B,
         foot_w=1.2, foot_d=1.3)
    _box(c, t + "_hull", (0.46, 0.46, 0.17), (0, 0.03, 0.27), "foe", bevel=0.05)
    _box(c, t + "_glacis", (0.38, 0.09, 0.12), (0, -0.22, 0.26), "foe_dark", bevel=0.03)
    for i, x in enumerate((-0.265, 0.265)):
        _box(c, "%s_pauld%d" % (t, i), (0.10, 0.28, 0.10), (x, 0.03, 0.38), "plate_light", bevel=0.03)
    _cyl(c, t + "_turret", 0.17, 0.10, (0, 0.08, 0.405), "foe_light", verts=8, smooth=False,
         rot=(0, 0, math.radians(22.5)))
    _cyl(c, t + "_gun", 0.045, 0.28, (0, -0.17, 0.41), "tread", verts=8, rot=fl.along_y())
    _cyl(c, t + "_muzzle", 0.06, 0.06, (0, -0.32, 0.41), "plate", verts=8, rot=fl.along_y())
    _eye3(c, t + "_eye", (0, -0.27, 0.275), r=0.04)


def blind3(c):
    """Kor: kapali, penceresiz zirh + on kepce (kollarla sallanir). Goz YOK."""
    t = "bld"
    for i, x in enumerate((-0.19, 0.19)):
        for j, y in enumerate((-0.11, 0.12)):
            _leg(c, "%s_l%d%d" % (t, i, j), x, y, 0.13, 0.09, 0.11, "foe_dark", "tread",
                 UV1_LEG_A if (i + j) % 2 == 0 else UV1_LEG_B)
    _box(c, t + "_hull", (0.46, 0.50, 0.17), (0, 0.02, 0.22), "plate", bevel=0.05)
    _box(c, t + "_roof", (0.34, 0.38, 0.05), (0, 0.04, 0.33), "plate_light", bevel=0.02)
    for i, a in enumerate((35.0, -35.0)):
        _box(c, "%s_x%d" % (t, i), (0.36, 0.045, 0.012), (0, 0.04, 0.36), "foe_dark",
             rot=(0, 0, math.radians(a)))
    for i, x in enumerate((-0.16, 0.16)):
        _box(c, "%s_arm%d" % (t, i), (0.06, 0.15, 0.06), (x, -0.27, 0.19), "tread",
             UV1_ARM, 0.20)
    _box(c, t + "_blade", (0.58, 0.07, 0.15), (0, -0.33, 0.13), "foe", UV1_ARM, 0.20, bevel=0.025)
    _box(c, t + "_edge", (0.58, 0.05, 0.035), (0, -0.355, 0.065), "foe_dark", UV1_ARM, 0.20)


def brood3(c):
    """Kulucka: sisman karin, sirtinda sallanan kapsuller, iki kisa bacak."""
    t = "brd"
    _leg(c, t + "_la", -0.13, 0.0, 0.12, 0.09, 0.10, "foe_dark", "tread", UV1_LEG_A)
    _leg(c, t + "_lb", 0.13, 0.0, 0.12, 0.09, 0.10, "foe_dark", "tread", UV1_LEG_B)
    _blob(c, t + "_belly", 0.24, (0, 0.06, 0.26), "foe", scale=(1.0, 1.05, 0.85))
    _cyl(c, t + "_head", 0.13, 0.20, (0, -0.22, 0.27), "foe_light", verts=8,
         radius2=0.10, rot=fl.along_y())
    _eye3(c, t + "_eye", (0, -0.325, 0.285), r=0.04, ring=False)
    _box(c, t + "_rack", (0.28, 0.36, 0.03), (0, 0.09, 0.405), "foe_dark")
    pods = ((-0.075, -0.02), (0.075, -0.02), (-0.075, 0.16), (0.075, 0.16))
    for i, (x, y) in enumerate(pods):
        _cyl(c, "%s_pod%d" % (t, i), 0.075, 0.13, (x, y, 0.485), "pod", verts=6,
             radius2=0.04, pid=UV1_WING, hinge=0.42)
        _cyl(c, "%s_podcap%d" % (t, i), 0.026, 0.012, (x, y, 0.556), "foe_eye", verts=6,
             pid=UV1_WING, hinge=0.42)


def queen3(c):
    """Kralice: iri tac'li kubbe-govde, dort kalin bacak, iki on kiskac (kol)."""
    t = "qun"
    legs = ((-0.30, 0.10, UV1_LEG_A), (0.30, 0.10, UV1_LEG_B),
            (-0.30, -0.12, UV1_LEG_B), (0.30, -0.12, UV1_LEG_A))
    for i, (x, y, pid) in enumerate(legs):
        _leg(c, "%s_l%d" % (t, i), x, y, 0.24, 0.13, 0.15, "foe_dark", "tread", pid,
             foot_w=1.3, foot_d=1.5)
    _blob(c, t + "_abd", 0.40, (0, 0.10, 0.42), "foe", scale=(1.0, 1.05, 0.80), subdiv=2)
    _blob(c, t + "_thorax", 0.26, (0, -0.18, 0.46), "foe_light", scale=(1.1, 1.0, 0.85))
    _cyl(c, t + "_deck", 0.30, 0.05, (0, 0.10, 0.72), "foe_dark", verts=8, smooth=False)
    _blob(c, t + "_dome", 0.17, (0, 0.10, 0.76), "foe_glow", scale=(1, 1, 0.7))
    _cyl(c, t + "_core", 0.06, 0.03, (0, 0.10, 0.86), "foe_eye", verts=8)
    for i in range(5):                                   # tac: bes sivri
        a = math.radians(90 + 72 * i + 36)
        x, y = 0.26 * math.cos(a), 0.10 + 0.26 * math.sin(a)
        _cyl(c, "%s_spike%d" % (t, i), 0.045, 0.20, (x, y, 0.84), "foe_light", verts=6,
             radius2=0.0)
    _eye3(c, t + "_eye", (0, -0.43, 0.50), r=0.07)
    for i, x in enumerate((-0.40, 0.40)):                # kiskaclar
        _box(c, "%s_claw%d" % (t, i), (0.11, 0.26, 0.11), (x, -0.27, 0.34), "plate_light",
             UV1_ARM, 0.46)
        _box(c, "%s_jaw%d" % (t, i), (0.17, 0.10, 0.09), (x * 0.95, -0.43, 0.34), "foe_dark",
             UV1_ARM, 0.46)


def flyer3(c):
    """Ucan: tombul govde, iri goz, sokucu kuyruk, dort kanat (cirpar), havada z~0.5."""
    t = "fly"
    _blob(c, t + "_body", 0.15, (0, -0.02, 0.44), "foe", scale=(0.95, 1.25, 0.85))
    _blob(c, t + "_head", 0.10, (0, -0.19, 0.45), "foe_light")
    _eye3(c, t + "_eye", (0, -0.285, 0.46), r=0.05, ring=False)
    _cyl(c, t + "_stinger", 0.06, 0.16, (0, 0.25, 0.42), "foe_dark", verts=6, radius2=0.0,
         rot=(math.radians(-90), 0, 0))
    _box(c, t + "_band", (0.26, 0.05, 0.11), (0, 0.06, 0.45), "foe_dark")
    for i, x in enumerate((-1, 1)):                      # iki cift kanat
        for j, (y, sz) in enumerate(((-0.02, 0.25), (0.14, 0.19))):
            _box(c, "%s_wing%d%d" % (t, i, j), (sz, 0.14, 0.014),
                 (x * (0.07 + sz / 2), y, 0.53), "rotor", UV1_WING, 0.52)
    for i, x in enumerate((-0.07, 0.07)):                # sarkan ayaklar
        _box(c, "%s_foot%d" % (t, i), (0.03, 0.03, 0.11), (x, -0.06, 0.30), "tread")


# (ad, uretici, ucgen tavani, yukseklik tavani)
UNITS3D = [
    ("infantry", infantry3, 800, 0.6),
    ("scout",    scout3,    800, 0.6),
    ("soldier",  soldier3,  900, 0.6),
    ("blind",    blind3,    800, 0.6),
    ("brood",    brood3,    800, 0.6),
    ("queen",    queen3,    1800, 1.0),
    ("flyer",    flyer3,    700, 0.6),
]
LAST_FINALS = []
FOOT_CAP = {"queen": 1.1}   # tum diger birlikler 0.7


def build_3d(only=None, preview_dir=None):
    """7 birligin FBX'ini uretir (out3d/units/<ad>.fbx). Dondurur {ad: ucgen}.
    preview_dir: 'units_all.png' (7 birlik yan yana, kule olcegiyle) yazar."""
    import os
    fl.cleanup_out3d()
    res, finals = {}, []
    for name, make, max_tris, max_h in UNITS3D:
        if only and name != only:
            continue
        c = fl.fresh_collection("U3_" + name)
        make(c)
        ob = fl.export_fbx(c.objects, name, OUT_GROUP, outline=0.022, sharp_angle=40.0,
                           max_tris=max_tris, max_height=max_h, tag=name)
        lo, hi = fl.bounds(ob)
        cap = FOOT_CAP.get(name, 0.7)
        ext = max(hi.x - lo.x, hi.y - lo.y)
        if ext > cap + 1e-6:
            raise AssertionError("%s ayak izi %.3f > %.2f" % (name, ext, cap))
        res[name] = fl.tri_count(ob)
        finals.append(ob)
    LAST_FINALS[:] = finals
    if preview_dir:
        fl.preview(finals, os.path.join(preview_dir, "units_all.png"), spacing=1.2,
                   size=(1700, 420))
    return res
