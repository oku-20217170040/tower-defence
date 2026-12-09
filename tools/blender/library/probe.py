"""AxisProbe: Blender -> Unity eksen donusumunu OLCMEK icin test modeli.

Blender'da (kimlik rotasyon, origin dunya orijini):
  - direk  : +Z yonunde, 1,0 uzun        (stone)   -> yukari
  - ok     : direk ucunda, -Y yonune    (hazard)   -> burun/namlu yonu
  - tirnak : +X tarafinda kucuk kup     (flower_a) -> sag/sol (yansima) testi
Beklenen Unity sonucu (spec 5, postprocessor sonrasi kimlik rotasyonda):
  direk -Z (gokyuzu), ok -Y, tirnak +X.
Kontursuz, tek malzeme, palet UV'li.
"""
import math

import fl_lib as fl


def build_3d():
    c = fl.fresh_collection("TS_axisprobe")
    fl.box(c, "pad", (0.5, 0.5, 0.04), (0, 0, 0.02), "stone_light", bevel=0.0)
    fl.cyl(c, "post", 0.06, 1.0, (0, 0, 0.52), "stone", verts=6)
    fl.box(c, "shaft", (0.08, 0.55, 0.08), (0, -0.30, 1.0), "hazard", bevel=0.0)
    fl.cyl(c, "head", 0.10, 0.25, (0, -0.725, 1.0), "hazard", verts=4,
           radius2=0.0, rot=fl.along_y())
    fl.box(c, "nub", (0.14, 0.14, 0.14), (0.22, 0.0, 0.5), "flower_a", bevel=0.0)
    return fl.export_fbx(c.objects, "AxisProbe", "probe", outline=0.0,
                         sharp_angle=45.0, max_tris=200, tag="AxisProbe")
