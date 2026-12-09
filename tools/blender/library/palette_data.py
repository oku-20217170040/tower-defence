"""Palet verisi - bpy'siz (sistem Python'u da okuyabilsin: palette_tex.py).

PALETTE: sRGB hex. fl_lib bu sozlugu aynen kullanir; diger scriptler
fl.PALETTE.update(...) ile genisletebilir (ayni nesne).
TEX_ORDER: 32 hucreli palette.png'nin SIRASI. Indeks = doku hucresi.
Sirayi DEGISTIRME (Unity tarafindaki asset'ler UV'ye bagli); yeni renk
gerekiyorsa sondaki RESERVED yerine yaz.
"""

PALETTE = {
    # --- eski (2D sprite) renkler
    "steel_dark":  "#3b4148",
    "steel_mid":   "#6f7a84",
    "steel_light": "#aab4bd",
    "gunmetal":    "#4c535c",
    "olive":       "#6f8f3a",
    "olive_dark":  "#4f6a2a",
    "olive_light": "#93b455",
    "brass":       "#c9973a",
    "hazard":      "#f2c230",
    "rubber":      "#23262a",
    "outline":     "#1b1d21",
    # --- doga (spec 4)
    "grass":       "#6fae3e",
    "grass_dark":  "#4d8a31",
    "grass_light": "#98cc52",
    "dirt":        "#8f6f48",
    "dirt_dark":   "#5f472e",
    "stone":       "#8b929a",
    "stone_light": "#b7bdc3",
    "stone_dark":  "#666d76",
    "water":       "#3f8fb8",
    "water_deep":  "#2a6590",
    "bark":        "#6b4a2e",
    "leaf":        "#57a046",
    "leaf_dark":   "#3c7a3c",
    "leaf_light":  "#8acb5c",
    "flower_a":    "#e8564a",
    "flower_b":    "#f2d03b",
    "snow":        "#f1f5f9",
    "pit":         "#33291f",
    # --- dusman (units.py ile ayni degerler)
    "foe":         "#5a5fa8",
    "foe_dark":    "#3a3d75",
    "foe_eye":     "#ff8a3d",
}

TEX_ORDER = [
    "grass", "grass_dark", "grass_light", "dirt", "dirt_dark", "stone",
    "stone_light", "water", "water_deep", "bark", "leaf", "leaf_dark",
    "flower_a", "flower_b", "snow",                       # 0-14 (spec 4 sirasi)
    "pit", "stone_dark", "leaf_light", "outline",         # 15-18
    "steel_dark", "steel_mid", "steel_light", "gunmetal",
    "olive", "olive_dark", "olive_light", "brass", "hazard", "rubber",  # 19-28
    "foe", "foe_dark", "foe_eye",                         # 29-31
]
assert len(TEX_ORDER) == 32 and len(set(TEX_ORDER)) == 32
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
}


def index(key):
    return TEX_ORDER.index(key)
