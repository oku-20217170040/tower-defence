"""palette.png ve palette_snow.png uretir (64x1, sistem Python'u + PIL) ve
spec 2026-12-10 2.4 kontrol kurallarini dener (ihlalde hata).

Calistir:  python tools/blender/library/palette_tex.py
Cikti:     tools/blender/out3d_v2/palette.png, palette_snow.png  (+ ayni dosyalar out3d/ altina)
Unity: Point filter, sRGB, mip yok, wrap Clamp. u = (i + 0.5) / 64.
"""
import colorsys
import os

from PIL import Image

import palette_data as pd

HERE = os.path.dirname(os.path.abspath(__file__))
BLENDER = os.path.dirname(HERE)
OUTS = [os.path.join(BLENDER, "out3d_v2"), os.path.join(BLENDER, "out3d")]


def _rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def lstar(hexv):
    def lin(c):
        c /= 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    r, g, b = (lin(v) for v in _rgb(hexv)[:3])
    y = 0.2126 * r + 0.7152 * g + 0.0722 * b
    return 116 * (y ** (1 / 3)) - 16 if y > 0.008856 else 903.3 * y


def hsv(hexv):
    r, g, b = (v / 255.0 for v in _rgb(hexv)[:3])
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    return h * 360, s * 100, v * 100


def check(p=pd.PALETTE):
    L = lambda k: lstar(p[k])
    errs = []
    if hsv(p["grass"])[1] > 55:
        errs.append("grass S > 55")
    dh = abs(hsv(p["grass"])[0] - hsv(p["olive"])[0])
    dh = min(dh, 360 - dh)
    if not (dh >= 25 or abs(L("grass") - L("olive")) >= 15):
        errs.append("grass/olive ton %.1f dL %.1f" % (dh, L("grass") - L("olive")))
    if L("dirt") - L("foe") < 15:
        errs.append("dirt-foe L* %.1f" % (L("dirt") - L("foe")))
    if L("grass") - L("foe") < 15:
        errs.append("grass-foe L* %.1f" % (L("grass") - L("foe")))
    ground = ["grass", "grass_dark", "grass_light", "dirt", "dirt_dark", "stone",
              "stone_light", "stone_dark", "water", "water_deep", "bark", "leaf",
              "leaf_dark", "leaf_light", "flower_a", "flower_b", "pit"]
    top = L("fire_core")
    for k in pd.TEX_ORDER:
        if k.startswith("RESERVED") or k == "fire_core":
            continue
        if L(k) >= top and k != "snow":
            errs.append("%s L* %.1f >= fire_core %.1f" % (k, L(k), top))
    for k in ground:
        if L(k) > 80:
            errs.append("%s L* %.1f > 80" % (k, L(k)))
    return errs


def write(name, overrides):
    img = Image.new("RGBA", (len(pd.TEX_ORDER), 1))
    for i, key in enumerate(pd.TEX_ORDER):
        img.putpixel((i, 0), _rgb(overrides.get(key, pd.PALETTE[key])))
    paths = []
    for out in OUTS:
        os.makedirs(out, exist_ok=True)
        path = os.path.join(out, name)
        img.save(path)
        paths.append(path)
    return paths


if __name__ == "__main__":
    errs = check()
    for k in ("grass", "dirt", "foe", "olive", "fire_core", "flower_b", "stone_light", "snow"):
        print("%-12s L*=%5.1f HSV=%s" % (k, lstar(pd.PALETTE[k]), tuple(round(v) for v in hsv(pd.PALETTE[k]))))
    if errs:
        raise SystemExit("PALET KONTROL HATASI: " + "; ".join(errs))
    print("palet kontrolleri OK")
    for n, o in (("palette.png", {}), ("palette_snow.png", pd.SNOW)):
        for p in write(n, o):
            print(p, os.path.getsize(p), "bytes")
