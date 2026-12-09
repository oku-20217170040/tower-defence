# 3D Dünya Tasarımı — 9 Aralık 2026

**Durum:** Taslak, Serhat onayı bekliyor. Satır numaraları `84b1746`'ya göredir.
**Hedef:** 2D tepeden sprite görünümünü gezilebilen, doğal konseptli, Blender'da
modellenmiş 3D dünyaya çevirmek.
**Dokunulmaz:** `Assets/Frontline/Core`, oyun kuralları, `TowerStats.cs`,
`BaseGateGeometry.cs`. Değişen yalnızca görünüm katmanı.

---

## 1. Koordinat eşleme

### Karar: XY düzlemi KORUNUR, yükseklik ekseni −Z olur. XZ'ye geçilmez.

Zemin = dünya XY düzlemi (bugünkü gibi; x sağ, y kuzey/giriş). "Yukarı" (gökyüzü)
= **−Z** (kameraya doğru). Kamera +Z'ye bakar ve kuzeye (+Y) doğru eğilir.

**Gerekçe (koddan):**

- Konum/dönüş/ekran dönüşümü kalıpları 39 dosyada 227 yerde geçiyor; çoğu
  `(Vector2)transform.position`. XZ'de bu dönüşümler derleme hatası vermeden
  **yüksekliği y diye okur** ve oyun sessizce bozulur.
- Oynanış mantığı görünüm katmanında: `TowerWeapon` menzil/hedeflemeyi
  `(Vector2)transform.position` farkıyla yapıyor (215, 249, 381); `UnitAgent`
  `Vector2.MoveTowards` ile yürüyor (211, 279). Bunlara dokunmak dengeye dokunmak.
- Yön dönüşleri zaten Z ekseni etrafında: `Quaternion.Euler(0,0,AngleFor(..))`
  (`UnitAgent` 306/313, `TowerTurret` 65/78). XY zeminde Z etrafında dönüş, 3D'de
  tam olarak **yaw** (dikey eksen) dönüşüdür — bu kod 3D'de olduğu gibi çalışır.
- `GridSpaceTests` (8 test) ve `MapCameraTests` (6 test, `ClampCenter`) hiç
  değişmeden geçer. XZ seçeneği ikisini de yeniden yazdırırdı.
- Projede 3D fizik yok (`Physics`/`Collider` kullanımı sıfır) → Unity'nin Y-yukarı
  varsayımına bağımlı bir sistem kullanılmıyor.

### Altın kural: "Oyun kökü z = 0"

- Mantık taşıyan her transform (`UnitAgent`, `Emplacement`/`TowerWeapon`,
  `Projectile`, `HomeBaseView` kökleri) **daima z = 0**'da kalır (`Vector2`→
  `Vector3` örtük dönüşümü zaten z = 0 yazıyor).
- Yükseklik YALNIZCA `Visual` çocuğunda: `localPosition.z = -arazi_yüksekliği`.
  Menzil/hedef hesapları düz XY'de kalır.
- Her 3D model kimlik rotasyonda **yukarısı −Z, namlu/burun yerel −Y** gelir
  (§5) — 2D'deki kuralın aynısı; `AngleFor` (+90°) ve `TowerTurret.Recoil`
  değişmeden çalışır.

### Geçiş adımları (dosya → değişiklik)

