# Performans olcumu (11 Aralik 2026)

**DIKKAT: bu bir EDITOR olcumudur, gercek cihaz DEGIL.** Editor Play modu
(Windows masaustu, Mono, editor yuku, GPU zamani raporlanmadi). Redmi Note 14 Pro
gibi bir telefondaki sayilar farkli olacak; ozellikle GPU suresi ve isi
kisilmasi burada GORULMEZ. Cihaz olcumu (Development Build + Profiler/Android
Studio) ayrica yapilmali.

## Kurulum

- Sahne: `Frontline_Sandbox` (18x42), kamera Oyun kademesi (13 hucre, 58 derece), toon + golge acik.
- 2 kule (Makineli Tufek, Topcu) + 33 canli birim (35'lik dalga, 0,05 sn aralikla uretildi; 2 birim o ana kadar olmustu/sizmisti).
- `manage_profiler` ile `get_frame_timing` ve `get_counters(Render)`; tek kare ornegi.

## Ham sayilar (tek ornek)

| Olcu | Deger |
|---|---|
| Draw Calls Count | 524 |
| Batches Count | 442 |
| SetPass Calls Count | 16 |
| Triangles Count | 186.868 |
| Vertices Count | 254.622 |
| Shadow Casters Count | 372 |
| CPU frame time | 11,30 ms |
| CPU main thread frame time | 4,02 ms |
| CPU render thread frame time | 0,82 ms |
| GPU frame time | 0 (raporlanmadi) |

Onceki bos-sahne ornegi (4 birim): CPU frame 9,92 ms, main thread 3,05 ms, render thread 0,72 ms.
Editor serbest FPS ~80 (Time.smoothDeltaTime).

## Yorum (temkinli)

- SetPass 16 dusuk: 5 ortak materyal (Toon/Terrain/Water/Fx) + statik birlestirme (dekor, ortu) ise yariyor.
- Draw call 524 yuksek gorunur ama golge geciti dahildir (372 golge atici); mobilde golge mesafesi
  kademeye bagli (`CameraTiers.ShadowDistance`) ve tek cascade, en buyuk kaldirac burasi.
- 187k ucgen mobil icin sinirda; Taktik kademede daha fazla dekor gorunur. Cihazda olcmeden
  LOD/kaldirma kararina gecilmedi.
- Bu olcum frame-to-frame degisimi gostermez; tek ornektir. Cihazda en az 60 sn'lik kayit gerekir.

## Draw call teshisi ve duzeltme (12 Aralik 2026, yine EDITOR olcumu)

Ayni duzen: 2 kule (Ambush + Battery), 33 birim dondurulmus (`Time.timeScale = 0`),
Oyun kademesi, tek ornek. Sayilar bu oturumun A/B olcumu; ilk tabloyla (524) birebir
karsilastirilamaz, cunku dekor olcegi ve kadraj degisti.

**Teshis.** SRP Batcher acik, SetPass 8: malzeme/pass sorunu YOK (tek `FL_Toon`).
Frame Debugger tum opak cizimi 4-5 `DrawSRPBatcher` olayinda topluyor; yani
"draw call" sayisi = gorunen Renderer sayisi (+ golge gecidinde ayni sayi).
Dekor/dag statik birlestirilmisti (45 statik batch), ama her AYAKTA KALAN
kaya/agac (145 hucre, yikilabilir) ayri GameObject + MeshRenderer idi ve hem
ana hem golge gecidinde ayri cagriydi. Birlik/kule sayisi kucuk pay.

| Durum | Draw Calls | Batches | SetPass | Ucgen | Golge atici |
|---|---|---|---|---|---|
| Once (eski olcek, her ortu ayri Renderer) | 255 | 212 | 8 | 79.7k | 166 |
| Dekor kucultme + etek daglari (Renderer hala ayri) | 257 | 211 | 8 | 98.1k | 228 |
| Sonra: ortu `Graphics.RenderMeshInstanced` | **109** | 75 | 12 | 112k | 146 |

**Duzeltme.** `SceneryView`: ayakta ortu icin Renderer kapatilir, ayni mesh+malzeme
tek `RenderMeshInstanced` cagrisiyla (golgeli) cizilir, kamera frustum'u ile elenir.
GO'lar yerinde kalir (hasar kuculmesi/yikilma ayni). `FL_Toon.mat` GPU instancing acik.
Ortu yikilinca ornek listeden cikar. Birlik golgesi blob'a gerek kalmadi.
Not: etek daglari ~18k ucgen ekledi (112k toplam); cihazda gerekirse `skirtRings` 1'e
inebilir. Hedef (<=250 draw call) editor olcumunde saglandi; cihazda dogrulanmadi.
