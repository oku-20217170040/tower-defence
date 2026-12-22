# Durum ve devir — 23 Aralık 2026 ("Patika Nöbeti", tam oyun)

Konsept, sistemler ve komutlar: `docs/specs/2026-12-22-koy-yolu-konsepti.md`. Yayın dosyaları: `docs/yayin/`.

## Bu oturumda (Serhat'ın 2 ekran görüntüsündeki istekleri)
- **Evin üstüne kule kurulamaz**; ağaç, kaya, ev, ambar yıkılabilir, yıkılan yere kurulur. Eski hatanın nedeni: çatıya dokunuş
  arkadaki hücreyi seçiyordu (`GridPick.ScreenToScenery` ile düzeldi).
- **Üs araziyle birleşti**: yuvarlak tabak kaldırıldı, avlu toprağı yola ve tarlalara akıyor.
- **40 bölüm, 5 bölge, 20 harita planı**, 5 dev böcek, Sonsuz Nöbet, Günün Nöbeti.
- **Sıralı yuvalar**: kuzeyden ve yanlardan, dalga dalga değişir.
- **8 doğa olayı**, yeni patlama efektleri, Böcek Defteri, 12 rozet, titreşim ayarı.

## Bilinen tuzak
- Unity "Hostname mismatch in secure connection" penceresi açarsa (ağ kesintisinde Version Control paketi) editör DONAR ve MCP cevap vermez.
  Oyun hatası değildir; pencerede "No" seçilir.

## Ölçümler
- EditMode: **507/507** yeşil (40 bölümün her dalgasında açık yuvalardan köye yol olduğu dahil).
- Gerçek oyunda otomatik oynatma (14x hız): **40/40 kazanıldı**. En az kalan can: 40. bölüm 1/30, 29. bölüm 8/30, 34. bölüm 10/30.
  Sonra 40. bölümün can çarpanı 6,2'den 5,9'a indirildi (ölçerde orta oyuncu %100, zayıf %70); gerçek oyunda yeniden oynatılmadı.
- Dokunuş: 5. bölümde ayaktaki 82 engelin üstüne 282 dokunuş, hiçbiri kurma menüsü açmadı; hücreyi zorlayarak da kurulamadı.
  Hedef alınan ev 11,3 saniyede yıkıldı ve yeri açıldı.
- Çizim çağrısı (bölüm 13, 18 kule, dalga 9): 337 -> ortalama 195, en çok 217 (`SceneryView.Bake`).

## Yapılmadı / doğrulanmadı
- **Gerçek telefon testi yok**: FPS, ısınma, çentik, titreşim ve dokunma hissi bilinmiyor.
- Yeni sesler (gök gürültüsü, yıkılma, boru, yağmur, rüzgâr) üretildi, kulakla dinlenmedi.
- Sonsuz Nöbet ve Günün Nöbeti'nin haritaları testte; baştan sona oynatılmadılar.
- İmzalı AAB: anahtar Serhat'ın işi, menü hazır (`docs/yayin/yayin-adimlari.md`).

## APK
- `Builds/Android/PatikaNobeti.apk`, 23 Aralık 01:29, 35,6 MB, `com.serhatsatici.frontline`, arm64, Android 7.1+ (hedef 36), tek izin VIBRATE.
- "Active Input Handling" artık **Input Manager (0)**. "Both" iken derleme her seferinde bir pencerede bekliyordu; koda yeni Input System eklenirse bu ayar tekrar düşünülmeli.
- Dumanlık alanı kırmızıdan açık duman rengine çevrildi (zemini boyuyordu).
