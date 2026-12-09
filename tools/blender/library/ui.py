"""Arayuz ve isaret gorselleri: dugme, ikonlar, menzil halkasi, hedef
isareti, yildiz rozeti.

Blender DEGIL, sistem Python'u ile calisir (PIL gerekir):
    python tools/blender/library/ui.py

Neden Blender degil: bunlar duz 2B isaretlerdir (isik, hacim yok). Ama
PALET ve kontur kalinligi kulelerle aynidir (fl_lib.PALETTE ile ayni hex
degerleri) - arayuz oyunun geri kalanindan ayri durmamali.

Cikti:
  Assets/Resources/UI/gold_button.png, icon_pause.png, icon_settings.png
      (+ Assets/Frontline/Art/UI altina kopya; dosya adi tarihsel, dugme
       artik altin degil kulelerin celik/zeytin dilinde)
  Assets/Sprites/Frontline/fx_range_ring.png, fx_focus_marker.png, fx_star.png
"""
import math
import os

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
OUT_UI = [os.path.join(REPO, "Assets", "Resources", "UI"),
          os.path.join(REPO, "Assets", "Frontline", "Art", "UI")]
OUT_SPRITES = os.path.join(REPO, "Assets", "Sprites", "Frontline")

SS = 4   # ust ornekleme: buyuk ciz, kucult (yumusak kenar)

OUTLINE = "#1b1d21"
STEEL_DARK = "#3b4148"
STEEL_MID = "#6f7a84"
STEEL_LIGHT = "#aab4bd"
OLIVE = "#6f8f3a"
OLIVE_DARK = "#4f6a2a"
OLIVE_LIGHT = "#93b455"
HAZARD = "#f2c230"
HAZARD_DARK = "#c9973a"
WHITE = "#f3f6f8"


def rgba(hex_color, alpha=255):
    h = hex_color.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (alpha,)


def octagon(cx, cy, r, cut=0.30):
    """Koseleri kesik kare: kulelerin sekizgen kaidesiyle ayni dil."""
    k = r * cut
    return [(cx - r + k, cy - r), (cx + r - k, cy - r), (cx + r, cy - r + k), (cx + r, cy + r - k),
            (cx + r - k, cy + r), (cx - r + k, cy + r), (cx - r, cy + r - k), (cx - r, cy - r + k)]


