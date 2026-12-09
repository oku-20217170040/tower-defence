# Kamera, UI ve "Game Feel" Araştırması — 10 Aralık 2026

**Amaç:** Serhat'ın "kamera çok yakın, kamera açısı önemli, bu tür oyunlarda nasıl
yapılıyorsa feyz al" isteği. Mobil TD'lerden kamera, yapı menüsü, ilk 30 saniye
ve vuruş geri bildirimi derslerini çıkarıp Frontline'a **somut sayılar** vermek.
**Eş belge:** `docs/specs/2026-12-10-gorsel-yon.md` (görsel dil, üs).
**Mevcut değerler (spec 2026-12-09 §2):** FOV 35°, eğim 55°/62°, dar 9,5 hücre,
geniş 13 hücre, yaw ±30°.

## 0. Kaynaklar ve güven düzeyi

Web taraması (Firecrawl) bu konuda **sayısal birincil kaynak** az verdi:
stüdyolar kamera açısı/FOV yayımlamıyor. Bu yüzden bulgular üç türdür:

- **[K]** Kaynaklı: aşağıdaki sayfalardan.
- **[G]** Gözlem: oyunların bilinen, herkese açık oynanış görüntüsünden çıkarım
  (açı/genişlik değerleri **tahmindir**, ±5–10°).
