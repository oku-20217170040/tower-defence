"""Kontrol sahnesi: us + 5 kule (L3) + mg L1/L2/L3 + 7 birlik yan yana, oyun kamerasi
acisindan (egim 58 derece, guneyden, FOV 30) ve 3/4 acidan. Olcek/uyum gozle kontrol edilir.
Onkosul: ayni oturumda units -> towers_v2 -> base uretilmis olmali (FL_OUT3D'de)."""
import math
import os

import bpy

import fl_lib as fl
from base_v2 import _compose


def build(preview_dir):
    coll = bpy.data.collections[fl.PREVIEW_COLL]
    g = lambda n: coll.objects[n]
    parts = [(g("home_ground"), (0, 0, 0)), (g("home_castle"), (0, 0, 0)),
             (g("home_portcullis"), (0, 0.97, 0))]
    for i, code in enumerate(("mg", "cn", "sn", "tm", "rd")):
        x = -2.4 + 1.2 * i
        parts += [(g(code + "_base"), (x, -2.7, 0)), (g(code + "_L3"), (x, -2.7, 0.36))]
    for i, lv in enumerate((1, 2)):
        x = 3.0 + 1.2 * i
        parts += [(g("mg_base"), (x, -2.7, 0)), (g("mg_L%d" % lv), (x, -2.7, 0.36))]
    xs = (-2.6, -1.9, -1.2, -0.5, 0.2, 1.3, 2.3)
    for x, n in zip(xs, ("infantry", "scout", "soldier", "blind", "brood", "queen", "flyer")):
        parts.append((g(n), (x, 2.7, 0)))
    out = []
    for tag, eye in (("game", (0.0, -0.53, 0.85)), ("34", (-0.55, -1.0, 0.75))):
        whole = _compose(parts, "pv_scene_" + tag)
        p = os.path.join(preview_dir, "scene_%s.png" % tag)
        fl.preview([whole], p, size=(1800, 900), eye=eye, fov=30.0, zoom=0.9)
        out.append(p)
    return out
