"""v2 (gorsel yon) toplu uretim: tum FBX'ler -> tools/blender/out3d_v2/.

Blender icinden:
    exec(open(r"<repo>/tools/blender/library/build_v2.py").read())
    run(["palette", "towers", "units", "nature", "fx", "base"], preview_dir=...)
Her cagri modulleri yeniden yukler (palette_data degisince eski deger kalmasin).
"""
import importlib
import os
import sys

LIB = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else \
    r"C:\Users\serha\Unity\Unity\Tower Defence\tools\blender\library"
if LIB not in sys.path:
    sys.path.insert(0, LIB)

MODS = ["palette_data", "fl_lib", "tower_mg", "towers", "tower3d", "units", "nature",
        "fx", "scenery", "base", "base_v2", "tower_v2", "scene_check"]


def reload_all():
    for m in MODS:
        if m in sys.modules:
            del sys.modules[m]


def run(parts, preview_dir=None, save=True):
    """Sira sabit: nature, fx, base_old, units, towers, towers_v2, base, scene.
    (units/nature/fx baslangicta FL_OUT3D'yi temizler; scene icin units -> towers_v2 -> base son.)"""
    reload_all()
    import fl_lib as fl
    fl.open_library()
    fl.cleanup_out3d()
    res = {}
    if "nature" in parts:
        import nature
        res["nature"] = nature.build_3d(preview_dir=preview_dir)
    if "fx" in parts:
        import fx
        res["fx"] = fx.build_3d(preview_dir=preview_dir)
    if "base_old" in parts:
        import base
        res["base_old"] = base.build_3d(preview_dir=preview_dir)
    if "units" in parts:
        import units
        res["units"] = units.build_3d(preview_dir=preview_dir)
    if "towers" in parts:
        import tower3d
        res["towers"] = tower3d.build_all(preview_dir)
    if "towers_v2" in parts:
        import tower_v2
        res["towers_v2"] = tower_v2.build_all(preview_dir)
    if "base" in parts:
        import base_v2
        res["base"] = base_v2.build_3d(preview_dir=preview_dir)
    if "scene" in parts:
        import scene_check
        res["scene"] = scene_check.build(preview_dir)
    fl.cleanup_out3d()
    if save:
        fl.save_library()
    return res
