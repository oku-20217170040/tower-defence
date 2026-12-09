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
| `towers.py` | Topçu, Keskin Nişancı, Zaman Bozulması, Radar kuleleri. `build_3d(kod)`. |
| `tower3d.py` | Kule 3D ortak hattı (lean mod, Mount/Muzzle, önizleme). `tower3d.build_all(preview_dir)` 5 kuleyi üretir. |
| `scenery.py` | Ağaç, kaya, krater, dağ (2.5D sprite). `build_3d()` → `nature.py`. |
| `nature.py` | **3D** doğa: 3 ağaç, 3 kaya, 3 çalı, 3 çiçek, 2 çimen, 3 dağ, 2 uçurum, 2 krater (FBX). |
| `probe.py` | `AxisProbe`: Blender→Unity eksen testi modeli (FBX). |
| `palette_data.py` | Palet + `TEX_ORDER` (32 hücre). bpy'siz; tek kaynak. |
| `palette_tex.py` | Sistem Python'u + PIL: `out3d/palette.png`, `palette_snow.png`. |
| `fx.py` | Mermi, namlu çakması, isabet, toz patlaması (2D). `build_3d()` → 10 efekt FBX (3D). |
| `base.py` | Üs: 2.5D, tek kapılı kale + halka yol (iki katman, eğik kamera). |
| `ui.py` | Düğme, ikonlar, menzil halkası, hedef işareti, yıldız. Sistem Python'u + PIL. |
| `units.py` | Yedi düşman birliği (2D sprite + `build_3d()` FBX, UV1 yürüyüş şeması dosya başında). |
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

