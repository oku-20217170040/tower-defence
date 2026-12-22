# Durum ve devir — 22 Aralık 2026 ("Patika Nöbeti")

Konsept, adlar ve komutlar: `docs/specs/2026-12-22-koy-yolu-konsepti.md`. Branch `tasarim/koloni-reboot`.

## Bu oturumda
- Bütün modeller "eski köy yolu" konseptiyle yeniden yapıldı (69 FBX, `tools/blender/out3d_v3/`), harita kıvrılan toprak patikaya döndü.
- 15 bölümlük sefer, kule/böcek açılışları, yıldız kaydı, bölüm haritası.
- Arayüz baştan: menü, harita, bölüm kartı, atölye, mola, ayarlar, hediye, sonuç; hepsi güvenli alana uyar.
- Sesler ve müzik kendi sentezimiz; belgesiz mp3'ler derlemeden çıktı.
- Ürün adı "Patika Nöbeti", dik ekran kilidi, uygulama ikonu. Paket adı aynı: `com.serhatsatici.frontline`.

## Bulunan ve düzeltilen hatalar
- Mermi/efekt havuzları (`Projectile`, `FxBurst`, `ShotFlash`, `ElectricBeam`) statikti ve sahne değişince yok olan nesneleri
  geri veriyordu: ikinci bölümde kuleler istisna fırlatıyordu.
- HUD yerleşimi yalnız `Start`'ta hesaplanıyordu; ekran boyutu sonradan değişince ortada kalıyordu. Artık çapa tabanlı.
- Elde bedava kule hakkı varken bütün yükseltmeler de bedavaydı (`EconomyRunner.ListPrice` ile ayrıldı, testi var).
- "Altın" ödülü fiyatların 1/5 ölçeğinde kalmıştı; x5 yapıldı.
- Yumurtalı örümcek oyunda bölünmüyordu (yalnız simülatörde vardı).

## Ölçümler
- EditMode: **439/439** yeşil.
- Ölçer (100 koşu/bölüm, ortalama oyuncu): bölüm 1-7 %99-100, 8-15 %70-98; en zoru 10. bölüm. Zayıf oyuncu 10. bölümde %23.
- Gerçek oyunda otomatik oynatma (12x hız, konsolda hata yok): 1. turda 14/15 kazanıldı (15 kaybedildi, sonra yumuşatıldı).
  Aşağıdaki yükseltme hatası düzeltildikten sonra 1, 5, 7, 10, 13, 15 yeniden oynandı: 6/6 kazanıldı, kalan can 20, 8, 27, 2, 21, 8.
  Diğer 9 bölüm bu düzeltmeden sonra gerçek oyunda yeniden OYNATILMADI (ölçer yükseltmeyi hiç saymadığı için sonucu değişmez).
- Dokunuş zinciri (`FrontlineTap`, EventSystem ışını): menü, ayarlar, harita, bölüm kartı, hız, mola, kule seçme, kurma, yükseltme,
  sonuç. En küçük hedef 7,8 mm. Çimene/kuleye ilk dokunuş kodla açıldı, dokunuşla sınanmadı.

## Yapılmadı / doğrulanmadı
- **Gerçek telefon testi yok** (cihaz bağlı değildi): FPS, ısınma, çentik, dokunma hissi bilinmiyor.
- Blender MCP bağlanmadı (localhost:9876); modeller penceresiz Blender 5.2 ile üretildi.
- Mağaza işleri: imza anahtarı (keystore), AAB, gizlilik metni, ekran görüntüleri, içerik derecelendirmesi.
- Editörde ürün adı değiştiği için kayıt klasörü de değişti (`LocalLow/serhatsatici/Patika Nöbeti`). Eski kayıt silinmedi.
