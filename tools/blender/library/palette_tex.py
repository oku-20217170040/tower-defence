"""palette.png ve palette_snow.png uretir (32x1, sistem Python'u + PIL).

Calistir:  python tools/blender/library/palette_tex.py
Cikti:     tools/blender/out3d/palette.png, palette_snow.png
Unity: Point filter, sRGB, mip yok, wrap Clamp.
"""
import os

from PIL import Image

import palette_data as pd

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(HERE), "out3d")


def _rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def write(name, overrides):
    img = Image.new("RGBA", (len(pd.TEX_ORDER), 1))
    for i, key in enumerate(pd.TEX_ORDER):
        img.putpixel((i, 0), _rgb(overrides.get(key, pd.PALETTE[key])))
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name)
    img.save(path)
    return path


if __name__ == "__main__":
    for p in (write("palette.png", {}), write("palette_snow.png", pd.SNOW)):
        print(p, os.path.getsize(p), "bytes")
