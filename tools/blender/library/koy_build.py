"""Koy Yolu setini bassiz uretir:
  blender -b --python tools/blender/library/koy_build.py -- [units towers base nature fx] [--preview DIR] [--save]
Cikti: tools/blender/out3d_v3/<grup>/<ad>.fbx ; --save: koy_yolu.blend (kalici kaynak)."""
import os
import sys

LIB = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, LIB)
os.environ.setdefault("FL_OUT3D", os.path.join(os.path.dirname(LIB), "out3d_v3"))
os.environ.setdefault("FL_BLEND", os.path.join(LIB, "koy_yolu.blend"))
import fl_lib as fl

a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
pv = a[a.index("--preview") + 1] if "--preview" in a else None
parts = [p for p in ("units", "towers", "base", "nature", "fx") if p in a] or ["units", "towers", "base", "nature", "fx"]
fl.open_library()
fl.cleanup_out3d()
for p in parts:
    mod = __import__({"units": "koy_birimler", "towers": "koy_kuleler", "base": "koy_us", "nature": "koy_doga", "fx": "koy_fx"}[p])
    r = mod.build()
    if pv:
        if hasattr(mod, "preview"):
            mod.preview(r, pv)
        else:
            fl.preview(r, os.path.join(pv, p + ".png"), spacing=1.05, size=(1800, 620), eye=(0.25, -1, 0.95), zoom=1.7)
    if p != parts[-1] or "--save" in a:
        fl.cleanup_out3d()
if "--save" in a:
    fl.save_library()
print("KOY OK", parts)
