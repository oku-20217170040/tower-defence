# Yayın adımları (senin yapacakların)

1. **Telefonda dene.** `Builds/Android/PatikaNobeti.apk` dosyasını telefona kur; akıcılık, ısınma, çentik ve dokunma hissine bak. Oyun henüz gerçek telefonda denenmedi.
2. **İmza anahtarı oluştur.** Unity: Edit > Project Settings > Player > Publishing Settings > Keystore Manager > Create New. Dosyayı ve parolayı proje klasörünün DIŞINDA, iki ayrı yerde sakla. Repoya ekleme.
3. **AAB üret.** Aynı ekranda anahtarı seçip parolayı gir, sonra menüden **Frontline > Android AAB Uret (magaza)**. Anahtar seçili değilse menü durur ve söyler.
4. **Gizlilik politikasını yayınla.** `gizlilik-politikasi.md` içindeki iki köşeli parantezi doldur, herkese açık bir adrese koy.
5. **Play Console.** Metinler `magaza-metni.md`, görseller `gorseller/` içinde.
   - Veri güvenliği: "Veri toplanmıyor / paylaşılmıyor".
   - Reklam: yok. Uygulama içi satın alma: yok.
   - İçerik derecelendirmesi: böceklere karşı çizgi film şiddeti; kan yok.
6. **Kapalı test.** Kişisel geliştirici hesaplarında üretime geçmeden önce kapalı test şartı var; güncel sayı ve süreyi Play Console'da kontrol et.
7. Her yeni sürümde `Bundle Version Code` değerini 1 artır.
