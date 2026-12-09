# Frontline Asset Kütüphanesi

Blender'da üretilen her asset burada kalıcı olarak yaşar. **Yeni bir asset
işine başlamadan önce bu dosyayı oku; listede olan bir şeyi sıfırdan
yeniden modelleme, ana dosyayı açıp üzerinden devam et.**

## Dosyalar

| Dosya | Ne |
|---|---|
| `frontline_assets.blend` | Ana dosya. Bütün asset'ler, her parça ayrı koleksiyonda. |
| `fl_lib.py` | Ortak altyapı: palet, toon malzeme, ışık, kamera, kontur, render. |
| `tower_mg.py` | Makineli Tüfek kulesi. |
| `towers.py` | Topçu, Keskin Nişancı, Zaman Bozulması, Radar kuleleri. |
| `scenery.py` | Ağaç, kaya, krater, dağ. |
| `fx.py` | Mermi, namlu çakması, isabet, toz patlaması. |
| `base.py` | Üs: 2.5D, tek kapılı kale + halka yol (iki katman, eğik kamera). |
| `ui.py` | Düğme, ikonlar, menzil halkası, hedef işareti, yıldız. Sistem Python'u + PIL. |
| `units.py` | Yedi düşman birliği. |
| `tiles.py` | Zemin döşemeleri. Blender değil, sistem Python'u + PIL ile çalışır. |

`.blend` dosyası bilinçli olarak `Assets/` dışında: Unity içerideki
`.blend` dosyalarını model olarak içe aktarmaya çalışır ve editörü yavaşlatır.

## Nasıl çalıştırılır (Blender içinden)

```python
import sys; sys.path.insert(0, r"<repo>/tools/blender/library")
import fl_lib, tower_mg, towers, scenery, fx
fl_lib.open_library()     # ana dosyayı açar (yoksa kurar)
tower_mg.build_all()      # koleksiyonları yeniden kurar + render alır
towers.build("cn")        # tek kule; towers.build_all() dördünü de üretir
scenery.build_all(); fx.build_all()
fl_lib.save_library()     # ana dosyayı diske yazar - HER SEFERİNDE çağır
```

Üretici scriptler tekrar çalıştırılabilir: aynı koleksiyonu boşaltıp
yeniden kurarlar, başka asset'lere dokunmazlar.

## Stil kuralları

- Tam tepeden ortografik render, 512 px, şeffaf zemin.
- 4 bantlı toon boyama, ışık resmin sol üstünden; düşen gölge render'da
  kapalı (Unity'de `SpriteShadow` çizer).
- Koyu kontur: Freestyle, 5 px.
- Renkler yalnızca `fl_lib.PALETTE` içinden.
- Kaide ve taret ayrı sprite, aynı kadraj (tuval 1,4 birim; 1 birim = 1 hücre).
- Namlu yerel -Y'ye (resimde aşağı) bakar; dönme ekseni resmin merkezi.
- Düşman rengi mor-lacivert + turuncu göz (`foe*`); oyuncunun kuleleriyle karışmaz.
- Yeni PNG'nin Unity içe aktarma ayarı: Sprite, Single, 512 PPU. Eski bir
  `.meta` farklıysa (ör. 100 PPU) birlik oyunda yanlış boyutta çıkar.

## Envanter

| Asset | Koleksiyonlar | Çıktı | Script |
|---|---|---|---|
| Makineli Tüfek | `TW_mg_base`, `TW_mg_L{1,2,3}_turret` | `Art/TowerSet/mg_*.png` | `tower_mg.py` |
| Topçu | `TW_cn_base`, `TW_cn_L{1,2,3}_turret` | `Art/TowerSet/cn_*.png` | `towers.py` |
| Keskin Nişancı | `TW_sn_base`, `TW_sn_L{1,2,3}_turret` | `Art/TowerSet/sn_*.png` | `towers.py` |
| Zaman Bozulması | `TW_tm_base`, `TW_tm_L{1,2,3}_turret` | `Art/TowerSet/tm_*.png` | `towers.py` |
| Radar | `TW_rd_base`, `TW_rd_L{1,2,3}_turret` | `Art/TowerSet/rd_*.png` | `towers.py` |
| Ağaç (küçük, büyük) | `EN_tree`, `EN_tree_large` | `Sprites/Frontline/scenery_tree*.png` | `scenery.py` |
| Kaya (küçük, büyük) | `EN_rock`, `EN_rock_large` | `Sprites/Frontline/scenery_rock*.png` | `scenery.py` |
| Krater | `EN_crater` | `Sprites/Frontline/scenery_crater.png` | `scenery.py` |
| Dağ | `EN_mountain` | `Sprites/Frontline/scenery_mountain.png` | `scenery.py` |
| Mermiler | `FX_fx_battery_bullet`, `FX_fx_ambush_bullet` | `Sprites/Frontline/fx_*_bullet.png` | `fx.py` |
| Namlu çakmaları | `FX_fx_{battery,ambush,beam}_muzzle` | `Sprites/Frontline/fx_*_muzzle.png` | `fx.py` |
| İsabet patlamaları | `FX_fx_{battery,ambush,beam}_impact` | `Sprites/Frontline/fx_*_impact.png` | `fx.py` |
| Toz patlaması | `FX_fx_scenery_burst` | `Sprites/Frontline/fx_scenery_burst.png` | `fx.py` |
| Birlikler (7 tür) | `UN_infantry`, `UN_scout`, `UN_soldier`, `UN_blind`, `UN_brood`, `UN_queen`, `UN_flyer` | `Sprites/Frontline/u_*.png` | `units.py` |
| Üs (yapı + zemin) | `BS_home`, `BS_home_ground` | `Sprites/Frontline/home_base.png`, `home_base_ground.png` | `base.py` |
| Arayüz ve işaretler | (Blender'da değil) | `Resources/UI/*.png`, `Sprites/Frontline/fx_range_ring.png`, `fx_focus_marker.png`, `fx_star.png` | `ui.py` |
| Zemin döşemeleri | (Blender'da değil) | `Sprites/Frontline/tile_*.png` | `tiles.py` |

Çıktı yolları `Assets/Frontline/` (kuleler) ve `Assets/` (diğerleri) altındadır.
Kod adları eski: `battery` = Topçu, `ambush` = Makineli Tüfek, `beam` = Keskin Nişancı.

Eski stilde kalan görsel yok. Üssün ölçüleri koda bağlıdır: `base.py`
değişirse `Assets/Frontline/Core/Base/BaseGateGeometry.cs` de değişmeli.

## Yeni asset eklerken

1. `fl_lib` yardımcılarını kullanan bir üretici script yaz (`tower_mg.py` örnek).
2. Çalıştır, render'ı gözle kontrol et.
3. `fl_lib.save_library()` çağır.
4. Yukarıdaki envanter tablosuna satır ekle.
