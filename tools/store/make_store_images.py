"""Magaza gorselleri: oyundan cekilen ham karelerden (Temp/magaza) Play Store boyutlarina.

Kullanim: python tools/store/make_store_images.py   (once Unity Play'de FrontlineStoreShots.Run())
Cikti: docs/yayin/gorseller/  ikon 512, tanitim gorseli 1024x500, telefon kareleri 1080x1920.
"""
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RAW, OUT = os.path.join(ROOT, "Temp", "magaza"), os.path.join(ROOT, "docs", "yayin", "gorseller")
FONT = os.path.join(ROOT, "Assets", "Resources", "UI", "Oswald-Bold.ttf")
WOOD, WOOD_D, CREAM, BRICK = (102, 63, 35), (62, 36, 20), (244, 231, 201), (178, 73, 43)

CAPTIONS = [
    ("1_savunma", "KÖYÜN SON NÖBETİ SENDE"),
    ("2_nehir", "KÖPRÜLERİ TUT, SELE DİKKAT"),
    ("3_heyelan", "SÜRÜ BAŞKA YOLDAN GELEBİLİR"),
    ("4_guz", "40 BÖLÜM, 5 BÖLGE"),
    ("5_kar", "KARDA, FIRTINADA, SİSTE"),
    ("6_dev", "DEV BÖCEKLERİ DEVİR"),
    ("7_harita", "PATİKA BOYUNCA İLERLE"),
]


def font(size):
    return ImageFont.truetype(FONT, size)


def fit(text, width, size):
    while size > 20 and font(size).getlength(text) > width:
        size -= 2
    return font(size)


def phone(name, caption, index):
    src = Image.open(os.path.join(RAW, name + ".png")).convert("RGB")
    band = 250
    page = Image.new("RGB", (1080, 1920), WOOD)
    # Oyun karesi: orantili kucultulur, altta cerceve icinde durur.
    h = 1920 - band - 40
    w = min(1000, round(src.width * h / src.height))
    shot = src.resize((w, round(src.height * w / src.width)), Image.LANCZOS).crop((0, 0, w, h))
    d = ImageDraw.Draw(page)
    for y in range(0, 1920, 192):                         # ahsap levha dikisleri
        d.line([(0, y), (1080, y)], fill=WOOD_D, width=5)
    x = (1080 - w) // 2
    d.rounded_rectangle([x - 14, band - 14, x + w + 14, band + h + 14], 26, fill=WOOD_D)
    page.paste(shot, (x, band))
    f = fit(caption, 960, 92)
    box = d.textbbox((540, band // 2 - 6), caption, font=f, anchor="mm")
    d.rounded_rectangle([box[0] - 40, box[1] - 26, box[2] + 40, box[3] + 26], 22, fill=BRICK, outline=WOOD_D, width=7)
    d.text((540, band // 2 - 6), caption, font=f, fill=CREAM, anchor="mm")
    page.save(os.path.join(OUT, "telefon_%d.png" % index))


def feature():
    bg = Image.open(os.path.join(RAW, "tanitim.png")).convert("RGB").resize((1024, 500), Image.LANCZOS)
    shade = Image.new("L", (1024, 500), 0)
    ImageDraw.Draw(shade).ellipse([170, 90, 854, 410], fill=150)
    bg = Image.composite(Image.new("RGB", bg.size, (28, 30, 16)), bg, shade.filter(ImageFilter.GaussianBlur(70)))
    d = ImageDraw.Draw(bg)
    f = font(128)
    d.text((512, 226), "PATİKA NÖBETİ", font=f, fill=CREAM, anchor="mm", stroke_width=9, stroke_fill=WOOD_D)
    s = font(38)
    t = "ESKİ KÖY YOLUNDA KULE SAVUNMASI"
    b = d.textbbox((512, 338), t, font=s, anchor="mm")
    d.rounded_rectangle([b[0] - 26, b[1] - 13, b[2] + 26, b[3] + 13], 12, fill=BRICK, outline=WOOD_D, width=5)
    d.text((512, 338), t, font=s, fill=CREAM, anchor="mm")
    bg.save(os.path.join(OUT, "tanitim_1024x500.png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    Image.open(os.path.join(ROOT, "Assets/Frontline/Art3D/Textures/app_icon.png")).convert("RGBA").resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, "ikon_512.png"))
    for i, (n, c) in enumerate(CAPTIONS, 1):
        if os.path.exists(os.path.join(RAW, n + ".png")):
            phone(n, c, i)
    if os.path.exists(os.path.join(RAW, "tanitim.png")):
        feature()
    for f in sorted(os.listdir(OUT)):
        print(f, Image.open(os.path.join(OUT, f)).size)
