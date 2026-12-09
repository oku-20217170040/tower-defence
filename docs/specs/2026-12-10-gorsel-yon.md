# Görsel Yön — "Vadi Karakolu" — 10 Aralık 2026

**Durum:** Taslak, Serhat onayı bekliyor. Yalnızca belge; kod/asset değişmedi.
**Üst belge:** `docs/specs/2026-12-09-3d-dunya-tasarimi.md` (3D spec). Bu belge
onun §4 "Stil" bölümünün yerine geçer; koordinat, boru hattı, aşama planı aynen kalır.
**Kaynak şikâyet (Serhat):** "Oyun yapmacık; düşman/kule/renk/grafik uyumsuz,
özellikle üs berbat ve yapmacık; bütün bir HİSSİYAT istiyorum."
**Eş belge:** `docs/notes/2026-12-10-kamera-ve-ui-arastirmasi.md` (kamera, UI, game feel).

---

## 0. Teşhis — neden "yapmacık" duruyor

Ekran görüntüleri (`Assets/Screenshots/play_before.png`, `2026-11-11_yeni_us.png`,
`2026-11-11_birlikler.png`, `2026-11-11_yeni_set_genis.png`,
`screenshot-20261209-12445x.png`) ve `palette_data.py` / `base.py` /
`fl_lib.ALIAS3D` okunarak çıkarıldı. Not: 3D FBX'lerin oyun içi render'ı
henüz yok; 3D modeller hakkındaki yargılar aynı üretici fonksiyonlardan
(2D render'lar + kod) çıkarılmıştır.

| # | Sorun | Kanıt | Etki |
|---|---|---|---|
| T1 | **Üç ayrı dünya aynı ekranda.** Doğa (çizgi film çayır), oyuncu (bilimkurgu askerî: zırh plakası, sarı-siyah tehlike şeridi, parlayan sarı "çekirdek"), düşman (mor robot araçlar). Ortak bir "nerede, ne zaman" hikâyesi yok. | `base.py`: `core #ffe27a`, `hazard` şerit, `mast`, cıvatalar; çayır/çiçek doğa paleti | En büyük "yapmacık" kaynağı. |
| T2 | **Üs bir nesne, bir yer değil.** Sekizgen metal kutu + çember yol; zemine oturmuyor, vadiyle ilişkisi yok, simetrik bir ikon gibi. Kapı 0,47 hücre yüksek — birlik 0,6 hücre: **birlik kapıdan sığmıyor.** | `base.py` `LEAF_H = 0.467`, `units.py` yükseklik tavanı 0,6 | Ölçek yalanı göze takılır. |
| T3 | **Kapı kameraya arkasını dönüyor.** Kamera güneyden kuzeye bakıyor, kapı kuzey yüzde → oyuncu kapıyı, birliğin girişini ve hasar anını göremiyor; gördüğü yüz üssün arkası. | spec §2 `forward = (0, cos e, sin e)`, `BaseGateGeometry.DoorUp = +1` | Oyunun ana olayı (kapıdan giriş = hasar) görünmez. |
| T4 | **Oyuncu rengi çimenle aynı.** `olive`/`armor` (H 80–85°, S 55–60, L* 45–60) ile `grass` (H 94°, S 64, L* 65) neredeyse aynı ton ve değer: kule kaidesi ve üs çayırda kamufle oluyor. | HSV analizi (§2.4) | Kuleler "yapıştırılmış" duruyor. |
| T5 | **Düşman koridorda değer kontrastı vermiyor.** `foe` L* 43 ↔ `dirt` L* 49: yalnızca ton farkı var, değer farkı yok. | HSV analizi | Telefonda birlik çamurda kaybolur. |
| T6 | **Çimen en doygun renk.** `grass` S 64 — sahnenin en geniş yüzeyi en bağıran renk; odak (birlik, kule, efekt) ile yarışıyor. | palet | "Oyuncak/plastik" hissi. |
| T7 | **Işık kameranın arkasından değil karşısından.** Güneş kuzeybatıdan geliyor (`LookRotation(0.45,-0.45,0.8)`): kameraya bakan güney yüzler gölge bandında. Görünen yüzlerin çoğu karanlık → form okunmuyor, düz görünüyor. | `FrontlineSandboxSceneBuilder.cs:96` | Hacim hissi yok. |
| T8 | **32 hücrelik palet dar.** `foe_light → steel_light` eşleniyor: düşmanın açık tonu oyuncunun çeliğine dönüşüyor; `armor/pave/core` hepsi başka anahtara katlanıyor. Taraf ayrımı 3D'de bulanıklaşıyor. | `fl_lib.ALIAS3D` | Renk dili 2D'deki kadar bile tutarlı değil. |
| T9 | **Arazi shader'ı bozuk görünüyor** (kırmızı-mor gürültü). | `screenshot-20261209-124457/124554.png` | Model sorunu değil ama her şeyin önünde; önce bu düzelmeli. |
| T10 | **Şekil dili karışık.** Kuleler/üs: sekizgen, cıvatalı, makine; doğa: yuvarlak, organik; düşman: yuvarlak köşeli kutu. Ortak bir "köşe yarıçapı / pah" kuralı yok. | modeller | Parçalar farklı setlerden gelmiş gibi. |

**Sonuç:** Sorun tek tek modellerin kalitesinden çok **ortak hikâye, ortak renk
rolleri, ortak ışık ve ortak ölçek** eksikliği. Aşağıdaki görsel dil bu dördünü
sabitler; sonra en çok ihlal eden modelden başlayarak yeniden yapılır (§10).

---

## 1. Tek görsel dil

**Tema cümlesi:** *"Alp vadisinde, taş-ahşap-kum torbasından elle kurulmuş bir
sahra karakolu; kuzey geçidinden inen mor metal sürüye karşı."*

- **Dönem/malzeme:** 1930–40'lar dizelpunk havası. Oyuncu tarafı = **taş, ahşap,
  kanvas, kum torbası, boyalı çelik, pirinç** (insan eli, sıcak). Düşman tarafı =
  **pürüzsüz mor-lacivert metal + turuncu ışık** (yabancı, soğuk). Bilimkurgu
  "plaka + cıvata + tehlike şeridi" dili oyuncu tarafından **kaldırılır**.
- **Hissiyat referansı:** Kingdom Rush (sıcak, el yapımı, okunaklı), Bad North
  (sis + doğal kıyı + az renk), Townscaper / Islanders (diorama hissi, yumuşak
  ışık), Arknights (3D ama fazla eğik değil, düz okunur ızgara).
- **Şekil dili (tek kural seti):**
  - Oyuncu yapıları: **dikdörtgen + yuvarlatılmış pah** (pah = kısa kenarın %8'i),
    hafif konik duvarlar (alt geniş), sivri/konik çatılar. Kusursuz simetri yok:
    her yapıda 1 asimetrik detay (yan çadır, sarkık kanvas, yığılmış sandık).
  - Düşman: **kapsül/yumurta + sivri uç**; hiç dik köşe yok; göz/ışık hep önde.
  - Doğa: yuvarlak kümeler, düşük köşe sayısı, hafif titreme (jitter 0,08–0,12).
- **Detay yoğunluğu kuralı:** Bir nesnede renk alanı sayısı ≤ 4 (gövde, ikincil,
  vurgu, kontur). Vurgu rengi nesne yüzeyinin ≤ %5'i.

---

## 2. Ortak palet

### 2.1 Renk rolleri (her rengin bir görevi var)

| Rol | Ton | Doygunluk (HSV S) | Değer (L*) | Not |
|---|---|---|---|---|
| **Zemin** (arazi, yol, dağ) | sıcak toprak/yosun yeşili | **25–45** | 40–70 | En geniş alan → en sakin. |
| **Doğa dekor** (ağaç, çalı, kaya) | zeminle aynı aile | 30–50 | 30–65 | Zeminden ±10 L* fark; çiçekler tek doygun nokta. |
| **Oyuncu yapıları** (kule, üs) | taş grisi, ahşap kahve, kanvas zeytin-haki, **kiremit kırmızısı** | 10–45 | 30–80 | Çimenle ton farkı ≥ 25° **veya** değer farkı ≥ 15 L*. |
| **Oyuncu vurgusu** (bayrak, çatı, menzil, seçim) | **kiremit/kırmızı + pirinç** | 50–70 | 45–70 | Taraf rengi = sıcak. |
| **Düşman** | mor-lacivert (H 235–250) | 40–55 | gövde **25–40** | Zeminden en az 15 L* daha koyu. |
| **Düşman vurgusu** (göz, ışık) | turuncu (H 20–30) | 75–90 | 65–80 | Düşmanda tek doygun nokta. |
| **Efekt** (ateş, çakma, isabet) | sarı-beyaz → turuncu | 80–100 | 80–98 | Sahnede **en parlak** değerler yalnızca efekte ait. |
| **UI** | koyu kahve panel + krem yazı + pirinç | — | — | Dünyadaki pirinçle aynı aile. |

**Altın kurallar:**
1. Sahnede en doygun 3 şey: efekt > düşman gözü > oyuncu vurgusu. Çimen asla.
2. Değer sırası (koyudan açığa): kontur < düşman gövdesi < gölgedeki zemin <
   kule/üs gövdesi ≈ ışıkta zemin < yol < efekt.
3. Saf siyah/beyaz yok: kontur sıcak koyu kahve, en açık ton krem.
4. Gölgeler griye değil **mavi-mora** kayar (ton kaydırma, §3).

### 2.2 Yeni palet (hex) — `palette_data.py` önerisi

`TEX_ORDER` sırası **değişmez**; aynı anahtarların **değeri** değişir (UV hücreye
bağlı, renge değil → yeniden export'ta sorun yok). Yeni anahtarlar sona eklenir
ve doku **64×1**'e büyür (§2.3).

**Zemin ve doğa (mevcut anahtarlar, yeni değer):**

| Anahtar | Eski | **Yeni** | Neden |
|---|---|---|---|
| `grass` | `#6fae3e` | **`#7e9f4e`** | S 64→51, sarıya hafif kayık, "yaz sonu" çayır. |
| `grass_dark` | `#4d8a31` | **`#5c7f3c`** | |
| `grass_light` | `#98cc52` | **`#a3bb68`** | |
| `dirt` (koridor) | `#8f6f48` | **`#b0946a`** | L* 49→63: düşman (L* ≤ 40) üzerinde net okunur. |
| `dirt_dark` | `#5f472e` | **`#86694a`** | Koridor kenarı / tekerlek izi. |
| `stone` | `#8b929a` | **`#9a958c`** | Soğuk griden sıcak kireç taşına. |
| `stone_light` | `#b7bdc3` | **`#c9c2b4`** | |
| `stone_dark` | `#666d76` | **`#6e6a63`** | |
| `water` | `#3f8fb8` | **`#4f93a8`** | S 66→53, gökyüzüyle aynı aile. |
| `water_deep` | `#2a6590` | **`#2f6377`** | |
| `bark` | `#6b4a2e` | **`#6a4b33`** | (aynı kalabilir) |
| `leaf` | `#57a046` | **`#5f8f46`** | Çimenden 1 adım koyu, daha az doygun. |
| `leaf_dark` | `#3c7a3c` | **`#41683a`** | |
| `leaf_light` | `#8acb5c` | **`#93b562`** | |
| `flower_a` | `#e8564a` | `#d9594c` | Doğadaki tek doygun nokta, küçük alan. |
| `flower_b` | `#f2d03b` | `#e8c74f` | |
| `snow` | `#f1f5f9` | `#eef0ea` | Krem beyaz. |
| `pit` | `#33291f` | `#3b2f25` | |
| `outline` | `#1b1d21` | **`#2b221c`** | Sıcak koyu kahve; "illüstrasyon" konturu. |

**Oyuncu tarafı (mevcut anahtarların yeni anlamı):**

| Anahtar | Eski | **Yeni** | Yeni anlam |
|---|---|---|---|
| `steel_dark` | `#3b4148` | `#3e4246` | Namlu, demir bant (az alan). |
| `steel_mid` | `#6f7a84` | `#6d7177` | Boyalı çelik taret. |
| `steel_light` | `#aab4bd` | `#b3b3ad` | Aşınmış kenar. |
| `gunmetal` | `#4c535c` | `#4f5154` | |
| `olive` | `#6f8f3a` | **`#8a8458`** | **Kanvas/haki**: çimenden ton ≥ 30° uzak, S 36. |
| `olive_dark` | `#4f6a2a` | **`#625e3d`** | |
| `olive_light` | `#93b455` | **`#b0a878`** | |
| `brass` | `#c9973a` | `#c49a4a` | Oyuncu vurgusu (ikincil). |
| `hazard` | `#f2c230` | **`#e3b23c`** | Yalnızca efekt/UI uyarısı; **modellerde şerit olarak kullanılmaz.** |
| `rubber` | `#23262a` | `#2a2725` | Lastik, kapı geçidi karanlığı. |

**Düşman (mevcut + taşınan):**

| Anahtar | Eski | **Yeni** | Not |
|---|---|---|---|
| `foe` | `#5a5fa8` | **`#4b4f93`** | L* 43→36: açık koridorda net. |
| `foe_dark` | `#3a3d75` | **`#2f3163`** | |
| `foe_eye` | `#ff8a3d` | `#ff8a3d` | Aynı (tek doygun nokta). |

**Yeni anahtarlar (32–47, `TEX_ORDER` sonuna):**

| İndeks | Anahtar | Hex | Kullanım |
|---|---|---|---|
| 32 | `foe_light` | `#7d82c9` | Düşman üst yüzey/kabin (artık `steel_light`'a katlanmaz). |
| 33 | `foe_glow` | `#ffc58a` | Kraliçe çekirdeği, düşman motor ışığı. |
| 34 | `roof` | `#a8503d` | **Oyuncu taraf rengi**: kiremit çatı, bayrak. |
| 35 | `roof_dark` | `#7a3a2f` | |
| 36 | `timber` | `#8c6a45` | Kesilmiş ahşap (kalas, palisat, kapı). |
| 37 | `timber_dark` | `#5e4630` | |
| 38 | `canvas` | `#cbbf98` | Çadır, kum torbası açık yüz. |
| 39 | `sandbag` | `#a6966c` | Kum torbası. |
| 40 | `plaster` | `#d8cdb4` | Badanalı sıva (kule içi, ev duvarı). |
| 41 | `cobble` | `#8a8174` | Üs yolu, avlu taşı. |
| 42 | `fire_core` | `#fff1c2` | Efekt en parlak. |
| 43 | `fire_mid` | `#ffb03a` | |
| 44 | `fire_out` | `#e0582a` | |
| 45 | `smoke` | `#8f8a84` | Duman, toz. |
| 46 | `cold_mid` | `#86cfe8` | Zaman Bozulması efekti. |
| 47 | `banner` | `#c44536` | Bayrak kumaşı (roof'tan 1 adım doygun). |
| 48–63 | `RESERVED_*` | — | Gelecek. |

`ALIAS3D` küçülür: `armor→olive`, `pave→cobble`, `core→brass` (çekirdek kalkıyor),
`gate→rubber`, `foe_light/foe_glow` artık kendi hücresinde.

**Kar teması (`SNOW`):** aynı mantık; yeni anahtarlar için `roof` ve `banner`
değişmez (karda taraf rengi daha da öne çıkar), `canvas/sandbag` %10 açılır.

### 2.3 Doku boyutu

`palette.png` 32×1 → **64×1** (point filtre, mip yok, sRGB). `bake_palette_uv`
`u = (i + 0.5) / 64` yazar → **bütün FBX'ler yeniden export edilmeli** (zaten §10
gereği yeniden üretiliyor). Unity `FrontlinePalette` vb. sabitler 64'e güncellenir.

### 2.4 Kontrol kuralı (otomatik, `palette_tex.py`'ye eklenecek test)

Script her çalıştığında şu kontrolleri yapsın, ihlalde hata versin:
- `grass` S ≤ 55; `grass` ile `olive` arasında ton farkı ≥ 25° veya |ΔL*| ≥ 15.
- `dirt` L* − `foe` L* ≥ 15; `grass` L* − `foe` L* ≥ 15.
- `fire_core` L* en yüksek değer; hiçbir zemin/doğa anahtarı L* > 80 değil
  (`snow` hariç).

---

## 3. Işık, gölge, toon bantları

| Parametre | Mevcut | **Yeni** | Neden |
|---|---|---|---|
| Güneş yönü | kuzeybatıdan (`0.45,-0.45,0.8`) | **batı-güneybatıdan**, yükseklik ~50°: `LookRotation(new Vector3(0.55f, 0.35f, 0.76f).normalized, Vector3.back)` | Kameraya bakan güney ve batı yüzler aydınlık; doğu yüzler gölgede → görünen her nesnede 3 farklı değer = hacim. Gölge kuzeydoğuya, kameradan görünür yana düşer. |
| Güneş rengi | `(1, .97, .9)` | `#fff0d6` (sıcak öğleden sonra), yoğunluk 1,1 | |
| Ortam ışığı | tek renk | **Gradient**: gök `#b9d3e0`, ufuk `#d9d2bd`, yer `#7d7356` | Gölgeler mavi tavana, alt yüzler sıcak sekmeye. |
| Toon bant | 4 bant, seviyeler 0.50/0.74/1.00/1.22 | **3 bant + kenar ışığı**: 0.62 / 0.84 / 1.00; eşikler 0.18 / 0.55 | 1.22 parlatma doygun renkleri patlatıyordu; 3 bant mobilde daha temiz okunur. |
| Gölge tonu | siyaha çarpım | **`_ShadowTint #6c74a0`** ile çarpım (gölge bandı = renk × tint) | Gölge mavi-mora kayar → "boyanmış" his. |
| Kenar ışığı (rim) | yok | Fresnel > 0.65 ise +0.12, yalnız **birlik ve kule** (`_RIM` anahtarı yerine malzeme sabiti; SRP Batcher dostu) | Birlik zeminden ayrılır. |
| Alınan gölge gücü | 0.85 | **0.55**, gölge rengi `_ShadowTint` | Kara delik gölge yerine renkli gölge. |
| Gölge haritası | 1024, 1 cascade, mesafe 45 | 1024, 1 cascade, **mesafe = kademe d + 25** (§kamera notu) | Geniş kademede gölge kopmasın. |
| Temas gölgesi | yok | Her birlik/kule altında **blob decal** (yumuşak koyu elips, alfa 0.35, renk `#3b3328`) | "Yere basıyor" hissi; gerçek gölge düşük açıda kaybolsa bile. |

Arazi shader'ı aynı 3 bandı ve aynı `_ShadowTint`'i kullanır (ayrı shader ama aynı
sabitler; tek `ToonGlobals` global vektörü ile `Shader.SetGlobalVector`).

---

## 4. Kontur

| Nesne | Kalınlık (birim = hücre) | Renk |
|---|---|---|
| Birlik | **0.020** | `outline #2b221c` |
| Kule kaide + taret | **0.022** | aynı |
| Üs | **0.026** (büyük nesne, aynı ekran kalınlığı için biraz kalın) | aynı |
| Ağaç, büyük kaya | 0.018 | aynı |
| Çalı, küçük kaya | 0.012 | aynı |
| Çiçek, çimen, krater, dağ, uçurum, arazi, su | **yok** | — |

- Ekran karşılığı: Oyun kademesinde (13 hücre, 1080 px) 1 hücre ≈ 83 px →
  0,022 ≈ 1,8 px; Taktik kademede ≈ 1,2 px. Daha incesi kırılır, kalını
  "çıkartma" gibi durur.
- Dağ/uçurum konturu **kaldırılır**: uzaktaki şeyin konturu olmaz, sisle kaybolur
  (hava perspektifi). Bugün 0.03 → 0.
- Kontur kabuğu sert köşede kopuyorsa: kabukta yumuşatılmış normal (spec §8
  aynen).

---

## 5. Arazi dokusu ve tonları

**Prensip:** zemin "harita" değil "yer" olmalı; ama oynanabilirlik okunur kalır.

| Bölge | Ana ton | Varyasyon | Kenar |
|---|---|---|---|
| Kurulum şeridi (çayır) | `grass` | Düşük frekans leke (3–5 hücre ölçek) `grass_dark`/`grass_light` %20'şer; **hücre ızgarası çizgisi yok**, yalnızca kurulum modunda ince açık ızgara bindirmesi (alfa 0.15) | Koridora doğru 0,3 hücrelik `grass_dark` şerit (çiğnenmiş çimen) |
| Koridor (patika) | `dirt` | İki tekerlek izi `dirt_dark` (koridor ekseni boyunca, 0,15 genişlik), seyrek çakıl noktası `stone` | Şev: 0,2 hücre, `dirt_dark` |
| Blocked tepecik | `grass_dark` → tepede `stone` | Yükseklik 0,4–1,6 ile tona geçiş | — |
| Üs çevresi | `cobble` | Yol: taş döşeme dokusu (iki tonlu), avlu daha açık | Yol kenarı küçük taş sırası (dekor) |
| Etek / dağ | alt `grass_dark` → orta `stone_dark` → tepe `stone_light` (karlı tepede `snow`) | Yükseklikle; **sisle karışır** | — |
| Dere/gölet | `water` → `water_deep` | Kıyı köpüğü `stone_light` | Kıyıda `dirt` kum şeridi |

- Arazi vertex color + palet UV'si (spec §3) kalır; gürültü **değer** değil
  **ton** değiştirir (aynı aileden iki komşu anahtar arasında).
- Keşif izi (`_ReconTex`) şeridi çayırdan hafif sarıya çalar (`grass_light`'a
  karışım) — kırmızı/mor **değil**.
- **T9 önce düzeltilir:** son ekran görüntülerindeki kırmızı-mor gürültü, arazi
  shader'ının palet dokusunu yanlış örneklemesi (filtre/mip/UV taşması veya
  `_ReconTex` kanal karışması) olasılığı yüksek; bu belgenin kapsamı dışında ama
  §10 sırasının sıfırıncı maddesi.

---

## 6. Gökyüzü ve sis

- **Gökyüzü:** düz renk değil, kameraya bağlı **dikey gradyan** (ucuz tam ekran
  quad veya skybox gradient): üst `#9fc3d6`, ufuk `#d6d8c8`. Portrede ufuk nadiren
  görünür; yine de kenar yaw'da çıkarsa çirkin düz mavi görünmesin.
- **Sis:** doğrusal, renk = ufuk rengi `#cfd5c6` (bugünkü `#a8ccdb` fazla mavi ve
  doygun). Mesafeler **kademeye bağlı** (kamera notu): `start = d × 1.15`,
  `end = d × 2.1`. Amaç: dağ eteği ve haritanın uzak (kuzey) ucu hafif
  kaybolsun → derinlik + "geçitten gelen tehlike" hissi.
- **Yükseklik sisi (isteğe bağlı, Aşama 8 sonrası):** vadi tabanında ince sabah
  pusu yalnızca etek bölgesinde (arazi shader'ında yükseklik < 0 ve ızgara dışı).
- **Bulut gölgesi:** arazi shader'ında yavaş kayan düşük frekans gürültü, değer
  çarpanı 0.92–1.0. Ucuz, ama "canlı dünya" hissini en çok veren tek şey.

---

## 7. Parçacık ve vuruş efektleri

Ortak kurallar:
- Efektler sahnenin **en parlak** değerleri; şekil dili = **yuvarlak, şişkin,
  low-poly**, gerçekçi duman yok. Hepsi palet dokusu + tek malzeme (kontursuz,
  ışıksız varyant: `_UNLIT` malzeme sabiti).
- Ömür kısa: isabet ≤ 0,25 sn, toz ≤ 0,6 sn, patlama ≤ 0,5 sn. Ekranda aynı anda
  ≤ 40 efekt parçası (havuz).
- Renk sırası: çekirdek `fire_core` → orta `fire_mid` → dış `fire_out` →
  sönerken `smoke`. Düşman ölümü: mor kıvılcım (`foe_light`) + turuncu çekirdek
  (göz rengi) — oyuncu ateşiyle karışmaz.

| Olay | Efekt | Boyut (hücre) |
|---|---|---|
| MG atış | Namlu çakması yıldız kartı 0,05 sn + iz çizgisi `fire_mid` | çakma 0,35 |
| Topçu atış | Büyük çakma + namlu dumanı halkası (`smoke`) + mermi yayı | çakma 0,5, duman 0,6 |
| Keskin nişancı | İnce beyaz-sarı ışın, 0,08 sn | — |
| İsabet (küçük) | 4–6 kıvılcım + beyaz flaş birliğin üstünde | 0,3 |
| İsabet (top) | Şişkin patlama küresi (3 kademe renk) + toz halkası + krater çıkartması | 0,9 |
| Birlik ölümü | Ölçek pop (1→1.2→0, 0,15 sn) + mor kıvılcım + duman topağı | 0,7 |
| Kule kurulum | Yerden yükselme (0→1.08→1, 0,25 sn, ease-out-back) + toz halkası `dust` | 1,2 |
| Kule yükseltme | Aynı pop + 3 pirinç yıldız yukarı | 1,0 |
| Üs vuruluşu | Kapıda kırmızı flaş, taş parçaları, **bayrak sarsıntısı**, üs `Visual`'ı 0,15 sn sarsıntı | 1,5 |
| Üs hasar durumu | HP < %66: iç kaleden duman; < %33: bir kule çatısında alev (`crater_flame` yeniden kullanımı) | — |
| Zaman Bozulması | `cold_mid` yarı saydam değil **opak halka + kar taneleri** (overdraw yok) | menzil |
| Radar | Zemine yatık halka dalgası `steel_light` | menzil |

Ayrıntılı zamanlamalar (hit-stop, sarsıntı) eş belgede: kamera-ve-UI notu §6.

---

## 8. Birlik–kule–üs uyumu: ölçek tablosu

**Kural:** 1 hücre ≈ 4 m kabulü ile **gerçek dünya oranı korunur, stilizasyon
yalnızca kalınlıkta** (kalın direk, iri kafa) yapılır. Bugünkü en büyük ihlal:
kapı birlikten alçak (T2).

Yükseklik = zemin (z=0) üstü, kontur dahil. Genişlik = taban ayak izi (en geniş
eksen).

| Nesne | Genişlik | Yükseklik | Gerçek karşılık | Not |
|---|---|---|---|---|
| Kum torbası, sandık | 0,15–0,25 | 0,10–0,20 | 0,6–1 m | Ölçek ipucu (çevrede bolca). |
| **Birlik — küçük** (scout, flyer gövdesi) | 0,45–0,50 | 0,30–0,40 | ~2 m araç | |
| **Birlik — orta** (infantry, soldier, blind, brood) | 0,55–0,65 | 0,40–0,55 | ~2,5 m araç | Bugünkü tavan 0,6/0,7 uygun. |
| Flyer uçuş yüksekliği | — | gövde altı 0,7–0,9 | — | Altında blob gölge (konumu okutur). |
| **Kraliçe** | 1,0–1,1 | 0,85–0,95 | ~4 m | Kapıda görünüm ölçeği 0,7'ye iner (§9.5). |
| **Kule kaidesi** | 0,85–0,90 | 0,30–0,36 | kum torbası/taş platform | Hücreden taşmaz (komşuyu kapatmasın). |
| **Kule toplam** (kaide+taret) | 0,9 | L1 0,9 · L2 1,1 · L3 1,3 (tavan 1,4) | 4–5 m | Seviye boyla okunur. |
| Ağaç (koridor komşusu) | 0,8 | ≤ 1,1 | | Birliği saklamaz. |
| Ağaç (normal) | 1,0–1,2 | 1,3–1,6 | | |
| Çam (yalnızca etek) | 1,0 | 1,8–2,4 | | Etekte tavan kalkar (oynanış yok). |
| Kaya | 0,3–0,9 | 0,2–0,9 | | |
| **Üs — gövde** | 2,5 × 2,2 | sur 0,75 | 3 m sur | §9. |
| **Üs — kapı kuleleri** | ⌀ 0,44 | 1,45 (çatı ucu 1,85) | 6–7 m | |
| **Üs — kapı açıklığı** | **0,72** | **0,95** | 2,9 × 3,8 m | Bütün orta birlikler geçer; kraliçe ölçek hilesiyle (§9.5). |
| **Üs — iç kale** | 0,75 × 0,75 | 1,6 (çatı 2,0, bayrak 2,5) | 8 m | Haritanın tek "landmark"ı. |

Oran özeti: birlik : kule : üs (yükseklik) ≈ **1 : 2,4 : 4,5**. Bugün kule 1,4
tavanı ile birlik 0,6 arasındaki oran (2,3) korunur; üs ölçeğe **dahil edilir**
(bugün üs, kule ile aynı boyda bir ikon).

---

## 9. ÜS — sıfırdan doğal konsept: "Vadi Karakolu"

### 9.1 Fikir

Vadi tabanında, koridorun bittiği yerde, taş temelli ahşap-taş bir **at nalı
karakol**. Yüksek ve kalın tarafı **kuzeye** (düşmana) bakar; kapı oradadır.
Güneye (kameraya) doğru surlar **alçalır** ve güney tarafı alçak kum torbası +
palisat ile kapanır → kamera avlunun içini, iç kaleyi ve kapının **iç yüzünü**
görür. Bu, T3'ün (kapı arkada) çözümüdür: dış yüzü göremesek bile kapının içten
açılışını, avluya giren birliği ve hasar anını görürüz.

Kapı mekanizması: **parmaklıklı kapı (portcullis)** — dikey kayar. Açılınca
kapı evinin çatısının üstünden **yukarı çıkar** → güneyden bakan kamerada bile
"kapı açıldı" sinyali net görünür. (Yedek: iki kanatlı ahşap kapı; §9.5.)

Karakolu vadiye oturtan şey: **höyük/platform** (taş kaplamalı toprak set) +
çevresinde dökülmüş taşlar, iki yanında çalı/çam, arkasında (güneyde) etek dağı.
Üs bir ikon değil, haritanın parçası.

### 9.2 Koordinat sözleşmesi (değişmez)

- Origin = yapının zemin merkezi = üs hücresi + `CenterUp` (0, 1,2). 1 birim =
  1 hücre, kuzey +Y, yukarı +Z (Blender).
- `Door` boş objesi = **(0, 1,0, 0)** (`BaseGateGeometry.DoorUp`).
  `BaseGateAlignmentTests` ≤ 0,05 hücre — değişmez.
- `Inside` = (0, 0,62): birlik burada kaybolur → bu nokta kapı geçidinin içinde,
  avluya açılan karanlıkta olmalı (geçit derinliği 0,38: y 0,62–1,0).
- Halka yol merkez elipsi `RoadX = 1,628`, `RoadY = 1,475`, yarı genişlik
  ~0,26 → **yolun iç kenarı ≈ (1,37 × 1,24)**. Yapı (kapı önü hariç) bu elipsin
  **0,10 içinde** kalır: x ≤ 1,27, y ≤ 1,14. Rezerv elips (`ReserveFactor` 1,25)
  ≈ 2,03 × 1,84: dekor (çalı/taş) bu bandın içine konabilir, kule kurulamaz.
- **`BaseGateGeometry.cs` DEĞİŞMEZ.** Değişen yalnızca `base.py` sabitleri
  (`LEAF_*`, `HINGE`, `S3` kaldırılır) ve görünüm tarafındaki kapı animasyonu
  (`HomeBaseView`/kapı bileşeni: dönme yerine dikey kayma).

### 9.3 Parça listesi

Ölçüler hücre; konum yapı origin'ine göre (x, y, z-taban). Renk = palet anahtarı.

| # | Parça | Biçim | Boyut | Konum | Renk | Üçgen |
|---|---|---|---|---|---|---|
| 1 | **Höyük** (taş kaplı toprak set) | Elips, kenarı 35° şev, üstü düz; şev yüzü düzensiz taş sırası | 2,55 × 2,30, h 0,12 | (0, 0, 0) | üst `cobble`, şev `stone_dark`, taş jitter `stone` | 300 |
| 2 | **Kuzey sur** | Yay (açı 25°→155°), konik kesit (alt 0,22, üst 0,16), mazgal dişleri | yarıçap 1,05 × 0,92; h 0,75; diş 0,12 × 0,12 aralık 0,10 | merkez (0,0) | gövde `stone`, üst şerit `stone_light`, temel sırası `stone_dark` | 700 |
| 3 | **Yan surlar** (doğu/batı) | Kuzey surun devamı, güneye doğru **0,75 → 0,40** alçalır (2 basamak) | yay 155°→235° ve −55°→25° | — | `stone` | 400 |
| 4 | **Güney kapanış** | Kum torbası duvarı + palisat (sivri kazık) karışık; ortada 0,5'lik açıklık + 3 basamak | yay 235°→305°, h 0,30 | — | `sandbag`, `canvas`, kazık `timber` | 250 |
| 5 | **Kapı kuleleri** ×2 | Silindir 10 kenar, hafif konik; tepede ahşap çıkma (hoarding) + konik kiremit çatı | ⌀ 0,44; gövde h 1,45; çatı ucu 1,85 | (±0,62, 0,78) | gövde `stone`, çıkma `timber`, çatı `roof`/`roof_dark` | 2 × 330 |
| 6 | **Kapı evi** | İki kule arası kutu; ön yüz y = 1,0; kemerli açıklık | genişlik 0,80 (kule yüzleri arası), derinlik 0,38 (y 0,62–1,0), h 1,15; açıklık **0,72 × 0,95** (kemer tepe) | (0, 0,81) | `stone`, kemer taşları `stone_light`, üstte ahşap galeri `timber` | 350 |
| 7 | **Geçit karanlığı** | Açıklığın arkasında içe 0,38 derin, ışıksız kutu | 0,72 × 0,38 × 0,95 | (0, 0,81) | `rubber` | 20 |
| 8 | **Parmaklıklı kapı** (ayrı FBX) | Ahşap çerçeve + 5 dikey, 3 yatay demir çubuk, alt uçlar sivri | 0,76 × 0,05 × 0,98 | origin = (0, 0,97, 0) alt orta; kapalıyken z 0, açıkken z +0,90 | çerçeve `timber_dark`, çubuk `steel_dark` | 150 |
| 9 | **İç kale** (donjon) | Kare kule, köşeleri pahlı, ikinci katta ahşap balkon, piramit kiremit çatı | 0,75 × 0,75; h 1,60; çatı ucu 2,00 | (0, −0,20) | alt `stone`, üst kat `plaster` + `timber` kirişler, çatı `roof` | 450 |
| 10 | **Bayrak** | Direk + üçgen flama (rüzgâr shader'ı `_WIND` ile dalgalanır) | direk 0,5, flama 0,35 × 0,20 | kale çatısı ucu (0, −0,20, 2,0) | direk `timber_dark`, flama `banner` | 40 |
| 11 | **Avlu sahnesi** | Kanvas çadır ×2, sandık yığını, kum torbası top mevzisi (küçük top), su fıçısı, kamp ateşi (emisif nokta) | toplam 8–10 obje, her biri ≤ 0,35 | avlu (y −0,9 … 0,5), kapı ekseni boş kalır | `canvas`, `olive`, `timber`, `brass` (top) | 700 |
| 12 | **Kapı önü rampası** | Kaldırım taşı, kapıdan yola 2 sıra yan taş | 0,70 × 0,45, h 0,02 | (0, 1,22) | `cobble` | 60 |
| 13 | **Halka yol** (ayrı FBX `home_ground`) | `RoadX/RoadY` elipsi, yarı genişlik 0,26, **toprak + seyrek kaldırım**; şerit/ok/tehlike şeridi YOK | 28 segment | — | `dirt` + `cobble` yamalar, kenar `dirt_dark` | 500 |
| 14 | **Çevre dekoru** (rezerv bant) | 2 çalı, 3 taş, 1 küçük çam (güneybatı), 1 tabela direği | — | rezerv elips bandı, yol dışı | doğa paleti | (dekor bütçesi) |

**Toplam:** kale ≈ 3 650, kapı 150, zemin ≈ 560 → **≈ 4 360 ≤ 4 500** (spec bütçesi).

**Boş objeler (FBX):** `Door` (0, 1,0, 0) · `Portcullis` (0, 0,97, 0) ·
`FlagTop` (0, −0,20, 2,45) · `Smoke0` (0, −0,20, 1,7) · `Smoke1/2` kule
çatıları (±0,62, 0,78, 1,6) · `HitFx` (0, 1,05, 0,5).

### 9.4 Görünürlük kontrolü (kamera §2 ile)

- Oyun kademesi eğim 58°: 1,15 yüksekliğindeki kapı evi arkasında
  1,15 / tan 58° ≈ **0,72 hücre** zemin gizlenir → kapı eşiği (y 1,0) ve hemen
  önü gizli; bu kabul. Gizlenen anın yerine görünen sinyaller: parmaklık
  yükselir (çatının 0,9 üstüne çıkar), `HitFx` kapı tepesinde flaş, bayrak
  sarsılır, HP sayacı pop.
- Güney sur 0,30–0,40 → kamera avlunun ≥ %80'ini görür; birlik `Inside`'da
  (geçit içinde) kaybolur, avluya hiç çıkmaz — tutarlı.
- Yaw ±20–25°'de kapı kulesinin yan yüzü ve geçidin yarısı görünür
  (bonus, zorunlu değil).

### 9.5 Blender üretim notları (`base.py`)

1. `build_structure()` (2D) **dokunulmadan kalır** (sprite yedeği). 3D için yeni
   fonksiyonlar: `_keep_3d`, `_walls_3d`, `_gate_towers_3d`, `_gatehouse_3d`,
   `_yard_props_3d`, `_mound_3d`, `_portcullis_3d`, `_ground_3d` (yeniden).
   `_castle_3d`'deki `S3 = 1/0,535` ölçekleme hilesi **kaldırılır**: parçalar
   doğrudan hücre biriminde modellenir.
2. Sabitler dosya başında, `BaseGateGeometry` ile çapraz yorumlu:
   `GATE_DOOR_UP = 1.0`, `INSIDE_UP = 0.62`, `ROAD_X, ROAD_Y = 1.628, 1.475`,
   `ROAD_HALF = 0.26`, `STRUCT_MAX_X = ROAD_X - ROAD_HALF - 0.10`,
   `STRUCT_MAX_Y = ROAD_Y - ROAD_HALF - 0.10`, `GATE_W, GATE_H = 0.72, 0.95`, `GATE_TOWER_X, GATE_TOWER_Y, GATE_TOWER_R = 0.62, 0.78, 0.22`,
   `PORT_LIFT = 0.90`.
3. `assert` eklenir: kale mesh'inin XY sınırı `STRUCT_MAX_*` elipsi içinde;
   **istisna** kapı evi + kapı kuleleri (|x| ≤ 0,85, y ≥ 0,5) — bunlar yolun
   iç kenarı elipsinin (1,37 × 1,24) içinde kalmalı (kule dış noktası
   (0,78, 0,94) → 0,89 < 1, kontrol edildi). Açıklık 0,72 ≥ orta birlik ayak
   izi tavanı (0,7). Kraliçe (1,0–1,1) kapıya yaklaşırken `Visual` ölçeği
   0,2 sn'de 0,7'ye iner (görünüm hilesi, Core'a dokunmaz). **Alternatif:**
   açıklık 0,90, kuleler ±0,70 — yol iç kenarına 0,01 kalır, sınırda.
4. Her parça kendi palet anahtarıyla; `hazard`, `core`, `armor*`, cıvata,
   anten **kullanılmaz**.
5. Doku hissi geometriyle: sur taş sırası = 2 tonlu yatay bant (`stone` /
   `stone_dark`, 0,12 aralık, bevel'siz ekstrüzyon değil — vertex color yok,
   ayrı ince kutular), çatı kiremidi = çatıda 3 yatay basamak.
6. Rüzgâr: bayrak ve çadır kanvası `UV1` ile `_WIND` alır (birlik `_WALK`
   şemasının aynısı; UV1.x = parça kimliği `WIND_ID`).
7. `export_fbx(... outline=0.026, sharp_angle=35, max_tris=3700)` kale;
   `outline=0.02, max_tris=200` parmaklık; zemin kontursuz.
8. Önizleme: `fl.preview` ile **oyun kamerası açısından** (eğim 58°, güneyden,
   FOV 30) + 3/4 açıdan iki görüntü; README envanteri güncellenir.
9. Yedek kapı (iki kanat): kanat 0,40 × 0,06 × 0,92, menteşe (±0,40, 1,005),
   içe 80° açılır. Yalnız parmaklık okunmazsa.

### 9.6 Unity tarafı (görünüm katmanı, Core değil)

- `HomeBaseView` kapı animasyonu: Z dönmesi → `Portcullis` çocuğunun yerel
  −Z'de (yukarı) 0,9 kayması; 0,2 sn yukarı (ease-out), 0,35 sn bekle, 0,25 sn
  aşağı (ease-in + 0,03 sekme). `BaseEntry` tetiklemesi aynen.
- Hasar durumları `HomeBaseView` HP olayından: `Smoke0` (< %66), `Smoke1`
  alevi (< %33), bayrak yarıya iner (< %33, `FlagTop` animasyonu).
- `BaseGateAlignmentTests` + yeni test: `Portcullis` boşluğu `Door`'dan
  ≤ 0,05 hücre içeride.

---

## 10. Yeniden yapılacaklar — öncelik sırasıyla

| Sıra | Ne | Karar | Neden |
|---|---|---|---|
| **0** | Arazi shader gürültüsü (T9) | **Düzelt** (model değil) | Her şeyin önünde; görsel değerlendirme bu düzelmeden anlamsız. |
| **1** | **Palet + ışık + toon bant** (§2–3) | Global değişiklik; `palette_data.py`, `palette_tex.py` (64 hücre + kontrol testi), `FrontlineToon/Terrain/Water` sabitleri, güneş/ortam/sis | Tek hamlede bütün modelleri aynı dile çeker; T4–T8'i çözer. Model yeniden çizmeden ~%50 kazanç. |
| **2** | **Üs** (`base.py` 3D) | **Sıfırdan** (§9) | T1, T2, T3: en yapmacık parça; oyunun ana olayının sahnesi. |
| **3** | **5 kule kaidesi** (`tower3d.py` + `towers.py`/`tower_mg.py` kaideleri) | **Yeniden** — sekizgen çelik plaka + cıvata + tehlike şeridi yerine her kuleye kendi "mevzi"si: MG = kum torbası halkası, Topçu = taş-toprak tabya, Keskin = ahşap gözetleme platformu (4 ayak), Zaman Bozulması = taş dikili halka (menhir), Radar = ahşap direk + çadır | Kaide = oyuncu renginin en geniş yüzeyi ve çimenle kamufle olan parça (T4). Taret ile zemin arasındaki "dünya" bağı burada kurulur. |
| **4** | **Taretler L1–L3** (20 parça) | **Yeniden boya + sadeleştir**, form büyük ölçüde kalır: `hazard` şerit ve cıvatalar silinir, boyalı çelik `steel_mid` + `olive` (kanvas örtü) + `brass` vurgusu; seviye = boy + ek parça (L2 kalkan, L3 ikinci namlu/çatı) | Form iyi, malzeme dili yanlış (T1, T10). |
| **5** | **7 birlik** | **Yeniden boya + küçük form düzeltmesi**: yeni `foe/foe_dark` (koyu), `foe_light` kendi hücresinde, göz turuncu; köşeler kapsül/yumurta; flyer'a blob gölge; ölçek §8'e uydurulur | Okunurluk (T5, T8). Formlar tutarlı, sıfırdan gerekmez. |
| **6** | **Dağ/uçurum** (5) | **Yeniden**: kontursuz, katmanlı silüet (3 derinlik katmanı), tepede `snow`, sisle kaybolan; etekte çam kümesi | Bugünkü konturlu dağ "dekor kartonu" gibi durur; derinlik ve vadi hissi buradan gelir. |
| **7** | **Ağaç/çalı/kaya** (9) | **Yalnız yeniden boya** + koridor komşusu ağacın boyu 1,1'e | Formlar uygun; palet sorunu. |
| **8** | **Efektler** (10) | **Yeniden boya** + `_UNLIT`; topçu patlaması üç kademe; düşman ölümü mor kıvılcım | Renk rolleri (§7). |
| **9** | Çiçek, çimen, krater | Dokunma (yalnız palet) | Zaten uyumlu. |
| **10** | UI (`ui.py`) | Altın sekizgen düğmeler → koyu kahve panel + krem ikon + pirinç kenar | Dünyayla aynı malzeme ailesi; ayrı iş. |

Her madde ayrı commit; her maddeden sonra **aynı kamera açısından** (Oyun
kademesi, eğim 58°) önce/sonra ekran görüntüsü `Assets/Screenshots/`'a.

---

## 11. Kabul ölçütleri (görsel)

1. Oyun kademesinde gri tonlamaya çevrilmiş ekran görüntüsünde birlikler
   koridordan ve çayırdan **ayrı okunuyor** (değer farkı).
2. Kule kaideleri çayır üzerinde gri tonlamada da ayırt ediliyor.
3. Ekranın en doygun 3 bölgesi efekt / düşman gözü / oyuncu bayrağı-çatısı.
4. Üs kapısından giren birlikte parmaklığın kalkışı ve hasar flaşı kameradan
   görünüyor.
5. Kapı açıklığı ≥ en yüksek orta birliğin yüksekliği + 0,3.
6. Dağ eteği ve haritanın kuzey ucu sisle yumuşuyor; düz mavi arka plan
   görünmüyor.
7. Serhat'a "aynı oyunun parçaları mı?" sorusu soruluyor — evet olmalı.

## Açık noktalar (Serhat'ın kararı)

1. Tema cümlesi (dizelpunk sahra karakolu vs. düşman mor makine) onaylanıyor mu?
   Alternatif: tamamen fantastik (taş kale + büyülü kuleler) — modellerin
   çoğunu sıfırdan gerektirir.
2. Parmaklıklı kapı mı, iki kanatlı kapı mı?
3. Oyuncu taraf rengi kiremit kırmızısı (`roof`/`banner`) uygun mu?
4. Kapı açıklığı 0,72 (kraliçe ölçek hilesiyle) mi, sınırdaki 0,90 mı?