| # | Dosya | Değişiklik |
|---|---|---|
| 1 | `Runtime/View/GridPick.cs` (YENİ, saf) | `Ray` → z = −h(x,y) düzlemiyle kesişim → hücre. İki geçiş: önce z=0, sonra o hücrenin yüksekliği. |
| 2 | `MapCamera.cs:277`, `TowerPlacer.cs:162`, `TowerSelection.cs:109`, `SceneryFocusController.cs:82` | `ScreenToWorldPoint` → `GridPick.ScreenToGround`. Ortografik kamerada da doğru sonuç verir, yani bu adım tek başına commit'lenebilir. |
| 3 | `BattlefieldViewBinder.cs:55-76` | Yedek ortografik kadraj → `CameraRig.Fit` (perspektif). |
| 4 | `ShotFlash.cs:155-159` | `orthographicSize`'a bağlı ekran-boyu hesabı → odak mesafesinden türet. |
| 5 | `TowerPlacer.Place` (287-399) | Kaide/taret `SpriteRenderer` → `ArtLibrary` prefab örneği; `localScale (d,d,1)` → `(d,d,d)`. Sprite yolu yedek olarak kalır. |
| 6 | `UnitSpawner.cs:145-165`, `UnitAgent.LeaveEntryVisual` (365-380), `BaseEntry` | Sprite yerine prefab; giriş görseli `Renderer` üzerinden. |
| 7 | `SceneryView.Create/SetSize` (222-252) | Prefab örneği; boyutlama `sprite.bounds` yerine `mesh.bounds`. |
| 8 | `GridTileRenderer` | Yerine `TerrainView` (§3). Eski sınıf yedek olarak kalır. |
| 9 | `ReconOverlay` | Ayrı sprite değil, arazi shader'ında örneklenen doku (§3). |
| 10 | `sortingOrder` alanları | 3D nesnelerde anlamsız; zemine yatan yarı saydam katmanlar (menzil halkası, tehdit halkası, destek alanı) `z = -0.02` ve render queue ile sıralanır. |
| 11 | `FrontlineSandboxSceneBuilder.cs:44-62, 80-93, 302+` | Perspektif kamera, ışık, `TerrainView`, 3D ArtLibrary doldurma. |

`RadialBuildMenu.cs:159` ve `TowerActionPanel.cs:138` `WorldToScreenPoint`
kullanıyor; perspektifte de doğru çalışır, değişmez (yalnızca `Visual` yüksekliği
verilirse panel kulenin tepesine oturur — isteğe bağlı).

---

## 2. Kamera

### Karar: perspektif, dar FOV, sabit eğim, sınırlı yaw

| Parametre | Değer | Neden |
|---|---|---|
| Dikey FOV | 35° | Dar FOV = az perspektif bozulması, ızgara okunur kalır. |
| Eğim (zeminden) | dar kademe 55°, geniş kademe 62° | Ağaç/kule birlikleri saklamasın; geniş kademede daha tepeden. |
| Yaw | 0° varsayılan, ±30° sınır | Dikey koridor düzeni kuzey-güney okunmalı; tam tur oyuncuyu kaybettirir. |
| Near/Far | 1 / 90 | Sis ile ufuk gizlenir. |

Kamera bir odak noktası F (zemin, z=0) etrafında kurulur:
`forward = Rz(yaw) · (0, cos e, sin e)`, `pos = F − forward · d`,
`rotation = LookRotation(forward, Vector3.back)` (back = gökyüzü). e ≤ 75° tutulur
(LookRotation tekilliği).

### İki kademeli zoom'un 3D karşılığı

Karar korunur: **yalnızca iki kademe**, sürekli zoom yok. Kademe = odak
satırında görünen zemin genişliği:

- **Dar:** 9,5 hücre (açılış). **Geniş:** 13 hücre (harita tam genişliği).
- Mesafe: `h = atan(tan(FOV/2)·aspect)`, `d = (W/2) / tan(h)`.
  9:16 ekranda dar ≈ 26,8 birim, geniş ≈ 36,7 birim.
- Hesapla: dar kademede dikey ≈ 22 hücre görünür (bugünkü ortografik ≈ 17);
  geniş kademede ≈ 30 hücre → 13×30 haritanın neredeyse tamamı.
- Kademe değişince mesafe ve eğim birlikte `SmoothDamp` ile geçer
  (`zoomSmoothSeconds` = 0,18 korunur, `unscaledDeltaTime`).

### Dokunma

- **Tek parmak:** kaydırma; zemindeki yakalama noktası parmağa yapışır (bugünkü
  davranış). `dragThreshold` 12 px ve `DraggedSincePress` sözleşmesi aynen kalır.
- **İki parmak:** aralık oranı ≥ 1,15 → dar, ≤ 1/1,15 → geniş. Açı 8°'den fazla
  dönerse yaw döner (±30°). Bir hareket zoom **veya** dönmeye kilitlenir.
- **Boş alana çift dokunma:** yaw 0. Fare: tekerlek kademe, sağ tık yaw.

### Sınırlar

Odak F, ızgara dikdörtgeni içinde sıkıştırılır; görüntünün yakın/uzak kenarları
asimetrik olduğu için yeni saf fonksiyon `CameraRigMath.ClampFocus(F, rect,
nearExtent, farExtent, halfWidth, overshoot)` yazılır. `overshoot` = 2 hücre:
harita kenarından az ötesi görünebilir, çünkü artık orada boş zemin değil dağ
eteği var (§3). `MapCamera.ClampCenter` silinmez, testleri durur.

