# Patika Nöbeti: "Eski Köy Yolu" konsepti (22 Aralık 2026)

**Cümle:** Böcek ordusu eski köy yolundan köye iniyor; köylüler patikanın kenarına nöbet kuleleri dikiyor.
Dik telefon ekranı, 2,5B (3B model, eğik sabit kamera), tek el.

Bu belge 9-10 Aralık 2026 görsel yönünün ("Vadi Karakolu") yerine geçer. Oynanış kuralları ve kod adları
(TowerKind, UnitType) değişmedi; yalnızca adlar, modeller, harita biçimi, arayüz ve seviye akışı değişti.

## Dünya
- Toprak patika: kıvrımlı, koyu kenar, iki teker izi, ortasında ot şeridi. Çizen: `FrontlineTerrain.shader` + `PathMask.cs`.
- Kıvrım: `MapTemplate.Winding` (0 = eski düz koridor; sefer bölümleri 1-2).
- Engeller: ağaç, kaya, kuyu, çeşme, korkuluk, saman arabası, ev, ambar. **Hepsi yıkılabilir**; ayaktayken üstüne kule KURULAMAZ (`TowerPlacer.CanBuild`, `GridPick.ScreenToScenery`), yıkılınca yeri açılır. Çevre: çit, saman yığını, ağaç, taş, uzak tepelerde köyler.
- Tema bölgeden gelir: köy, nehir, sonbahar, kar, gece (`TerrainMeshBuilder.Palette.For`, `NatureView`).

## Üs
Taş çemberli köy meydanı: kapı, dönen değirmen, evler, köylüler. Tabak yok: avlunun toprağını arazi boyar (`PathMask`), yola ve tarlalara akar.

## Kuleler
| Kod | Oyundaki ad | İş |
|---|---|---|
| Ambush | Ok Kulesi | seri, tek hedef |
| Battery | Mancınık | ağır, alan hasarı |
| Beam | Güneş Aynası | uzak, güçlü tek vuruş |
| Minefield | Dumanlık | yavaşlatır |
| Decoy | Çan Kulesi | komşu kuleleri güçlendirir |

## Böcekler
| Kod | Böcek | Özellik |
|---|---|---|
| Infantry | karınca | temel |
| Scout | çekirge | hızlı, farklı yol dener |
| Soldier | gergedan böceği | dayanıklı |
| Blind | tespih böceği | iz ve yem algılamaz |
| Brood | yumurtalı örümcek | ölünce 2 yavruya bölünür |
| Queen | kraliçe karınca | büyük tehdit |
| Flyer | yaban arısı | araziyi tanımaz |

## Sefer (23 Aralık 2026)
40 bölüm = 5 bölge x 8, `Core/Levels/Campaign.cs`. Her bölgenin sonuncusu dev böcek bölümü (`UnitProfile.BossOf`, köye 10 hasar).
Haritalar 20 elle yazılmış plandan (`Core/MapGen/Blueprints.cs`, bir harf = 2x2 hücre; A-F yuva), ayna seçeneğiyle.
Yuvalar dalga dalga sırayla uyanır: `GridWays.ActiveGates`; ekranda okla gösterilir. Doğa olayları: `Core/Levels/Nature.cs` (8 tür;
sel köprüyü, heyelan patikayı kapatır, köye giden yol her zaman kalır: testi var).
Sonsuz Nöbet ve Günün Nöbeti 4. bölümden sonra açılır (`Campaign.Endless/Daily`, tohumla belirlenir).
Can ayarı: `dotnet run -c Release --project tools/balance -- ayarla 40`; harita denetimi `-- harita`.
Yıldız: köyün kalan canı ≥%80 → 3, ≥%40 → 2, kazanma → 1. Sonraki bölüm için 1 yıldız yeter.
Denge ölçeri: `dotnet run -c Release --project tools/balance -- 100` (Unity gerekmez).
Gerçek oyunda oynatma: Play modunda `FrontlineAutoPlay.Run("0,1,2", 12f)`, sonuç `Temp/autoplay.txt`.
Görüntü: `FrontlineShots.Run("8:3:4", klasör, false)` = bölüm:dalga:saniye; `true` bütün haritayı çeker.

## Efektler
`Blast.cs` + `FrontlineParticle.shader`: dokusuz, biçim başına tek paylaşılan ParticleSystem. Yan yana görmek: `FrontlineBlastDemo.Fire(nokta)`.

## Arayüz
Ahşap levha + parşömen kart + tuğla başlık; Oswald (OFL). Ölçü referansı 1080x2340, `Expand`, güvenli alan her karede izlenir.
Alt bölge başparmak alanıdır: mola, dalgayı çağır, hız. Parçaların tamamı `UiKit.cs` içindedir.
İkonlar oyundaki modellerden çekilir: menü **Frontline/Ikonlari Uret**; simgeler `tools/ui/gen_icons.py`; uygulama ikonu `tools/ui/gen_app_icon.py`.

## Ses
Tümü `tools/audio/gen_sfx.py` ile sentezlenir. Kaynağı belgesiz eski mp3'ler `tools/audio/eski_mp3/` altında, derlemeye girmez.