| Asset | Koleksiyonlar | Çıktı | Script | 3D çıktı |
|---|---|---|---|---|
| Makineli Tüfek | `TW_mg_base`, `TW_mg_L{1,2,3}_turret` | `Art/TowerSet/mg_*.png` | `tower_mg.py` | `out3d/towers/mg_base.fbx` (+`Mount`), `mg_L{1,2,3}.fbx` (`Muzzle`) |
| Topçu | `TW_cn_base`, `TW_cn_L{1,2,3}_turret` | `Art/TowerSet/cn_*.png` | `towers.py` | `out3d/towers/cn_base.fbx` (+`Mount`), `cn_L{1,2,3}.fbx` (`Muzzle`) |
| Keskin Nişancı | `TW_sn_base`, `TW_sn_L{1,2,3}_turret` | `Art/TowerSet/sn_*.png` | `towers.py` | `out3d/towers/sn_base.fbx` (+`Mount`), `sn_L{1,2,3}.fbx` (`Muzzle`) |
| Zaman Bozulması | `TW_tm_base`, `TW_tm_L{1,2,3}_turret` | `Art/TowerSet/tm_*.png` | `towers.py` | `out3d/towers/tm_base.fbx` (+`Mount`), `tm_L{1,2,3}.fbx` (namlusuz, Muzzle yok) |
| Radar | `TW_rd_base`, `TW_rd_L{1,2,3}_turret` | `Art/TowerSet/rd_*.png` | `towers.py` | `out3d/towers/rd_base.fbx` (+`Mount`), `rd_L{1,2,3}.fbx` (namlusuz, Muzzle yok) |
| Ağaç (küçük, büyük) | `EN_tree`, `EN_tree_large` | `Sprites/Frontline/scenery_tree*.png` | `scenery.py` | `out3d/trees/tree_{small,large,pine}.fbx` (`nature.py`) |
| Kaya (küçük, büyük) | `EN_rock`, `EN_rock_large` | `Sprites/Frontline/scenery_rock*.png` | `scenery.py` | `out3d/rocks/rock_{small,large,flat}.fbx` (`nature.py`; ayrıca `bushes/`, `flowers/`, `grass/`) |
| Krater | `EN_crater` | `Sprites/Frontline/scenery_crater.png` | `scenery.py` | `out3d/craters/crater_{a,b}.fbx` (`nature.py`) |
| Dağ | `EN_mountain` | `Sprites/Frontline/scenery_mountain.png` | `scenery.py` | `out3d/mountains/mountain_{a,b,c}.fbx`, `out3d/cliffs/cliff_{a,b}.fbx` (`nature.py`) |
| Mermiler | `FX_fx_battery_bullet`, `FX_fx_ambush_bullet` | `Sprites/Frontline/fx_*_bullet.png` | `fx.py` | `out3d/fx/cannon_shell.fbx`, `mg_tracer.fbx`, `sniper_tracer.fbx` |
| Namlu çakmaları | `FX_fx_{battery,ambush,beam}_muzzle` | `Sprites/Frontline/fx_*_muzzle.png` | `fx.py` | `out3d/fx/muzzle_flash.fbx` |
| İsabet patlamaları | `FX_fx_{battery,ambush,beam}_impact` | `Sprites/Frontline/fx_*_impact.png` | `fx.py` | `out3d/fx/impact_burst.fbx` |
| Toz patlaması | `FX_fx_scenery_burst` | `Sprites/Frontline/fx_scenery_burst.png` | `fx.py` | `out3d/fx/dust_cloud.fbx` |
| Birlikler (7 tür) | `UN_infantry`, `UN_scout`, `UN_soldier`, `UN_blind`, `UN_brood`, `UN_queen`, `UN_flyer` | `Sprites/Frontline/u_*.png` | `units.py` | `out3d/units/{infantry,scout,soldier,blind,brood,queen,flyer}.fbx` (`U3_*`, UV1 yürüyüş) |
| Üs (yapı + zemin) | `BS_home`, `BS_home_ground` | `Sprites/Frontline/home_base.png`, `home_base_ground.png` | `base.py` | `out3d/base/home_castle.fbx` (+`Door`), `home_gate_leaf.fbx` (menteşe origin), `home_ground.fbx` |
| Arayüz ve işaretler | (Blender'da değil) | `Resources/UI/*.png`, `Sprites/Frontline/fx_range_ring.png`, `fx_focus_marker.png`, `fx_star.png` | `ui.py` | — |
| Zemin döşemeleri | (Blender'da değil) | `Sprites/Frontline/tile_*.png` | `tiles.py` | — (arazi shader'ı) |
| Efekt (yalnız 3D) | `F3_*` | — | `fx.py` | `out3d/fx/crater_flame.fbx`, `range_ring.fbx`, `slow_dome.fbx`, `radar_wave.fbx` |
| Eksen sondası | `TS_axisprobe` | — | `probe.py` | `out3d/probe/AxisProbe.fbx` |

Çıktı yolları `Assets/Frontline/` (kuleler) ve `Assets/` (diğerleri) altındadır.
Kod adları eski: `battery` = Topçu, `ambush` = Makineli Tüfek, `beam` = Keskin Nişancı.

Eski stilde kalan görsel yok. Üssün ölçüleri koda bağlıdır: `base.py`
değişirse `Assets/Frontline/Core/Base/BaseGateGeometry.cs` de değişmeli.

## Yeni asset eklerken

1. `fl_lib` yardımcılarını kullanan bir üretici script yaz (`tower_mg.py` örnek).
2. Çalıştır, render'ı gözle kontrol et.
3. `fl_lib.save_library()` çağır.
4. Yukarıdaki envanter tablosuna satır ekle.

## 3D boru hattı (spec 2026-12-09-3d-dunya-tasarimi.md)

```python
fl_lib.open_library(); import nature, probe
nature.build_3d(preview_dir=r"<klasor>")   # FBX + 3/4 perspektif onizleme
probe.build_3d()
fl_lib.cleanup_out3d(); fl_lib.save_library()
```
`python palette_tex.py` → `tools/blender/out3d/palette.png` (+ `_snow`). FBX'ler
`tools/blender/out3d/<grup>/` altına (Assets/ DIŞI) yazılır. `fl_lib.export_fbx`
modifier'ları uygular, tek mesh'e toplar, ters gövde kontur kabuğu ekler
(`Col` alfa 0 = kabuk), UV0'ı palet hücresine yazar, tek malzeme (`FL_palette`),
`assert_budget` ile üçgen/yükseklik tavanını zorlar. Palet sırası
`palette_data.TEX_ORDER` DEĞİŞTİRİLMEZ. Önizleme malzemesi arka yüz kesmeyi
(backface culling) AÇIK kullanır; Unity shader'ı da kabuk için `Cull Back`
olmalı (kabuk yüzleri ters).

### Kule ve üs 3D (tower3d.py, base.py)
```python
import tower3d, base
tower3d.build_all(preview_dir=r"<klasor>")   # 5 kule: kaide(+Mount) + L1-3 taret(+Muzzle)
base.build_3d(preview_dir=r"<klasor>")       # home_castle(+Door), home_gate_leaf, home_ground
fl.cleanup_out3d(); fl.save_library()
```
- Kaide z=0; `Mount` = (0,0,0.36). Taret FBX origin = dönme ekseni (Mount'ta);
  `Muzzle` namlu ucunda (MG L3: ayrıca `MuzzleL/MuzzleR`). Tm/Rd'de Muzzle yok.
- Kaynak = mevcut 2D üreticiler; `tower3d.lean()` 2D koleksiyonlara dokunmadan
  `T3_*`/`B3_*` koleksiyonlarına, düşük kenarlı silindirle üretir (kontur dahil bütçe).
- Palet dokusu 32 hücre ve dolu: 2D'ye özel renkler (rust, ice, crimson, armor,
  pave...) `fl_lib.ALIAS3D` ile en yakın doku hücresine eşlenir. Yeni renk
  gerekirse önce doku hücresi ayrılmalı (RESERVED kalmadı).
- Üs: origin = yapının zemin merkezi (hücre merkezinden `CenterUp`=1,2 kuzeyde).
  `Door` = (0, 1.0, 0) = `BaseGateGeometry.DoorUp`. Kapı kanadı menteşesi
  (-0.19, 1.005, 0); kanat +X'e uzanır, Z etrafında döner. Halka yol
  `RoadX/RoadY` elipsinde.

### Birlik 3D (units.py `build_3d`)
```python
import units
units.build_3d(preview_dir=r"<klasor>")   # 7 FBX -> out3d/units/ + units_all.png
fl.cleanup_out3d(); fl.save_library()
```
Üçgen (kontur dahil): infantry 432, scout 360, soldier 504, blind 384, brood 448,
queen 884, flyer 340. Birlik ayak izi <= 0.7, kraliçe <= 1.1; yükseklik <= 0.6
(kraliçe 0.98). Origin zemin merkezi, burun -Y; flyer gövdesi z~0.45-0.5 (havada).
Birlikler BACAKLI yürür (tekerlek/palet değil): yürüyüş shader'la, kemik yok.

**UV1 şeması** (ikinci UV kanalı, FBX'te UV0 = palet, UV1 = yürüyüş; geri alınca
korunduğu doğrulandı). `fl_lib.UV1_PROP`: nesne özel özelliği `uv1 = (kimlik, menteşe)`
`merge_for_export` içinde UV1'e yazılır; kontur kabuğu aynı değeri taşır.
- `UV1.x` parça kimliği: 0 gövde (sabit), 1 bacak A, 2 bacak B, 3 kanat/sallanan
  uzuv (flyer kanatları, kuluçka kapsülleri, izci anteni), 4 kol (piyade kolları,
  kör kepçe kolları, kraliçe kıskaçları).
- `UV1.y` menteşe yüksekliği (birim = hücre, taban z=0). Shader parçayı
  (y_yerel=0, z=UV1.y) noktasından geçen eksen etrafında döndürür: bacak/kol için
  eksen X (ileri-geri; kol yönü x işaretine göre ters), kanat için eksen Y
  (yukarı-aşağı çırpma, x işaretine göre simetrik). A ve B ters fazlı.
- Dört bacaklı birimlerde (kör, kraliçe) A/B çapraz dağıtılmıştır.

Palet: foe/foe_dark/foe_eye dokuda var; `foe_light, foe_glow, pod, pod_dark, tread,
plate, plate_light, rotor` 32 hücre dolu olduğu için `ALIAS3D` ile eşlenir
(steel_light, hazard, brass, dirt, rubber, gunmetal, steel_mid, steel_light).
Doku/`palette_data.py` DEĞİŞMEDİ. Açık lavanta `foe_light` gri-mavi (steel_light)
çıkar; istenirse sonraki bir aşamada hücre ayrılmalı.

### Efekt 3D (fx.py `build_3d`)
```python
import fx
fx.build_3d(preview_dir=r"<klasor>")   # 10 FBX -> out3d/fx/ + fx_all.png, fx_small.png
fl.cleanup_out3d(); fl.save_library()
```
Üçgen: cannon_shell 96, mg_tracer 32, sniper_tracer 32, muzzle_flash 96, impact_burst 120,
dust_cloud 120, crater_flame 126, range_ring 128, slow_dome 112, radar_wave 128 (tavan 150).
Kontursuz (`outline=0`, yalnız Col alfa 1). Origin = dönme/ölçek merkezi (zemin kısıtı yok:
`export_fbx(centered=True)`). Mermi/iz/çakma burnu -Y; çakmada uzun kol -Y, kısa kol arkada.
`range_ring`, `radar_wave`, `slow_dome` 1 birim yarıçap (Unity ölçekler), halkalar z=0 düzleminde,
çift yüzlü (alt yüz 3 mm geride: `remove_doubles` çakışık yüzleri eritir, aynı noktaya koyma).
`muzzle_flash` çapraz kart: yatay (XY) + dikey (YZ), 3 katman (turuncu/sarı/beyaz).
Renk: foe_eye (turuncu), hazard/flower_b (sarı), flower_a (kırmızı), snow, water, stone_light.
`fl.preview(..., lifts=, zoom=)` parametreleri eklendi (merkezli efektleri kaldırıp yakınlaştırır).
