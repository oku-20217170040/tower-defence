# Durum ve Devir Notu — 11 Kasım 2026

**Branch:** `tasarim/koloni-reboot` (GitHub'a push edildi, son push `b98ae6d`).
**Bu nottan önceki son doğrulanmış test durumu:** 335/335 EditMode (Unity içinde).

Bu oturumda oyunun bütün görselleri ve kule mekanikleri yeniden yapıldı.
Ayrıntılar ve kararlar: `docs/specs/2026-11-11-kule-yetenek-ve-yukseltme-kararlari.md`.
Asset envanteri ve üretim kuralları: `tools/blender/library/README.md`.

## Ne değişti (kısa)

- **Asset kütüphanesi:** `tools/blender/library/` — ana `.blend`, ortak
  altyapı (`fl_lib.py`) ve üretici scriptler. Her görsel tekrar üretilebilir.
- **Görseller:** beş kule (kaide + 3 seviye taret), çevre, efektler, zemin,
  yedi birlik, üs, arayüz düğmeleri ve işaretler; hepsi aynı toon + kontur stilinde.
- **Kule mekanikleri:** sayıların tek kaynağı `Core/Towers/TowerStats.cs`.
  Kod adları eski: Ambush = Makineli Tüfek, Battery = Topçu, Beam = Keskin
  Nişancı, Minefield = Zaman Bozulması, Decoy = Radar.
- **Fiyatlar:** Topçu 100, Radar 125, Zaman Bozulması 150, Makineli Tüfek
  175, Keskin Nişancı 200 (simülasyon taramasıyla).
- **Kamera:** sürükleyerek kaydırma + iki kademeli zoom.
- **Üs:** 2.5D, tek kapılı; düşman halka yoldan dolanıp kapıdan girer.

## COMMIT EDİLMEMİŞ, UNITY'DE DOĞRULANMAMIŞ İŞ (bu notun yazıldığı an)

Unity MCP bağlantısı oturum ortasında koptu; aşağıdakiler yazıldı ama
Unity içinde çalıştırılıp GÖRÜLMEDİ:

- Tek kapılı üs: `Core/Base/BaseGateGeometry.cs`, `UnitAgent` (kapı
  yürüyüşü), `HomeBaseView` (zemin katmanı, üs alanının temizlenmesi),
  `TowerPlacer` (üs çevresine kule kurulamaz).
- Yeni görseller: `home_base.png`, `home_base_ground.png`, `fx_star.png`,
  `fx_range_ring.png`, `fx_focus_marker.png`, arayüz düğmeleri.
- Elle yazılan `.meta` dosyaları: `home_base_ground.png.meta` (512 PPU),
  `fx_star.png.meta` (128 PPU).

Unity dışında yapılan doğrulama: Core + Runtime `.NET` ile hatasız derlendi;
Unity gerektirmeyen 237 test (kapı geometrisi ve bütün denge testleri dahil)
geçti. Kalan ~108 test ve oyun içi davranış Unity ister.

**Sıradaki oturumun ilk işi:** Unity MCP'yi bağla → derleme hatası var mı
bak → `Frontline/Sandbox Sahnesini Uret` → EditMode testlerini koş →
Play'de bir birliğin halka yoldan dolanıp kapıdan girdiğini ve hasarın o
anda yazıldığını gör → üs görselinin hizasını (yapı ile halka yol üst üste
oturuyor mu) kontrol et.

## Bilinen açık noktalar

- Seviye 2-3 kule sayıları ölçülmedi (simülatör yükseltmeyi modellemiyor).
- Simülatör kapı yürüyüşünü de modellemiyor; gerçek oyun biraz kolay olabilir.
- Topçu için ayrı ses yok, titreşim geri bildirimi yok.
- Kör birliğin "yemi yok sayar" özelliği, yem kulesi kalktığı için boşta.
- Dağların altında soluk gri bir kare görülmüştü (11 Kasım ekran
  görüntüsü); sebebi araştırılmadı.
- Sürükleme ve kıstırma gerçek telefonda denenmedi.

## Çalışma yöntemi hatırlatması

- Denge sayısı tahminle değişmez: `execute_code` ile tara, ölç, koda geçir.
- Sahne kodla üretilir; her değişiklikten sonra yeniden üret.
- Unity MCP yoksa: `dotnet` ile Core/Runtime derlenip Core testleri
  koşulabilir (geçici `.csproj`, Unity DLL'leri referans alınarak).
