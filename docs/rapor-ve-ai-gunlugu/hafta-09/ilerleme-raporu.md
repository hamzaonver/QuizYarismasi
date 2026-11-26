# Haftalık İlerleme Raporu — Hafta 9

> Şablon 9 · Yazdırılabilir sürüm: `Hafta-09-Ilerleme-Raporu.docx`

| Öğrenci | Numara | Proje | Tarih |
|---|---|---|---|
| Hamza Önver | 251161043 | P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena) | 26.11.2026 |

**Hafta No:** 9 · Harici API Entegrasyonu: Gerçek Zamanlı İletişim (WebSocket)

## Bu hafta tamamlanan işler

- SignalR hub'ı (/hubs/quiz) kuruldu: öğretmen ve öğrenci ekranları WebSocket ile bağlı, her oturumun ayrı bir grubu var.
- Olay yayını: öğrenci katılınca, oturum başlayınca, soru değişince, cevap gelince ve oturum bitince ekranlar anında güncelleniyor (SessionNotifier).
- Yeniden bağlanma: bağlantı koparsa 0-2-5-10-20 sn aralıkla tekrar deniyor; ekranda bağlantı durumu rozeti var; hiç bağlanamazsa 3 sn'lik yoklamaya geçiyor.
- Öğrenci artık şıklara basarak cevap veriyor; sunucu 4 kuralı kontrol ediyor (aktif oturum, tek cevap, geçerli şık, süre).
- Soru süresi sunucuda ölçülüyor (QuestionStartedAt, yeni migration); ekranlarda geri sayım ve 'kaç kişi cevapladı' sayacı.
- Hız sınırı (rate limit): cevap isteği kullanıcı başına 10 sn'de 10; aşılırsa 429 sayfası.
- Entegrasyon testine Hafta 9 bölümü eklendi; hafta-09.md'de 5 sözlü sorunun cevabı.

## Karşılaşılan sorunlar

- Öğretmen ekranı sınıfa yansıtılıyor; doğru cevap erken görünürse öğrenciler tahtadan bakabilirdi.
- Cevap kaydedildiği anda puan artınca öğrenci (ve arkadaşları) doğru yaptığını hemen anlıyordu.
- Okul ağı WebSocket'i engellerse ya da internet koparsa ekranlar donabilirdi.
- Entegrasyon testini PowerShell 7'de çalıştırınca hız sınırı denemesinden sonra yönlendirmeler takip edilmedi.

## Uygulanan çözümler

- Doğru cevap ve şık dağılımı sadece soru kapanınca (süre bitti ya da herkes cevapladı) gösteriliyor.
- Açık sorunun puanı öğrencinin ekranında soru kapanana kadar gizleniyor.
- withAutomaticReconnect + onclose'da yedek polling; yeniden bağlanınca durum bir kez sunucudan kontrol ediliyor.
- -MaximumRedirection 0 parametresi kaldırıldı (PowerShell 7 bunu oturuma kaydediyordu); 429 hata olarak yakalanıyor.

## Yapay zekâ kullanımı özeti (günlüğe atıf)

SignalR dokümantasyonunu anlamak, örnek istek/yanıt (negotiate, olay JSON'u) incelemek, yeniden bağlanma ve hız sınırı kodunu yazmak için kullandım; her parçayı iki tarayıcıyla ve entegrasyon testiyle doğruladım (günlük 1-5). → [ai-kullanim-gunlugu.md](ai-kullanim-gunlugu.md)

## Sonraki hafta planı

Hafta 10: Yapay zekâ ile otomatik soru üretimi (konu + istem, soru/şık üretimi, çıktı doğrulama).

## Ekler

- Commit: https://github.com/hamzaonver/quizyarismasi/commits/main ("Hafta 9: SignalR ile gerçek zamanlı iletişim ...")
- Entegrasyon testi: Hafta 9 bölümü dahil tüm kontroller başarılı
- Notlar: docs/haftalar/hafta-09.md
