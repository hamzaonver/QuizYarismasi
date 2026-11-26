# Yapay Zekâ Kullanım Günlüğü — Hafta 9

> Şablon 8 · Yazdırılabilir sürüm: `Hafta-09-AI-Kullanim-Gunlugu.docx`

**Öğrenci:** Hamza Önver · **Numara:** 251161043 · **Proje:** P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena)

| No | Tarih | Araç | Amaç/Görev | İstem (özet) | Öğrencinin Değişikliği/Doğrulaması | Açıklar mı? (E/H) |
|---|---|---|---|---|---|---|
| 1 | 26.11.2026 | Claude | API dokümantasyonu | SignalR hub, grup ve istemci kütüphanesi nasıl çalışır? Negotiate isteği ve olay mesajı örneği göster. | Negotiate cevabındaki connectionToken ve availableTransports alanlarını kendim inceledim; olayların JSON geldiğini tarayıcı konsolunda gördüm. | E |
| 2 | 26.11.2026 | Claude | Kod üretimi | QuizHub ve SessionNotifier yaz; gruba sadece oturumun öğretmeni ve katılımcıları girebilsin. | Yetkisiz bir öğrenciyle bağlanmayı denedim, 'Bu oturumu izleme yetkiniz yok' hatası aldım. [Authorize] olmadan bağlantının açıldığını da görüp geri koydum. | E |
| 3 | 26.11.2026 | Claude | Hata/yeniden bağlanma | Bağlantı koparsa otomatik yeniden bağlan, olmazsa polling'e dön; ekranda durum göster. | Siteyi durdurup açtım: rozet sarı 'yeniden bağlanıyor' sonra yeşil 'Canlı' oldu. signalr.min.js'i engelleyince 'Yedek mod'a geçtiğini gördüm. | E |
| 4 | 26.11.2026 | Claude | Cevap verme ve kurallar | Öğrenci cevabı için sunucu kuralları (tek cevap, süre, geçerli şık) ve geri sayım. | Aynı soruya iki kez, olmayan şıkla ve süre bittikten sonra cevap göndermeyi denedim; üçü de reddedildi. | E |
| 5 | 26.11.2026 | Claude | Hız sınırı / test | Cevap isteğine rate limit ekle; entegrasyon testine Hafta 9 bölümünü yaz. | 12 hızlı istekte 429 geldiğini testte gördüm; test 53/53 geçti, önceki haftaların kontrolleri bozulmadı. | E |

Gerçek kişisel veri yapay zekâya verilmedi; tüm test verileri sentetiktir (KVKK).
