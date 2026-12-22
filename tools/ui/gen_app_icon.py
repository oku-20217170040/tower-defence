"""Uygulama ikonu: oyunun kendi menu goruntusu + kule + karinca. python tools/ui/gen_app_icon.py"""
import os
from PIL import Image, ImageDraw, ImageFilter
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets")
I = os.path.join(R, "Resources", "UI", "Icons"); S = 1024
im = Image.new("RGBA", (S, S), (134, 171, 82, 255)); d = ImageDraw.Draw(im)
pts = [(720, -60), (640, 180), (330, 400), (420, 700), (760, 860), (800, 1100)]
def curve(p, n=60):
    out = []
    for i in range(len(p) - 1):
        a, b, c, e = p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, len(p) - 1)]
        for k in range(n):
            t = k / n
            out.append(tuple(.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + e[j]) * t ** 3) for j in (0, 1)))
    return out
c = curve(pts)
for w, col, off in ((330, (143, 107, 69), 0), (296, (204, 166, 112), 0), (44, (173, 135, 89), -80), (44, (173, 135, 89), 80)):
    for x, y in c: d.ellipse((x + off - w / 2, y - w / 2, x + off + w / 2, y + w / 2), fill=col)
def put(name, x, y, size):
    a = Image.open(os.path.join(I, name + ".png")).convert("RGBA"); a = a.crop(a.getbbox())
    k = size / max(a.size); a = a.resize((int(a.width * k), int(a.height * k)), Image.LANCZOS)
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0)); sh.paste((40, 30, 10, 110), (x + 24, y + 28), a.getchannel("A"))
    im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(14))); im.alpha_composite(a, (x, y))
put("enemy_infantry", 500, 90, 430); put("tower_ambush", 130, 400, 560)
out = os.path.join(R, "Frontline", "Art3D", "Textures", "app_icon.png")
im.convert("RGB").resize((512, 512), Image.LANCZOS).save(out); print("IKON", os.path.normpath(out))
