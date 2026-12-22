"""Palet verisi - bpy'siz (sistem Python'u da okuyabilsin: palette_tex.py).

PALETTE: sRGB hex. fl_lib bu sozlugu aynen kullanir; diger scriptler
fl.PALETTE.update(...) ile genisletebilir (ayni nesne).
TEX_ORDER: 64 hucreli palette.png'nin SIRASI. Indeks = doku hucresi.
Sirayi DEGISTIRME (Unity tarafindaki asset'ler UV'ye bagli); yeni renk
gerekiyorsa once var olan bir anahtari kullan: 64 hucrenin hepsi dolu.
"""

PALETTE = {
    # --- eski (2D sprite) renkler
    "steel_dark":  "#3e4246",
    "steel_mid":   "#6d7177",
    "steel_light": "#b3b3ad",
    "gunmetal":    "#4f5154",
    "olive":       "#8a8458",
    "olive_dark":  "#625e3d",
    "olive_light": "#b0a878",
    "brass":       "#c49a4a",
    "hazard":      "#e3b23c",
    "rubber":      "#2a2725",
    "outline":     "#2b221c",
    # --- doga (spec 4)
    "grass":       "#7e9f4e",
    "grass_dark":  "#5c7f3c",
    "grass_light": "#a3bb68",
    "dirt":        "#b0946a",
    "dirt_dark":   "#86694a",
    "stone":       "#9a958c",
    "stone_light": "#c9c2b4",
    "stone_dark":  "#6e6a63",
    "water":       "#4f93a8",
    "water_deep":  "#2f6377",
    "bark":        "#6a4b33",
    "leaf":        "#5f8f46",
    "leaf_dark":   "#41683a",
    "leaf_light":  "#93b562",
    "flower_a":    "#d9594c",
    "flower_b":    "#e5c24c",
    "snow":        "#eef0ea",
    "pit":         "#3b2f25",
    # --- dusman (units.py ile ayni degerler)
    "foe":         "#4b4f93",
    "foe_dark":    "#2f3163",
    "foe_eye":     "#ff8a3d",
    # --- gorsel yon v2 (spec 2026-12-10 2.2): yeni anahtarlar, indeks 32-47
    "foe_light":   "#7d82c9",
    "foe_glow":    "#ffc58a",
    "roof":        "#a8503d",
    "roof_dark":   "#7a3a2f",
    "timber":      "#8c6a45",
    "timber_dark": "#5e4630",
    "canvas":      "#cbbf98",
    "sandbag":     "#a6966c",
    "plaster":     "#d8cdb4",
    "cobble":      "#8a8174",
    "fire_core":   "#fff1c2",
    "fire_mid":    "#ffb03a",
    "fire_out":    "#e0582a",
    "smoke":       "#8f8a84",
    "cold_mid":    "#86cfe8",
    "banner":      "#c44536",
}
# --- Koy Yolu seti (spec 2026-12-22): 48-63, eski RESERVED yuvalari
PALETTE["skin"] = "#eab48a"
KOY = [
    ("tile", "#cc6a3f"),
    ("tile_dark", "#9c472b"),
    ("thatch", "#ddb961"),
    ("thatch_dark", "#a88040"),
    ("whitewash", "#ece0c6"),
    ("wood_light", "#b98d5b"),
    ("ant", "#a83c2c"),
    ("ant_dark", "#6a2119"),
    ("chitin", "#39415f"),
    ("chitin_light", "#6b7aa6"),
    ("hopper", "#9ac23c"),
    ("hopper_dark", "#5c7f22"),
    ("wasp", "#f2b534"),
    ("egg", "#f1e6cb"),
    ("royal", "#8b3f86"),
    ("royal_dark", "#552355"),
]
PALETTE.update(KOY)

TEX_ORDER = [
    "grass", "grass_dark", "grass_light", "dirt", "dirt_dark", "stone",
    "stone_light", "water", "water_deep", "bark", "leaf", "leaf_dark",
    "flower_a", "flower_b", "snow",                       # 0-14 (spec 4 sirasi)
    "pit", "stone_dark", "leaf_light", "outline",         # 15-18
    "steel_dark", "steel_mid", "steel_light", "gunmetal",
    "olive", "olive_dark", "olive_light", "brass", "skin", "rubber",  # 19-28 (27 eskiden hazard)
    "foe", "foe_dark", "foe_eye",                         # 29-31
    "foe_light", "foe_glow", "roof", "roof_dark", "timber", "timber_dark",
    "canvas", "sandbag", "plaster", "cobble", "fire_core", "fire_mid",
    "fire_out", "smoke", "cold_mid", "banner",            # 32-47
] + [k for k, _ in KOY]          # 48-63
assert len(TEX_ORDER) == 64 and len(set(TEX_ORDER)) == 64
assert all(k in PALETTE for k in TEX_ORDER)

# Kar temasi: yalnizca degisen anahtarlar (palette_snow.png).
SNOW = {
    "grass": "#dfe9f0", "grass_dark": "#b9c9d6", "grass_light": "#f4f8fb",
    "dirt": "#9a8d7c", "dirt_dark": "#6d6255",
    "stone": "#7d8794", "stone_light": "#a9b4c0", "stone_dark": "#586270",
    "water": "#6fa6c4", "water_deep": "#4a7fa0",
    "bark": "#5a4430",
    "leaf": "#3f7a52", "leaf_dark": "#2c5a40", "leaf_light": "#e4eef2",
    "flower_a": "#c9d6e0", "flower_b": "#dfe9f0",
    "canvas": "#d0c6a1", "sandbag": "#afa17b",
    "tile": "#dfe7ee", "tile_dark": "#a9b7c4", "thatch": "#e6ebee", "thatch_dark": "#b59a6a",
}


# Sonbahar temasi (palette_autumn.png)
AUTUMN = {
    "grass": "#b39a4c", "grass_dark": "#93803f", "grass_light": "#cbb465",
    "leaf": "#d0702c", "leaf_dark": "#a2491f", "leaf_light": "#e6a53c",
    "flower_a": "#b9572f", "flower_b": "#d9a13b", "hopper": "#c98a34", "bark": "#5d4330",
}


def index(key):
    return TEX_ORDER.index(key)