- **[H]** Hesap: bu projenin geometrisiyle hesaplanan değerler (§5'teki tablo,
  formül spec §2'deki ile aynı).

Kaynaklar:
- Defense Grid arayüz eleştirisi — anykeytostart.wordpress.com/2015/06/18/defense-grid/ [K]
- Game feel sayısal kontrol listesi (hit-stop, sarsıntı, ezilme) — mekaigames.com/devlog/game-feel-juice-checklist [K]
- Game feel / juice ilkeleri — egmatic.com/blog/how-to-make-your-game-feel-good;
  manuelsanchezdev.com/blog/game-feel-principles-animated-godot;
  forum.godotengine.org (game feel checklist, ses perdesi ±%8) [K]
- Dokunma hedefi: Apple 44×44 pt, Android 48×48 dp, aralık ≥ 8 dp —
  appetiteui.com/blog/touch-target-size-ios-android; weaccess.ai/blogs/mobile-touch-target-size [K]
- BTD6: 3D modeller, kuş bakışı sabit kamera; bazı haritalarda kamera
  "izometrik eğik" — bloons.fandom.com/wiki/Bloons_TD_6 (Ravine haritası notu),
  gametrack.app/game/103380 [K]
- Rush Royale: tür analizi — funovus.com/blogs/rush-royale; MY.GAMES arayüz
  yeniden tasarımı (sekmeler alta taşındı, "parmağa yakın") — medium.com/my-games-company [K]
- Kamera rig örnekleri: github.com/plyoung/unity-cameras; OpenSAGE `TacticalView.cs`
  (RTS eğim kısıtı ±36°, π/5) — github.com/opensage/opensage [K]
- Low-poly okunurluk: silüet + sınırlı renk — rocketbrush.com/blog/low-poly-art-in-games [K]

Bulunamayan/erişilemeyen: Reddit BTD6 kamera tartışması (site kazınamadı),
Kingdom Rush ve Arknights için resmî kamera verisi (yok).

---

## 1. Oyun oyun gözlemler

### Kingdom Rush (Ironhide) [G]
- 2D boyalı, sabit **3/4 eğik** görünüm (zemin ~45–50° bakılmış gibi çizilir);
  tabletteki bölüm **tek ekrana sığar**, telefonda hafif kaydırma + iki parmak zoom.
- **Yapı yeri sabit "plot"lar** (büyük daire): dokunma hedefi bir hücre değil,
  ~1,5 kule genişliğinde bir alan. Mobil dokunmanın asıl sırrı bu.
- **Halka menü:** plot'a dokun → etrafında 4 kule ikonu + fiyat; ikona dokun →
  ikon onay işaretine döner ve **menzil önizlemesi** görünür; ikinci dokunuş inşa
  eder. Yanlış dokunma maliyeti sıfır. Yükseltme/satma aynı halka.
- Dalga erken çağırma düğmesi düşmanın **giriş noktasında**, bonus altın verir:
  "nereden gelecek" sorusunu oyuncu UI'dan değil haritadan öğrenir.
- Sıcak, el boyaması palet; düşmanın değeri zeminden ayrık; her kulenin silüeti farklı.

### Bloons TD 6 (Ninja Kiwi) [K]+[G]
- 3D modeller, **neredeyse tepeden** (~70–80°) sabit kamera, harita tek ekran;
  bazı haritalarda kamera eğik [K]. Kamera hareketi yok → kafa karışıklığı yok.
- Yatay ekran; sağda **liste panel**, kuleyi **sürükle-bırak**; bırakırken menzil
  dairesi ve geçersiz yer kırmızı. Yükseltme ayrı yan panel (3 yol).
- Tepeden bakış "3D oyun ama 2D gibi okunur" bilinçli tercih: oyuncu nesne
  konumunu ekrandaki görüntüye göre değerlendirir [K: Reddit başlığı].

### Arknights (Hypergryph) [G]
- Yatay, 3D sahne, **orta eğim** (~50–60°), dar perspektif, **sabit kamera**,
  bütün bölüm görünür. Izgara karoları belirgin.
- Operatör kartları **alt çubukta**; karta dokununca **oyun yavaşlar** (bullet
  time), yerleştirilebilir karolar vurgulanır, sürükle-bırak + yön kaydırma.
  Mobilde hassas yerleştirmenin en iyi çözümü: **zamanı yavaşlat + vurgula**.

### Rush Royale (MY.GAMES) [K]+[G]
- **Dikey**, sabit 2D tahta, bütün tahta görünür, kamera yok.
- Tek büyük "çağır" düğmesi **ekranın altında, başparmak bölgesinde**; birleştirme
  = sürükle. MY.GAMES sekmeleri "kullanışlı olsun" diye alta taşıdı [K].
- Ders: dikey ekranda **eylemler alt 1/3'te**, bilgi üst kenarda.

### Plants vs. Zombies (PopCap) [K]+[G]
- Yatay, şerit tabanlı, sabit kamera.
- İlk bölüm: **tek şerit, tek bitki, tek düşman türü**; her bölüm tek yeni şey
  ekler. Metin yok denecek kadar az; ok + parlayan hedef. Herkesin oynayabildiği
  tasarım [K: Game Wisdom].
- Güneş toplamak dokunma alışkanlığını ilk 10 saniyede kazandırır.

### Defense Grid (Hidden Path) [K]
- 2.5D/3D, serbest kamera + zoom. İmleç ekran ortasında sabit, harita altında kayar.
- **Can çubukları her şeyin üstünde** isteğe bağlı açık: patlama kalabalığında
  bile "bu dalgayı tutuyor muyum?" bir bakışta okunur.
- Kuleler birbirine benzese de **farklı atış animasyonu ve efekti** sayesinde
  karıştırılmaz.
- Yükseltme seçeneği üzerinde gezinirken **yeni menzil önizlemesi**.
- Zayıf nokta: 3D yükseklik farkında menzilin nereye yettiği belirsiz → bizim
  "oynanabilir hücre düz" kuralımız (spec §3) doğru.

### GitHub kamera rig örnekleri [K]
- `plyoung/unity-cameras`: odak noktası etrafında mesafe + eğim + yaw; bizim
  `CameraRigMath` yaklaşımıyla aynı.
- OpenSAGE `TacticalView`: eğim sabit varsayılan etrafında dar aralıkta
  sıkıştırılır (±π/5). RTS/TD'de **serbest eğim verilmez**, kademe/klamp yapılır.

---

## 2. Ortak dersler (Frontline'a çevrilmiş)

1. **Bütün harita (ya da neredeyse bütün) bir bakışta.** KR, BTD6, Arknights,
   Rush Royale, PvZ: dalga sırasında kamera hareketi gerektirmeyen kadraj. Bizim
   haritamız 20×44'e büyüyecek; tek ekrana sığmaz ama **Taktik kademe** sığmalı.
2. **Eğim 50–65° bandında**, aşırı tepeden değil (hacim kaybolur, "yapmacık"
   düz görünür), aşırı yandan değil (nesne arkası gizlenir). Dikey ekranda
   kamera kuzeye baktığı için yükseklik saklama etkisi y yönünde: 58° iyi denge.
3. **Dar FOV (25–35°)**: perspektif bozulması az, diorama hissi. Uzak tutmak FOV
   açmaktan iyidir.
4. **Dokunma hedefi hücre değil, "niyet" olmalı.** KR plot, Arknights vurgulu
   karo + bullet time. Tek hücre 48 dp'nin altına düşüyorsa yardım şart (§4).
5. **İki aşamalı inşa** (seç → önizleme → onay) mobilde yanlış dokunmayı sıfırlar.
6. **Eylem altta, bilgi üstte** (dikey ekran başparmak bölgesi).
7. **Can çubuğu/ikon katmanı** uzak kademede okunurluğu taşır (Defense Grid).

---

## 3. Kamera önerisi (gerekçeli)

- **FOV 30°** (35'ten): aynı genişlik için kamera ~%18 daha uzakta → daha az
  perspektif bozulması, kule tepeleri daha az "devrilir", diorama hissi.
- **Üç kademe, sürekli zoom yok** (spec'in iki kademesi bir yakın kademeyle
  genişler):
  - **Yakın (detay / hassas kurulum):** 9,5 hücre, eğim 52°. Bugünkü "dar" ile
    aynı genişlik, ama artık açılış kademesi **değil**.
  - **Oyun (VARSAYILAN, açılış):** **13 hücre**, eğim **58°**. Serhat'ın "daha
    uzak/geniş" isteği: bugünkü açılıştan %37 geniş.
  - **Taktik:** **20 hücre** (büyümüş haritanın tam genişliği), eğim **66°**.
    Dikeyde ~40–48 satır → 44 satırlık haritanın neredeyse tamamı.
- Kademe geçişi: iki parmak sıkıştır/aç bir kademe atlar; mesafe + eğim birlikte
  `SmoothDamp` 0,18 sn (spec'teki gibi). Fare tekerleği aynı.
- **Yaw:** 0° varsayılan, **±20°** sınır (±30'dan): dikey koridor okunmalı; 20°
  yine yan yüzleri ve kapı içini göstermeye yeter. Bırakınca **otomatik dönüş
  yok**; boş alana çift dokunma 0°'a döner (spec'teki gibi).
- **Sis ve far plane kademeye bağlı:** `fogStart = d·1,15`, `fogEnd = d·2,1`,
  `far = d·2,6`, `near = max(1, d·0,1)`; gölge mesafesi `d + 25`.
- **Kenar sınırı:** `overshoot` 2 hücre korunur; Taktik kademede yatay klamp
  devre dışı (harita genişliği = görüntü genişliği).
- **Odak satırı:** kadraj merkezi koridor ekseninin biraz altında; alt kenarda
  HUD için **1,5 hücre** boşluk (üs alt kenara yapışmasın — bugünkü ekran
  görüntülerinde üs alt çubuğun hemen üstünde, kırpılmış görünüyor).

---

## 4. Telefon ekranında okunabilirlik ve dokunma

Referans telefon: 1080×2340 px, ~411 dp genişlik (yaygın 6,4" Android) [H].

| Kademe | Hücre genişliği | px / hücre | dp / hücre | Orta birlik (0,6) px | Dokunma |
|---|---|---|---|---|---|
| Yakın 9,5 | 9,5 | 114 | 43 | 68 | Tek hücre ≈ 48 dp sınırında: doğrudan dokunma OK. |
| **Oyun 13** | 13 | 83 | 32 | 50 | 48 dp altı → **yardım gerekli**. |
| Taktik 20 | 20 | 54 | 21 | 32 | Kurulum yok; dokunma = o noktaya Oyun kademesinde odaklan. |

Kurallar:
- Birlik ekranda **≥ 40 px** olmalı → Oyun kademesi 50 px ✔; Taktik 32 px ✘ →
  Taktik'te birlik üstü **can çubuğu + tür ikonu** her zaman açık (Defense Grid
  dersi), birlik `Visual`'ı Taktik kademede %115 ölçeklenir (yalnız görünüm).
- **Oyun kademesinde kurulum yardımı:**
  1. Dokunulan nokta yerine **0,6 hücre yarıçapta en yakın geçerli kurulum
     hücresi** seçilir (fat-finger snap).
  2. Seçilen hücre büyük vurgu (hücreden %20 taşan parlak kare + menzil halkası).
  3. İnşa iki adımlı (§6); yanlış hücre seçildiyse başka yere dokunmak seçimi taşır.
  4. Sürükleyerek ince ayar: halka açıkken parmak sürüklenirse vurgu hücre hücre
     kayar (Arknights hissi). Bu sırada oyun **%25 hıza** yavaşlar (bullet time),
     menü kapanınca normale döner.
- Taktik kademede boş hücreye dokunma → kamera o noktaya **Oyun kademesinde**
  iner (0,25 sn), ikinci dokunuş seçer. Taktik = bakmak, Oyun = oynamak.

---

## 5. Yapı menüsü düzeni

| Seçenek | Örnek | Artı | Eksi | Frontline |
|---|---|---|---|---|
| Radyal / halka | Kingdom Rush | Eylem dokunulan yerde; göz hareketi yok; iki aşamalı onay doğal | Ekran kenarında taşar; 5+ seçenekte kalabalık | **SEÇİLDİ** (mevcut `RadialBuildMenu.cs`) |
| Liste/yan panel + sürükle | BTD6 | Çok kule; bilgi yoğun | Dikey ekranda haritayı kapatır | Hayır |
| Alt çubuk kart + sürükle | Arknights, Rush Royale | Başparmak bölgesi; kart görsel | Sürükle dokunma hedefini parmak örter | Gelecekte "taktik kart" mekaniği gelirse |

Önerilen halka düzeni (5 kule):
- Seçilen hücrenin **üstünde yarım yay** (180°), 5 ikon, yay yarıçapı **96 dp**
  (ikon merkezleri arası ≥ 64 dp). Altta değil üstte: parmak ikonları örtmesin.
- İkon **64 dp** (görsel 56 dp + 8 dp dokunma payı), aralık ≥ 8 dp [K: 48 dp min].
- İkon altında fiyat (14 sp, kalın); yetmeyen altın → ikon gri + fiyat kırmızı,
  dokununca hafif sallanma + "yetersiz" sesi (sessiz red değil).
- Hücre üst kenara 2 hücreden yakınsa yay **aşağı** döner; yan kenarda 90°'lik
  çeyrek yaya daralır.
- **Akış:** hücreye dokun → yay açılır (0,12 sn ölçek pop) + hücrede hayalet kule
  yok → ikona dokun: ikon onay (✓) olur, hücrede **hayalet kule + menzil halkası**
  → ✓'ye dokun: inşa (pop + toz + ses). Başka ikona dokunmak önizlemeyi değiştirir;
  boşa dokunmak kapatır.
- Mevcut kule seçilince aynı yay: **Yükselt** (fiyat + yeni menzil önizlemesi),
  **Sat** (geri dönüş tutarı), **Hedefleme** (en güçlü/en yakın/ilk). Yükselt iki
  dokunuş (KR/Defense Grid'deki "çift dokunuş = yükselt" hızı).
- HUD: üstte ince şerit (can, altın, dalga), **altta** başparmak bölgesinde
  duraklat / hız / erken dalga. Hepsi ≥ 56 dp. Bugünkü sol alt üç altın
  sekizgen düğme kalır ama koyu kahve panel diline geçer (görsel yön §10).

---

## 6. İlk 30 saniye — anlaşılırlık

PvZ ve KR dersi: **ilk dakikada tek yeni şey, metin yok, harita anlatsın.**

| Saniye | Ne olur | Nasıl |
|---|---|---|
| 0–3 | Kamera **Taktik** kademede açılır, üsten kuzey geçidine 2 sn kayar, **Oyun** kademesine iner. | Oyuncu "neyi koruyorum, nereden gelecek" sorusunu görerek öğrenir. |
| 3–8 | Geçitte kırmızı **kesik ok izi** koridor boyunca üsse kadar akar (düşman rotası). | Metin yok. |
| 8–15 | Koridora komşu en iyi kurulum hücresi **nabız atar**; tek kelime: "Dokun". | Elle seçilmiş ilk hücre (bölüm verisi). |
| 15–25 | Halkada yalnızca MG aktif (diğerleri kilitli siluet). Onay → kule pop + toz + ses. | Tek seçenek = karar yükü yok. |
| 25–30 | İlk dalga 3 yavaş piyade; ilk ölüm büyük geri bildirimle (§7) + altın "+10" uçar ve HUD'daki altına gider. | Ödül döngüsü kurulur. |

Ek kurallar:
- İlk 3 dalgada yeni kule türü her dalgada bir tane açılır.
- Üs vurulduğunda ilk seferinde kamera kısa süre kapıya kayar (0,4 sn) ve geri
  döner: "kapı = can" kuralı bir kez gösterilir.
- Başarısızlık ekranı neden kaybedildiğini tek görselle söyler (hangi koridordan
  kaç birlik geçti).

---

## 7. Vuruş geri bildirimi / "game feel"

Sayılar [K] kaynaklardan (hit-stop 40–80 ms, sarsıntı küçük başlayıp lineer
sönüm, ses perde varyasyonu ±%8) TD'ye ölçeklenmiştir: TD'de oyuncu tek bir
vuruşu kontrol etmez, **yüzlerce vuruş** olur → kişisel vuruşta küçük doz, büyük
olaylarda büyük doz.

| Olay | Hit-stop | Ekran sarsıntısı | Birlik tepkisi | Sayı / UI | Ses | Titreşim |
|---|---|---|---|---|---|---|
| MG mermisi isabet | yok | yok | 0,06 sn beyaz flaş (MPB yalnız süresince) | yok (kalabalık) | hafif "tık", perde ±%8, aynı anda ≤ 4 ses | yok |
| Keskin nişancı isabet | yok | yok | flaş + 0,1 hücre geri itme | hasar sayısı (büyük, sarı) | keskin çatlama | yok |
| Topçu patlaması | yok | **0,12 birim**, 0,18 sn lineer sönüm | alandaki birlikler ezilme 0,8/1,2 → yay | yok | bas "bum" + taş sesi | 15 ms hafif |
| Birlik ölümü | yok | yok | ölçek pop 1→1,2→0 (0,15 sn) + mor kıvılcım | "+altın" uçan sayı → HUD | "pat" + para şıngırtısı | yok |
| Kraliçe/boss ölümü | **80 ms** (yalnız simülasyon görünümü; UI ve sarsıntı devam eder) | 0,25 birim, 0,35 sn | büyük patlama + krater | "+altın" büyük | katmanlı patlama | 40 ms |
| Üs vuruluşu | **50 ms** | 0,18 birim, 0,25 sn | kapıda kırmızı flaş + taş parçası | can sayacı kırmızı pop + sarsıntı | metal çarpma + düşük "gong" | 30 ms |
| Kule inşa | yok | yok | yerden pop 0→1,08→1 (0,25 sn, ease-out-back) + toz | altın sayacı aşağı sayar | çekiç/kum torbası "tok" | 10 ms |
| Kule yükseltme | yok | yok | pop + 3 pirinç yıldız | — | yükselen 3 notalı ses | 10 ms |
| Dalga başı | yok | yok | geçitte toz + boru | "Dalga 3/15" ortada 1 sn | boru | yok |

Kurallar:
- Hit-stop **asla** UI'yi ve sarsıntıyı dondurmaz; ardışık iki hit-stop
  toplanmaz, uzun olan alınır [K].
- Sarsıntı kameranın konumuna değil `CameraRig` ofsetine eklenir (dokunma
  raycast'i bozulmasın); büyük olaylar arasında ≥ 0,3 sn.
- **Ayarlar:** "Ekran sarsıntısı" ve "Titreşim" aç/kapa + yoğunluk; flaş
  azaltma [K: erişilebilirlik].
- Hasar sayıları yalnızca keskin nişancı ve boss için; MG sayısı ekranı
  doldurur. Havuzlu, ≤ 12 aynı anda.
- Ses: aynı ses aynı karede en çok 4 kez; perde ±%8; uzaklıkla hafif düşüş
  (spec §6, `spatialBlend = 0`).

---

## 8. SOMUT ÖNERİ TABLOSU

| Parametre | Mevcut (spec 12-09) | **Öneri** | Not |
|---|---|---|---|
| Dikey FOV | 35° | **30°** | Uzak + az bozulma. |
| Kademe sayısı | 2 | **3** (Yakın / Oyun / Taktik) | Açılış = Oyun. |
| Yakın: genişlik / eğim | 9,5 / 55° | **9,5 hücre / 52°** | Hassas kurulum, detay. |
| **Oyun (varsayılan)**: genişlik / eğim | (açılış 9,5) | **13 hücre / 58°** | %37 daha geniş açılış. |
| Taktik: genişlik / eğim | 13 / 62° | **20 hücre / 66°** | Harita tam genişliği. |
| Mesafe d (9:16) | 26,8 / 36,7 | **31,5 / 43,1 / 66,3** | Yakın / Oyun / Taktik. |
| Mesafe d (9:19,5) | — | **38,4 / 52,6 / 80,9** | Modern telefon oranı; aspect'e göre hesaplanır. |
| Görünen satır (9:19,5) | ~22 / ~30 | **27 / 34 / 48** | 44 satırlık harita Taktik'te tamamen. |
| px / hücre (1080 px) | 114 / 83 | **114 / 83 / 54** | |
| dp / hücre (411 dp) | 43 / 32 | **43 / 32 / 21** | Oyun'da snap + iki aşamalı inşa şart. |
| Yaw | 0°, ±30° | **0°, ±20°**, çift dokunma sıfırlar | |
| Near / far | 1 / 90 | **max(1, 0,1·d) / 2,6·d** | Kademeye bağlı. |
| Sis başla / bitir | 36 / 78 sabit | **1,15·d / 2,1·d**, renk `#cfd5c6` | Görsel yön §6. |
| Gölge mesafesi | 45 | **d + 25** | |
| Geçiş | SmoothDamp 0,18 sn | aynı | |
| Alt HUD boşluğu | yok (üs kırpılıyor) | **1,5 hücre** odak ofseti | |
| Yapı menüsü | radyal | **Radyal yarım yay, hücrenin üstünde, 5 ikon, yay r = 96 dp, kenarda döner** | KR deseni, iki aşamalı onay. |
| Menü ikonu | — | **64 dp** (min 48), aralık ≥ 8 dp | Apple 44 pt / Android 48 dp. |
| HUD düğmeleri | ~56 dp | **≥ 56 dp**, alt başparmak bölgesi | |
| Hücre seçimi | doğrudan | **0,6 hücre snap + vurgu + sürükleyerek ince ayar, seçimde oyun %25 hız** | Oyun kademesinde 32 dp hücre. |
| Taktik kademede dokunma | — | O noktaya Oyun kademesinde odaklan | Taktik = bak, Oyun = oyna. |
| Taktik okunurluk | — | Can çubuğu + tür ikonu her zaman; birlik görünümü %115 | Birlik 32 px. |
| Açılış sinematiği | yok | Taktik → geçide kaydır → Oyun (≈3 sn), atlanabilir | İlk 30 sn §6. |

## 9. Spec'e etkisi

- Spec 2026-12-09 §2 tablosu bu tabloyla güncellenmeli (Serhat onayından sonra).
- `CameraRigMath` saf fonksiyonları zaten genişlik→mesafe hesaplıyor; kademe
  dizisi `{(9.5,52),(13,58),(20,66)}` ve sis/far çarpanları parametre olur.
  `CameraRigMathTests`'e 3. kademe ve 9:19,5 oranı vakası eklenir.
- `TowerPlacer`/`GridPick`: 0,6 hücre snap saf fonksiyon (`GridPick.NearestBuildable`)
  + test. `RadialBuildMenu`: yay yönü/kenar dönüşü + iki aşamalı onay.
- Hepsi görünüm katmanı; `Assets/Frontline/Core` değişmez (bullet time =
  `Time.timeScale`, Core zaman ölçeğini zaten dışarıdan alıyorsa; almıyorsa ayrı
  karar).

## Açık noktalar (Serhat'ın kararı)

1. Üç kademe mi, iki kademe (Oyun 13 + Taktik 20) mi? Yakın kademe yalnız
   ayarlardan mı açılsın?
2. Seçim sırasında oyunu %25'e yavaşlatma (bullet time) roguelike temposuna
   uygun mu?
3. Açılış kamera kayması her bölümde mi, yalnız ilk run'da mı?
4. Hasar sayıları tamamen kapalı mı (yalnız boss) yoksa ayarlardan açılabilir mi?