def canvas(size):
    im = Image.new("RGBA", (size * SS, size * SS), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def finish(im, size, name, folders):
    out = im.resize((size, size), Image.LANCZOS)
    for folder in folders:
        os.makedirs(folder, exist_ok=True)
        out.save(os.path.join(folder, name))
    print(name)


def button():
    size = 256
    im, d = canvas(size)
    big = size * SS
    c = big / 2
    d.polygon(octagon(c, c, c * 0.96), fill=rgba(OUTLINE))
    d.polygon(octagon(c, c, c * 0.88), fill=rgba(STEEL_DARK))
    d.polygon(octagon(c, c, c * 0.74), fill=rgba(OUTLINE))

    # Yuz: uc yatay bant (acik / orta / koyu = toon isigi), SEKIZGENE kirpilir.
    bands = Image.new("RGBA", (big, big), rgba(OLIVE))
    bd = ImageDraw.Draw(bands)
    bd.rectangle((0, 0, big, c * 0.82), fill=rgba(OLIVE_LIGHT))
    bd.rectangle((0, c * 1.28, big, big), fill=rgba(OLIVE_DARK))
    mask = Image.new("L", (big, big), 0)
    ImageDraw.Draw(mask).polygon(octagon(c, c, c * 0.69), fill=255)
    im.paste(bands, (0, 0), mask)
    d = ImageDraw.Draw(im)

    # Dort civata, cercevenin ustunde.
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = c + sx * c * 0.60, c + sy * c * 0.60
            r = c * 0.06
            d.ellipse((x - r * 1.5, y - r * 1.5, x + r * 1.5, y + r * 1.5), fill=rgba(OUTLINE))
            d.ellipse((x - r, y - r, x + r, y + r), fill=rgba(STEEL_LIGHT))
    finish(im, size, "gold_button.png", OUT_UI)


def _glyph_bar(d, box, fill=WHITE):
    x0, y0, x1, y1 = box
    o = 5 * SS
    d.rounded_rectangle((x0 - o, y0 - o, x1 + o, y1 + o), radius=8 * SS, fill=rgba(OUTLINE))
    d.rounded_rectangle(box, radius=5 * SS, fill=rgba(fill))


def icon_pause():
    size = 256
    im, d = canvas(size)
    s = size * SS
    for x in (0.34, 0.66):
        _glyph_bar(d, (s * (x - 0.085), s * 0.27, s * (x + 0.085), s * 0.73))
    finish(im, size, "icon_pause.png", OUT_UI)


def icon_settings():
    size = 256
    im, d = canvas(size)
    s = size * SS
    c = s / 2

    def gear(radius, tooth, color):
        pts = []
        teeth = 8
        for i in range(teeth * 4):
            a = 2 * math.pi * i / (teeth * 4) - math.pi / teeth / 2
            r = radius + (tooth if (i % 4) in (0, 1) else 0)
            pts.append((c + math.cos(a) * r, c + math.sin(a) * r))
        d.polygon(pts, fill=rgba(color))

    gear(s * 0.275, s * 0.085, OUTLINE)
    gear(s * 0.255, s * 0.075, WHITE)
    r = s * 0.125
    d.ellipse((c - r, c - r, c + r, c + r), fill=rgba(OUTLINE))
    r = s * 0.095
    d.ellipse((c - r, c - r, c + r, c + r), fill=rgba(OLIVE))
    finish(im, size, "icon_settings.png", OUT_UI)


def range_ring():
    """Menzil halkasi: soluk dolgu + net kenar. RangeRingView renklendirir."""
    size = 512
    im, d = canvas(size)
    s = size * SS
    m = s * 0.012
    d.ellipse((m, m, s - m, s - m), fill=rgba(WHITE, 34))
    w = int(s * 0.012)
    d.ellipse((m, m, s - m, s - m), outline=rgba(WHITE, 215), width=w)
    # Kesik ic cizgi: "burasi bir olcum" hissi.
    r = s * 0.455
    for i in range(48):
        if i % 2:
            continue
        a0, a1 = 360.0 * i / 48, 360.0 * (i + 1) / 48
        d.arc((s / 2 - r, s / 2 - r, s / 2 + r, s / 2 + r), a0, a1, fill=rgba(WHITE, 120),
              width=max(1, w // 2))
    finish(im, size, "fx_range_ring.png", [OUT_SPRITES])


def focus_marker():
    """Hedef kilidi: dort kose ayraci + ortada arti. Uyari sarisi."""
    size = 128
    im, d = canvas(size)
    s = size * SS

    def bracket(color, pad, thick):
        a, b, ln = s * pad, s * (1 - pad), s * 0.27
        for (x, y, dx, dy) in ((a, a, 1, 1), (b, a, -1, 1), (a, b, 1, -1), (b, b, -1, -1)):
            d.line([(x + dx * ln, y), (x, y), (x, y + dy * ln)], fill=rgba(color), width=int(s * thick),
                   joint="curve")

    bracket(OUTLINE, 0.10, 0.115)
    bracket(HAZARD, 0.10, 0.060)
    c, ln = s / 2, s * 0.12
    for color, thick in ((OUTLINE, 0.105), (HAZARD, 0.050)):
        d.line([(c - ln, c), (c + ln, c)], fill=rgba(color), width=int(s * thick))
        d.line([(c, c - ln), (c, c + ln)], fill=rgba(color), width=int(s * thick))
    finish(im, size, "fx_focus_marker.png", [OUT_SPRITES])


def star():
    """Seviye yildizi: kulelerin uyari sarisi, koyu kontur."""
    size = 128
    im, d = canvas(size)
    s = size * SS
    c = s / 2

    def points(r_out, r_in):
        pts = []
        for i in range(10):
            a = -math.pi / 2 + math.pi * i / 5
            r = r_out if i % 2 == 0 else r_in
            pts.append((c + math.cos(a) * r, c * 1.04 + math.sin(a) * r))
        return pts

    d.polygon(points(s * 0.48, s * 0.235), fill=rgba(OUTLINE))
    d.polygon(points(s * 0.385, s * 0.165), fill=rgba(HAZARD))
    # Ust-sol yarida acik ton: tek isik yonu (sol ust), kulelerle ayni.
    hi = points(s * 0.385, s * 0.165)
    d.polygon([hi[0], hi[9], hi[8], (c, c * 1.04)], fill=rgba("#ffe27a"))
    d.polygon([hi[5], hi[4], hi[3], (c, c * 1.04)], fill=rgba(HAZARD_DARK))
    finish(im, size, "fx_star.png", [OUT_SPRITES])


if __name__ == "__main__":
    button()
    icon_pause()
    icon_settings()
    range_ring()
    focus_marker()
    star()
