# Durum ve devir — 10 Aralık 2026

Branch `tasarim/koloni-reboot`. EditMode: **420/420 yeşil**. Ekran görüntüleri: `docs/screens/`.

## Kullanıcı şikâyetleri → sonuç
| Şikâyet | Yapılan | Kaynak |
|---|---|---|
| Yapmacık/uyumsuz görsel, kötü üs | Görsel yön belgesi; 64'lük yeni palet; üs sıfırdan (at nalı karakol, parmaklı kapı); kule kaideleri/taretler/birlikler/doğa yeniden boyandı (`tools/blender/out3d_v2/`); ışık/sis düzeltildi | `docs/specs/2026-12-10-gorsel-yon.md` |
| Enemy çok hızlı | Hız 2,5→1,75 hücre/sn (tepki süresi 13→26 sn), can 10→8,5 | `docs/notes/2026-12-10-denge-olcumleri.md` |
| Harita küçük | 13×30 → 18×42 | aynı |
| Menzil aşırı | MG/Topçu 4→3,5; Nişancı 9-12→6,5-8,5; Zaman/Radar alanları küçüldü | aynı |
| Yapı paneli anlaşılmaz | Yarım yay menü, 64dp ikon, iki adımlı onay, menzil önizleme, hasar/hız/menzil çubukları (TowerStats'tan), kule kartı (seviye/yükseltme/satış) | `RadialBuildMenu`, `TowerActionPanel` |
| Kamera yakın | FOV 30, 3 kademe (Yakın 9,5/52°, Oyun 13/58° açılış, Taktik 20/66°), yaw ±20 | `docs/notes/2026-12-10-kamera-ve-ui-arastirmasi.md` |
| His | Pop animasyonu+toz, hasar sayısı, ekran sarsıntısı (ayarlardan kapatılır), ilk 30 sn ipucu, üretilmiş ses efektleri (`tools/audio/gen_sfx.py`) | |

## Ölçülen
- Kazanma: usta %83, ortalama %70 (18×42, 4 harita × 10 deneme).
- Editör Profiler (cihaz DEĞİL): 33 birimle 524 draw call, 187k üçgen, 11,3 ms CPU — `2026-12-10-performans-olcumu.md`.

## Açık noktalar (12 Aralık güncellemesi)
- **Gerçek telefon yok:** FPS/ısınma ölçülmedi. Editör draw call 257 → **109** (ayakta örtü `RenderMeshInstanced`, `SceneryView`); SetPass 12, üçgen ~112k (etek dağları ~18k ekledi; gerekirse `skirtRings` 1). Ayrıntı: `2026-12-10-performans-olcumu.md`. Cihazda doğrulanmadı.
- Dağ/kaya kalabalığı **giderildi**: örtü ölçeği 0,9→0,65, iç dağ 0,75→0,5, harita dışına etek dağları (alt kenar bilerek boş). Görüntü: `docs/screens/c1_oyun_sonra.png`. Izgara/denge değişmedi.
- Nişancı menzil halkası **giderildi**: sabit 0,05 hücre çizgi, disk alfası 0,20→0,06 (`RangeRingView`). `docs/screens/c3_nisanci_halka.png`.
- Kapıdan giriş ve 3D ölüm efekti Play'de doğrulandı (`c4_kapi_ve_olum.png`: parmaklı kapı kalkıyor, birlik içeri kayıyor, kıvılcım görünür). Ölüm kıvılcımı çok küçüktü: 1,7 kat büyütüldü, 0,5 sn.
- Örtü hasar küçülmesi (3D) önceden hiç çalışmıyordu (`Update` erken dönüyordu); düzeltildi.
- Usta politikası (`Policy.Skilled()`) eski haritaya göre ayarlıydı; geniş haritada bazı ölçümlerde ortalama oyuncu ustayı geçiyor.
- Ses dosyalarından önceki mp3'lerin lisans kaynağı belgesiz; yayından önce doğrula.
- Kayıtlı eski seviyeler 13×30/10 can taşıyor olabilir.
- Spec Aşama 10 (sprite yedek yollarını silme) cihaz onayı beklediği için YAPILMADI.
- Kullanıcı kararı bekleyenler: parmaklı kapı, 3 kademe, kiremit oyuncu rengi (varsayılan seçildi).
- Not (araç): MCP ile Play'e girince bağlantı kopabiliyor; `refresh_unity` sonrası tekrar dene. Editör odakta değilken `isPaused` takılabilir (`manage_editor pause` ile aç).
