"""Arayuz simgeleri (kodla cizilir, telif yok). python tools/ui/gen_icons.py
Cikti: Assets/Resources/UI/Icons/*.png (128 px, 4x ornekleme)."""
import math, os
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "UI", "Icons")
S = 512; INK = (74, 46, 26, 255); CREAM = (255, 244, 217, 255); GOLD = (255, 210, 87, 255)

def save(name, draw, width=26):
    """draw(d): govde cizer; koyu kontur otomatik eklenir."""
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); draw(ImageDraw.Draw(im))
    a = im.getchannel("A").point(lambda v: 255 if v > 127 else 0)
    fat = a.filter(ImageFilter.MaxFilter(3)).resize((128, 128)).filter(ImageFilter.MaxFilter(2 * (width // 8) + 1)).resize((S, S), Image.BICUBIC).filter(ImageFilter.GaussianBlur(5)).point(lambda v: 255 if v > 110 else 0)
    out = Image.new("RGBA", (S, S), INK); out.putalpha(fat); out.alpha_composite(im)
    out.resize((128, 128), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))

def rr(d, x0, y0, x1, y1, r, c): d.rounded_rectangle((x0, y0, x1, y1), r, fill=c)
def ell(d, x, y, r, c, ry=None): d.ellipse((x - r, y - (ry or r), x + r, y + (ry or r)), fill=c)
def star(cx, cy, r, k=0.46): return [(cx + (r if i % 2 == 0 else r * k) * math.sin(i * math.pi / 5), cy - (r if i % 2 == 0 else r * k) * math.cos(i * math.pi / 5)) for i in range(10)]

def heart(d):
    c = (226, 82, 62, 255); ell(d, 170, 190, 110, c); ell(d, 342, 190, 110, c)
    d.polygon([(74, 240), (438, 240), (256, 450)], fill=c); ell(d, 165, 165, 34, (255, 160, 140, 255))
def coin(d): ell(d, 256, 256, 200, (232, 160, 40, 255)); ell(d, 256, 246, 172, GOLD); d.polygon(star(256, 250, 105), fill=(232, 160, 40, 255))
def star_i(d): d.polygon(star(256, 276, 224, .5), fill=(240, 170, 45, 255)); d.polygon(star(256, 264, 178, .5), fill=GOLD)
def pause(d): rr(d, 110, 90, 220, 422, 40, CREAM); rr(d, 292, 90, 402, 422, 40, CREAM)
def play(d): d.polygon([(130, 80), (430, 256), (130, 432)], fill=CREAM)
def back(d): d.polygon([(90, 256), (270, 90), (270, 422)], fill=CREAM); rr(d, 250, 196, 430, 316, 30, CREAM)
def gear(d):
    for i in range(8):
        a = i * math.pi / 4; x, y = 256 + 165 * math.cos(a), 256 + 165 * math.sin(a); ell(d, x, y, 46, CREAM)
    ell(d, 256, 256, 160, CREAM); ell(d, 256, 256, 66, INK)
def lock(d):
    d.arc((146, 60, 366, 330), 180, 360, fill=CREAM, width=52); rr(d, 100, 210, 412, 440, 50, GOLD); ell(d, 256, 305, 34, INK); rr(d, 240, 310, 272, 385, 10, INK)
def hammer(d):
    d.line((150, 420, 320, 190), fill=(190, 130, 70, 255), width=64); d.polygon([(190, 110), (290, 50), (450, 190), (390, 290)], fill=(190, 200, 205, 255))
def map_i(d):
    rr(d, 60, 90, 452, 422, 40, (244, 230, 198, 255)); d.line([(110, 370), (190, 300), (170, 220), (290, 190), (380, 140)], fill=(189, 79, 51, 255), width=34, joint="curve")
    ell(d, 110, 370, 30, (111, 160, 54, 255)); ell(d, 385, 140, 38, (189, 79, 51, 255))
def seed(d):
    d.line((256, 440, 256, 220), fill=(111, 160, 54, 255), width=36); d.ellipse((70, 110, 262, 250), fill=(140, 190, 70, 255)); d.ellipse((250, 60, 450, 210), fill=(160, 210, 85, 255)); ell(d, 256, 430, 90, (150, 98, 55, 255), 50)
def sword(d):
    d.polygon([(400, 60), (452, 112), (230, 334), (178, 282)], fill=(205, 214, 218, 255)); d.line((130, 250, 262, 382), fill=GOLD, width=48); d.line((110, 402, 190, 322), fill=(150, 98, 55, 255), width=54)
def eye(d): d.polygon([(40, 256), (150, 140), (256, 110), (362, 140), (472, 256), (362, 372), (256, 402), (150, 372)], fill=CREAM); ell(d, 256, 256, 95, (79, 134, 160, 255)); ell(d, 256, 256, 45, INK)

os.makedirs(OUT, exist_ok=True)
for n, f in dict(heart=heart, coin=coin, star=star_i, pause=pause, play=play, back=back, gear=gear, lock=lock, hammer=hammer, map=map_i, seed=seed, sword=sword, eye=eye).items(): save(n, f)
print("IKON OK")
