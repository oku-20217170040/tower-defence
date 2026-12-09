# Denge Ölçümleri — 10 Aralık 2026

Üç kullanıcı şikâyeti birlikte ele alındı:
(a) düşman çok hızlı, oyuncu tepki veremeden üsse varıyor;
(b) harita küçük;
(c) kule kapsama alanları aşırı.

Bütün sayılar `RunSimulator` + `EconomyPlanner` ile, Unity içinde
`execute_code` taramasıyla ölçüldü. Kalıcı kilit: `Tests/EditMode/WideMapBalanceTests.cs`.

## Yöntem

- Harita: `LevelDefinition` varsayılanları (3 koridor × 2, 4 geçit, %30 örtü),
  4 harita seed'i (12345, 7, 42, 1337) × 10 run seed'i = politika başına 40 run.
- Birlik bileşimi: `UnitRoster.Default()` (oyundaki gibi; izci/asker/kraliçe/arı dahil).
- Oyuncu: `Policy.Skilled()` = usta, `Policy.Default()` = ortalama.
- Yerleşim: **gerçekçi** — kule iki komşu koridor arasındaki şeridin ortasına.
  (11x20 testlerindeki koridor-üstü yerleşim oyunda mümkün değil; karşılaştırma
  için ikisi de ölçüldü.)
- Geçiş süresi: doğum satırından üsse ortalama en kısa yol (BFS) / taban hız.

## Önce / sonra

| | Önce | Sonra |
|---|---|---|
| Harita | 13 × 30 | **18 × 42** |
| Koridorlar arası şerit | 1 hücre | 3 hücre |
| Taban birlik hızı | 2,5 hücre/sn | **1,75 hücre/sn** (`UnitProfile.BaseCellsPerSecond`) |
| Ortalama yol | 32,4 hücre | 45,5 hücre |
| Geçiş süresi (tepki süresi) | 13,0 sn | **26,0 sn (2,0×)** |
| Taban birlik canı | 10 | **8,5** (`UnitProfile.BaseHp`) |
| Makineli Tüfek / Topçu menzili | 4 | **3,5** (`TowerStats.WeaponRange`) |
| Keskin Nişancı menzili sv1/2/3 | 9 / 10,5 / 12 | **6,5 / 7,5 / 8,5** |
| Zaman Bozulması alanı sv1/2-3 | 4 / 4,75 | **3,5 / 4,25** |
| Radar alanı sv1/2-3 | 3 / 3,75 | 3 / **3,5** |
| Silah kapsaması (çap / harita eni) | 8/13 = %62, üç koridor | 7/18 = %39, en fazla iki koridor |
| Menzilde kalma süresi (2r / hız) | 3,2 sn | 4,0 sn |

Dalga sayısı, birlik sayısı, can artışı, maliyetler **değişmedi**.

## Kazanma oranı

| Kurulum | Usta | Ortalama |
|---|---|---|
| ÖNCE 13x30 · 2,5 · r4 · can 10 · koridor-üstü yerleşim | %83 (üs 7,4) | %18 (üs 0,4) |
| ÖNCE 13x30 · 2,5 · r4 · can 10 · şerit yerleşim | %60 | %0 |
| 18x42 · 2,5 · r4 · can 10 (yalnız harita büyütülse; tek run, koridor-üstü) | 4. dalgada kayıp | – |
| 16x30 · 2,5 · r4 · can 10 · şerit (*) | %0 | %0 |
| 18x42 · 1,8 · r3 · can 10 · koridor-üstü | %0 | %0 |
| 18x42 · 1,8 · r3,5 · can 10 · şerit (*) | %10 | %5 |
| 18x42 · 1,75 · r3,5 · can 9 · şerit (*) | %55 | %70 |
| **SONRA 18x42 · 1,75 · r3,5 · can 8,5 · şerit** | **%83 (üs 7,4)** | **%70 (üs 4,4)** |
| 18x42 · 1,75 · r3,5 · can 8 · şerit (*) | %100 | %85 |
| 18x42 · 1,75 · r3,5 · can 7 · şerit (*) | %100 | %100 |

(*) 4 harita × 5 seed = politika başına 20 run; diğerleri 40 run.

Usta hedefi (~%85) korundu, ortalama oyuncu %0-18'den %70'e çıktı.

## Bulgular

1. **"15 genişlikte run çöküyor, sebebi araştırılmadı" (23 Ağu notu) çözüldü.**
   13 genişlikte koridorlar 1 hücre arayla sıkışık; menzil-4 kule ÜÇ koridoru
   birden kapsıyordu. Bütün denge buna yaslanıyordu. Genişleyen haritada kule
   en fazla iki koridor kapsar ve ordu (tehdit alanı + keşif izi) kapsanmayan
   koridoru bulur. Bu yüzden yalnız hız/menzil ayarı yetmedi: hız 1,75'te
   tepki süresi bandının (1,6-2×) üst sınırında; daha yavaş birlik bandı
   aşardı. Kalan açık **birlik canı 10 → 8,5** ile kapatıldı.
2. Can keskin bir eşik (projede bilinen davranış): 9 → %55, 8,5 → %83, 8 → %100.
3. Ölçümler arasında politika sırası bazen tersine dönüyor (can 9'da ortalama >
   usta). `Skilled()` 13 genişlikte "topçu her koridoru vurur" varsayımıyla
   kalibre edilmişti; geniş haritada yeniden kalibre edilmesi açık iş.

## Test değişiklikleri

- 11x20 harita testleri (mekanizma + iki kalibrasyon) eski sıkışık geometride
  koşuyor; yeni tempo orada oyunu doyuruyor (usta üs canı 28,4/30, asker payı
  sızıntıyı 2,4'e indiriyor, ışın/alan farkları sıfırlanıyor). Niyet "mekanizma
  var mı" olduğu için bu testler ölçüldükleri tempoyu sabitliyor:
  `Tests/EditMode/LegacyPace.cs` (hız 2,5, can 10, menzil 4, nişancı 9).
  20/21 Ağustos kalibrasyon run'ları zaten bu tempoyla oynanmıştı.
- Yeni `WideMapBalanceTests`: usta %70-95, ortalama ≥ %50, geçiş oranı
  1,6-2,1×, silahlı kule üçüncü koridora yetişmez / nişancı yetişir ama
  haritanın yarısını geçmez.
- EditMode: **391/391 yeşil** (önceki 387 + 4 yeni).

## Görünüm

- Kamera genişliği harita eninden türüyor (`MapCamera.WidthCellsForLevel`);
  sahne `Frontline/Sandbox Sahnesini Uret` ile yeniden üretildi, Play'de 18x42
  harita ve 1,75 hızla yürüyen birlikler görüldü.
- Menzil halkası (`RangeRingView`) `Emplacement.DisplayRange`'ten ölçekleniyor;
  yeni menzillere otomatik uyar.
- Dar zoom kademesi hâlâ 9,5 hücre; geniş haritada kamera/UI ayarı ayrı iş.

## Açık noktalar

- `EconomyPlanner.Policy.Skilled()` geniş haritaya göre yeniden kalibre edilmeli.
- Seviye 2-3 kule sayıları hâlâ ölçülmedi (simülatör yükseltmeyi modellemiyor).
- Diske kaydedilmiş eski `levels.json` seviyeleri 13x30 / can 10 taşıyabilir.