`MapCamera` yerinde yeniden yazılır (`MapCamera.Instance` sözleşmesi korunur);
matematik saf `CameraRigMath` içine alınır. Ortografik mod `perspective = false`
bayrağıyla bir sürüm boyunca yaşar.

### Kule yerleştirme raycast'i

Fizik collider'ı **kullanılmaz**. `GridPick.ScreenToGround`:
1. `cam.ScreenPointToRay` → z = 0 düzlemi → (x,y).
2. `TerrainHeightField.HeightAt(x,y)` → z = −h düzlemiyle yeniden kesiş.
3. `GridSpace.WorldToCell` (mevcut, değişmez).

Oynanabilir hücreler neredeyse düz olduğu için (§3) ikinci geçiş en fazla
0,1 hücre düzeltir; iki geçiş yeterli. Saf fonksiyon, EditMode'da gerçek
`Camera` nesnesiyle köşe hücreleri test edilir.

---

## 3. Arazi

### Karar: tek prosedürel mesh + kenar eteği; tile prefab DEĞİL

Tile prefab (390+ hücre) draw call ve GameObject sayısını patlatır; tek mesh
1 draw call, `GridTileRenderer`'ın "tek doku, tek renderer" ilkesinin devamıdır.

**`TerrainHeightField`** (Runtime/View, saf C#, `System.Math`): ızgara + seed →
yükseklik. Kurallar:

| Bölge | Yükseklik | Görünüm (palet) |
|---|---|---|
| Koridor | −0,08 (hafif çukur, yumuşak şev) | toprak patika `dirt`, kenarda `dirt_dark` |
| Kurulum şeridi | 0,00 sabit (düz) | çimen `grass`, gürültüyle `grass_dark` lekeler |
| Blocked | 0,4–1,6, gürültülü tepecik/kaya | `stone`/`grass_dark` |
| Üs çevresi (`HomeBaseView.IsReservedCell`) | 0,00, düz | taş döşeme `stone_light` |
| Izgara dışı etek | 6 hücre yan, 8 hücre kuzey/güney; 2→5 birim yükselen dağ duvarı | kaya + çimen |

Oynanabilirlik kuralı (test edilir): koridor ve şerit hücrelerinde yükseklik
farkı ≤ 0,1; komşu iki oynanabilir hücre arasında eğim ≤ 0,1. Engebe yalnızca
Blocked ve etekte.

**Doğal konsept:** harita bir vadi. Düşman kuzeydeki dağ geçidinden iner;
üs güneyde, vadi tabanında. Etekte dere yatağı ve küçük göletler yalnızca
Blocked/etek bölgesine konur (simülasyon suyu bilmez; oynanabilir hücreye su
**konmaz**). Seed'e bağlı deterministik yerleşim.

**Mesh çözünürlüğü:** ızgara içinde hücre başına 2×2 quad, etekte 2 hücre
başına 1 quad → ~12k üçgen. Vertex color + palet UV (§4). Arazi tek parça;
bölünme gerekmez (harita küçük, frustum culling kazancı yok).

**Su:** ayrı düz mesh, 1 draw call, opak (saydamlık overdraw'ı yok): derinlik
vertex color ile, kıyı köpüğü ve hafif dalga vertex shader'da.

**Keşif izi:** `ReconOverlay` doku üretimi aynen kalır; doku ayrı sprite'a değil
arazi shader'ına `_ReconTex` olarak verilir ve dünya XY'den örneklenir. Ekstra
draw call yok, çukur koridorda z-fighting yok.

**Dekor (yıkılmaz):** dağ, çalı, çiçek, çimen, etek ağaçları harita kurulurken
`Mesh.CombineMeshes` ile 2–3 parçada birleşir. **Yıkılabilir örtü**
(`SceneryView`) tek tek GameObject kalır (tek tek yıkılıyor); ortak malzeme
sayesinde SRP Batcher ucuz çizer.

### Performans bütçesi (Android orta seviye, ekranda en kötü an)

| Kalem | Üçgen | Draw call |
|---|---|---|
| Arazi + su | 14k | 2 |
| Birleşik dekor (dağ, çalı, çiçek, etek ağacı) | 30k | 3 |
| Yıkılabilir örtü (~70 × 250) | 18k | 70 |
| Kule (≤15 × kaide+taret ≤1,8k) | 27k | 30 |
| Birlik (ekranda ≤35 × ≤600) | 21k | 35 |
| Üs | 4k | 1 |
| Efekt | 5k | ≤10 |
| Gölge geçişi (gölge atanlar) | — | + ~40 |
| **Toplam** | **~119k** | **~190 ham** |

Ham draw call 150'yi aşıyor. Karar: **SRP Batcher + tek paylaşılan malzeme**
(aşağıda) ile SetPass ~5'e iner; draw call ölçümü Aşama 4'te cihazda yapılır.
150 aşılırsa sırayla: (1) yıkılabilir örtü `Graphics.RenderMeshInstanced`'a
geçer (70 → 2), (2) birlik gölgesi gerçek gölge yerine blob quad olur.
Gölge: tek ana ışık, 1 cascade, 1024 harita, mesafe 45.

---

## 4. Asset listesi, bütçeler ve stil

### Stil

- Low-poly toon. Flat shading **değil**: yumuşak normaller + 4 bantlı ışık
  rampası (2D render'daki 4 bandın aynısı), ışık kuzeybatıdan.
- Renkler yalnızca palet. `fl_lib.PALETTE` doğa anahtarlarıyla genişler:
  `grass, grass_dark, grass_light, dirt, dirt_dark, stone, stone_light,
  water, water_deep, bark, leaf, leaf_dark, flower_a, flower_b, snow`.
  `units.py`'deki `foe*` anahtarları `fl_lib`'e taşınır (tek kaynak).
- **Malzeme: tek paylaşılan malzeme, palet dokusu.** Blender'da her malzeme
  slotu bir palet anahtarıdır; export öncesi script her yüzün UV0'ını o rengin
  palet dokusundaki hücre merkezine yazar ve tek malzemede birleştirir. Unity'de
  32×1 `palette.png`. Kar teması = `palette_snow.png` takası (mevcut
  `SceneryTheme.Snow` korunur). Atlas doku/UV açma yok.
- **Kontur: Blender'da gömülü ters gövde (inverted hull).** Solidify (çevrik
  normal, even thickness, 0,02–0,03 birim), kabuğun vertex color alfası = 0;
  shader alfa 0'ı ışıksız `outline` rengiyle boyar. Aynı mesh/malzeme/geçiş →
  **ek draw call yok**. Ekran-uzayı kenar algılama (depth-normals + tam ekran
  geçiş) mobilde pahalı, reddedildi. Arazi ve su kontursuz.
- **Shader:** el yazımı URP HLSL `Frontline/Toon` (Shader Graph değil; SRP
  Batcher uyumlu `UnityPerMaterial` CBUFFER): palet, 4 bant, gölge alma, sis,
  kontur bayrağı, `_WALK`, `_WIND`. Arazi ve su için iki küçük ayrı shader.

### Asset listesi (üçgen = kontur kabuğu dahil)

| Grup | Parçalar | Bütçe |
|---|---|---|
| 5 kule | kaide + taret L1/L2/L3 (20 parça) | kaide ≤700, taret ≤1100 |
| 7 birlik | infantry, scout, soldier, blind, brood, flyer ≤600; queen ≤1500 | |
| Üs | kale + ayrı kapı kanadı (açılır) + halka yol taşları | ≤4500 |
| Ağaç | küçük, büyük, çam (3) | ≤350 |
| Kaya | küçük, büyük, yassı (3) | ≤200 |
| Çalı / çiçek / çimen tutamı | 3 / 3 / 2 | ≤120 / ≤60 / ≤30 |
| Dağ / uçurum parçası | 3 dağ, 2 uçurum (etek için) | ≤1500 |
| Krater | 2 | ≤150 |
| Efekt | top mermisi, MG izi, namlu çakması (yıldız kartı), isabet (low-poly patlama), toz bulutu, yanan krater alevi, menzil halkası, zaman bozulması kubbesi, radar dalgası | her biri ≤150 |
| Eksen sondası | `AxisProbe` (ok + direk) | test amaçlı |

Yükseklik tavanı (okunabilirlik): ağaç ≤ 1,6, kule ≤ 1,4, kaya ≤ 0,9 hücre.
Koridora komşu hücredeki örtü küçük varyanttan seçilir.

### Birlik yürüyüşü: kemik YOK, prosedürel

Karar: **vertex shader + C# hafif sallanma.** Mobilde en ucuz, 7 birliğe tek
sistem.
- Parçalar Blender'da ayrı obje (gövde, bacak A/B, kanat), export'ta tek mesh.
  UV1.x = parça kimliği, UV1.y = menteşe yüksekliği. Shader bacakları menteşe
  etrafında `sin(t·hız + faz)` ile ters fazlı salar, kanadı çırpar. Faz dünya
  konumundan hash'lenir (MPB yok, SRP Batcher bozulmaz).
- C#: `Visual` çocuğuna adım zıplaması + öne eğilme, hız `SlowFactorHere`'a
  göre → Zaman Bozulması'nda birlik gözle yavaşlar.
- Kemik + Animator reddedildi: 35 SkinnedMeshRenderer CPU maliyeti + rig işi.

---

## 5. Blender → Unity boru hattı

- **Ölçek:** 1 Blender birimi = 1 hücre = 1 Unity birimi (`cellSize` = 1).
- **Eksen:** Blender'da yukarı +Z, burun/namlu **−Y** (bugünkü kural).
  Export: FBX, `apply_scale_options='FBX_SCALE_ALL'`, `bake_space_transform=True`,
  `use_mesh_modifiers=True` (kontur kabuğu gömülür), animasyon kapalı.
- **Unity'de eksen düzeltme:** `Editor/FrontlineModelPostprocessor`
  (`AssetPostprocessor`, yalnızca `Assets/Frontline/Art3D/**`) mesh köşelerini
  ve normallerini içe aktarmada döndürür: sonuç kimlik rotasyonda Blender +Z →
  Unity −Z, Blender −Y → Unity −Y. Gerekli dönüş `AxisProbe` ile ölçülür ve
  `AxisProbeImportTests` ile kilitlenir. Çalışma zamanında adaptör çocuğu yok.
- **İçe aktarma ayarları (postprocessor zorlar):** `globalScale 1`,
  `importAnimation false`, `animationType None`, `materialImportMode None`
  (paylaşılan malzeme prefab'da atanır), `addCollider false`,
  `meshCompression Medium`, `isReadable false` (birleşik dekor kaynakları hariç),
  `importBlendShapes false`, normaller içe aktarılır.
- **Pivotlar:** kaide = zemin merkezi (0,0,0). Taret ayrı FBX, origin = dönme
  ekseni üzerinde, kaidenin bağlantı yüksekliğinde. Kaide FBX'inde boş obje
  `Mount` (taret yeri), taret FBX'inde `Muzzle` (namlu ucu; `TowerFx.MuzzlePoint`
  buradan okur). Üs FBX'inde `Door` boşluğu; birliklerde `Head` (durum efekti).
- **Prefab üretimi:** `Frontline/3D Prefablarini Uret` menüsü FBX → prefab
  (`Assets/Frontline/Prefabs3D/`), paylaşılan malzemeyi atar, gölge ayarını
  koyar. Elle prefab düzenlenmez; her şey yeniden üretilebilir.
- **ArtLibrary:** her `UnitArt`/`TowerArt`/`FxArt`'a `GameObject prefab`
  (kulede `basePrefab`, `levelTurretPrefabs[3]`) eklenir. Prefab varsa 3D,
  yoksa sprite — "asset'ler parça parça gelebilir" kuralı korunur.
- **Blender tarafı** (`tools/blender/library/`): mevcut koleksiyonlar 3D'nin
  kaynağıdır, sıfırdan modellenmez. Eklenecek: `fl_lib.export_fbx`,
  `bake_palette_uv`, `add_outline_hull`, `assert_budget`; `palette_tex.py`
  (PIL, `palette.png` + `palette_snow.png`); `nature.py` (çalı, çiçek, çimen,
  çam, yassı kaya, uçurum, dere taşı). Her üretici `build_3d()` kazanır;
  README envanterine "3D çıktı" sütunu eklenir. `.blend` yine `Assets/` dışında.
- `base.py` ↔ `BaseGateGeometry.cs` bağı sürer: üs FBX'indeki `Door`
  konumu `BaseGateGeometry` kapı noktasıyla ≤ 0,05 hücre farkla eşleşmeli
  (`BaseGateAlignmentTests`).

---

## 6. Animasyon ve ses

### Animasyon — hepsi prosedürel, klip yok

| Hareket | Yöntem |
|---|---|
| Taret dönüşü, geri tepme | Mevcut `TowerTurret` (değişmez) |
| Birlik yürüyüşü, kanat | Shader `_WALK` + C# sallanma (§4) |
| Kule kurulumu / yükseltme | 0,25 sn yerden ölçek "pop" + toz bulutu |
| Ölüm | 0,15 sn ölçek küçülme + mevcut `DeathPuff` 3D varyantı |
| Üs vuruluşu, örtü hasarı | Mevcut sarsıntı / karartma kodu, 3D `Visual` üzerinde |
| Kapı | Birlik varınca kanat kendi menteşesinde 0,3 sn açılıp kapanır |
| Ağaç/çalı rüzgârı, su | Shader (`_WIND`, su shader'ı) |
| Radar çanağı, zaman bozulması halkası | C# dönüş / ölçek nabzı |

Animator ve klip ilk sürümde **yok** (kraliçe: açık nokta 4).

### Ses

- Mevcut `Runtime/Audio/AudioManager` ve `Assets/Audio/{SFX,Music}` kullanılır.
- Kaynak önceliği (ücretsiz): (1) `tools/audio/` altında sfxr tarzı tekrar
  üretilebilir Python üretici (atış, patlama, UI, kurulum); (2) Kenney (CC0);
  (3) yalnızca CC0 freesound. CC-BY varsa `Assets/Audio/LICENSES.md` zorunlu.
  Müzik: yerel `acestep`.
- Uzamsal ses yok (`spatialBlend = 0`); düzey kamera odağına uzaklıkla hafif
  düşer. Eksik Topçu sesi ve titreşim burada eklenir.

---

## 7. Aşamalı uygulama planı

Her aşama ayrı commit'tir ve sonunda **oyun çalışır**. Her aşama sonunda:
bütün EditMode testleri yeşil (bugün 335) + aşamanın kendi ölçütü.
Model: **opus** = mimari / zor hata ayıklama, **sonnet** = ana uygulama,
**haiku** = toplu/mekanik iş.

| # | Aşama | Model | Doğrulama ölçütü |
|---|---|---|---|
| 0 | `GridPick` + `TerrainHeightField` (düz, h=0) + 4 `ScreenToWorldPoint` çağrısının değişimi. Kamera hâlâ ortografik. | opus | Yeni `GridPickTests` (her hücre gidiş-dönüş, köşeler); oyunda dokunarak kule kurma eskisiyle aynı. |
| 1 | Perspektif kamera: `CameraRigMath`, `MapCamera` yeniden yazımı, iki kademe, yaw, `ClampFocus`. Sprite'lar zeminde yatık (çirkin ama çalışır). | opus | `CameraRigMathTests` (genişlik→mesafe, clamp); `MapCameraTests` değişmeden yeşil; dar/geniş ekran görüntüsü; köşe hücrelere dokunma testi. |
| 2 | `Frontline/Toon` shader, palet dokusu, postprocessor, `AxisProbe`, prefab üretim menüsü. | sonnet | `AxisProbeImportTests`; sondanın oyunda doğru yöne baktığı ekran görüntüsü. |
| 3 | `TerrainView`: arazi mesh'i, etek, su, keşif izi shader'da. `GridTileRenderer` yedekte. | sonnet | `TerrainHeightFieldTests` (oynanabilir düzlük, koridor < şerit, deterministik seed, su oynanabilir hücrede yok, üçgen ≤ 15k); ekran görüntüsü. |
| 4 | Doğa asset'leri (Blender `nature.py` + `scenery.py` 3D) + `SceneryView` prefab yolu + birleşik dekor. **Cihazda ilk ölçüm.** | sonnet (asset toplu export: haiku) | Ağaç yıkılınca krater çıkar; Android orta cihazda Profiler: draw call, üçgen, FPS ≥ 50. Aşılırsa §3 yedek planı. |
| 5 | 5 kule 3D (kaide + 3 taret), `Mount`/`Muzzle`, yükseltme takası. | sonnet; ilk kule onaylandıktan sonra kalan 4'ün export'u haiku | `TowerStatsTests` vb. değişmeden yeşil; 5 kule × 3 seviye ekran görüntüsü; taret hedefe bakıyor. |
| 6 | 7 birlik 3D + yürüyüş shader'ı + `UnitStatusFx`/`AuraFeedback`/`BaseEntry` 3D. | sonnet (ilk birlik), haiku (kalan 6) | Yavaşlatılan birliğin yürüyüşü gözle yavaş; uçan birlik zemin üstünde; 35 birlikte FPS ölçümü. |
| 7 | Üs 3D + kapı kanadı + halka yol. | sonnet | `BaseGateAlignmentTests`; Play'de birlik halka yoldan dolanıp kapıdan giriyor (11 Kasım notundaki doğrulanmamış iş de burada kapanır). |
| 8 | Efektler 3D (mermi yayı `Visual`'da, namlu, isabet, yanan krater, menzil halkası, zaman bozulması, radar), `ShotFlash` düzeltmesi. | sonnet | Her kulenin atış zinciri ekran kaydı; overdraw görünümü. |
| 9 | Ses geçişi + titreşim. | haiku (üretim/bağlama), sonnet (karıştırma) | Her olayın sesi var; lisans dosyası. |
| 10 | Cihaz performans geçişi, yedek sprite yollarının kaldırılması (yalnızca cihazda onaydan sonra). | opus | Orta seviye Android'de 15 dalgalık run, FPS ≥ 50, ısınma notu. |

Sıra gerekçesi: en riskli kısım (dokunma + kamera) asset'siz önce çözülür;
toplu asset üretimi ancak boru hattı sonda ile kanıtlanınca başlar.

---

## 8. Riskler ve geri dönüş noktaları

| Risk | Önlem | Geri dönüş |
|---|---|---|
| Perspektifte yanlış hücreye kule kurma (paralaks) | Oynanabilir hücre düz; iki geçişli `GridPick`; köşe testleri | Aşama 0 commit'i; `MapCamera.perspective = false` |
| Ağaç/kule koridordaki birliği saklar | Yükseklik tavanları, eğim ≥ 55°, koridor komşusu küçük varyant | Eğimi artır (geniş kademe 62°→70°) |
| Draw call > 150 | Tek malzeme + SRP Batcher; instancing ve blob gölge yedekleri | §3 yedek sırası |
| Ters gövde konturu keskin köşede kopuk | Kabukta yumuşatılmış normaller, even thickness; kalınlık iki kademeye göre seçilir | Yalnız kule/birlik/üste kontur, dekor kontursuz |
| Blender→Unity eksen karışıklığı | Postprocessor + `AxisProbe` testi | — (test kırmızıysa asset içe alınmaz) |
| Batarya/pusu ayrımı 3D'de okunmaz (spec 9.1) | Tehdit halkası zemine yatık kalır; testte "çeker mi kaçırır mı" sorusu tekrar sorulur | Halkayı kalınlaştır / renk |
| MPB (vuruş çakması, durum rengi) SRP Batcher'ı bozar | MPB yalnız efekt süresince | Çakma için ayrı quad |
| Android shader varyant patlaması | ≤3 `shader_feature_local` anahtar kelime | Ayrı shader'a böl |
| Simülasyon ile görsel ayrışması | Core'a dokunulmaz; mantık kökleri z = 0; denge testleri her aşamada | Aşama commit'ine dön |

Genel geri dönüş: her aşama ayrı commit; sprite yolları ve `GridTileRenderer`
Aşama 10'a kadar silinmez; `ArtLibrary` prefab alanı boşsa o kategori 2D çizilir.

---

## Açık noktalar (Serhat'ın kararı)

1. Yaw dönmesi istenmiş; ±30° sınır uygun mu, yoksa tam serbest mi?
2. Doğal konsept + askerî tema: vadi/dere/çam ormanı uygun mu, mevsim (yaz) sabit mi?
3. Eğim/FOV ilk değerdir; Aşama 1'de cihazda iki seçenek ekran görüntüsüyle sunulur.
4. Kraliçe için tek özel animasyon klibi istenir mi?
5. Su yalnızca dekor; koridoru kesen nehir/köprü oynanışa girerse Core
   değişikliğidir, bu belgenin dışındadır.
6. "Orta seviye Android" için somut test telefonu belirlenmeli (Aşama 4 ölçümü).
7. 11 Kasım'dan kalan doğrulanmamış iş (tek kapılı üs) 3D'den ÖNCE Unity'de
   doğrulanmalı; yoksa 2D ve 3D hataları karışır.
