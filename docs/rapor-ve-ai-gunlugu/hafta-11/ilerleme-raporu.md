# Haftalık İlerleme Raporu — Hafta 11

> Şablon 9 · Yazdırılabilir sürüm: `Hafta-11-Ilerleme-Raporu.docx`

| Öğrenci | Numara | Proje | Tarih |
|---|---|---|---|
| Hamza Önver | 251161043 | P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena) | 26.11.2026 |

**Hafta No:** 11 · İleri Modül: Puan ve Lider Tablosu

## Bu hafta tamamlanan işler

- Süre bonuslu puan (ScoreCalculator): doğru cevap puanın yarısını garanti eder, diğer yarısı hız bonusu; yanlış/boş 0, eksi puan yok.
- Lider tablosu (LeaderboardBuilder): puan → hız → eşitse aynı sıra; öğretmen ekranında ilk 10, öğrencide ilk 5 + kendi sırası.
- Lider tablosu SignalR ile canlı güncelleniyor (LeaderboardChanged); açık sorunun puanları soru kapanana kadar gizli.
- Güç kartları: 2x Puan, 50:50, +10 sn (her biri oturumda 1 kez); yeni tablo PowerCardUses (migration Hafta11_GucKartlari, UNIQUE ve CHECK).
- Öğrenciye puan dökümü ve oturum sonunda sırası; öğretmen ekranında kürsü (ilk 3).
- Entegrasyon testi Hafta 11 bölümüyle 80 kontrole çıktı; hafta-11.md'de formül, veri modeli, 11 iş kuralı ve 5 sözlü soru.

## Karşılaşılan sorunlar

- Soru açıkken lider tablosu güncellenirse, puanı artan öğrencinin seçtiği şık doğru diye anlaşılıyordu.
- 50:50'de elenen şıklar sayfa yenilenince değişseydi öğrenci yenileyerek doğru şıkkı bulabilirdi.
- +10 sn kullanan öğrenci varken öğretmen ekranı doğru cevabı normal sürede gösteriyordu.
- Öğrenci cevap verdikten sonra 2x kartı kullanıp puanını katlayabilirdi.

## Uygulanan çözümler

- LeaderboardBuilder açık sorunun cevaplarını hesaba katmıyor; soru kapanınca tablo yayınlanıyor.
- Elenen şıklar sabit tohumlu Random ile seçiliyor (katılımcı + soru), hep aynı şıklar eleniyor; sunucu elenen şıkkı da reddediyor.
- Soru kapanma süresi, +10 sn kullanan biri varsa 10 sn uzatılıyor (GetCloseLimitSeconds).
- Kart sadece cevaptan önce kullanılabiliyor; her kart bir kez ve bir soruda tek kart kuralı hem serviste hem UNIQUE indekste.

## Yapay zekâ kullanımı özeti (günlüğe atıf)

Veri modeli (PowerCardUses ve indeksleri), iş kuralları, puan formülü ve refaktör (hesapları ayrı sınıflara ayırma) için kullandım; formülü elle örneklerle hesaplayıp testteki puanlarla karşılaştırdım (günlük 1-5). → [ai-kullanim-gunlugu.md](ai-kullanim-gunlugu.md)

## Sonraki hafta planı

Hafta 12: Oturum sonuç analizi ve rapor (soru bazında doğru oranı, zor sorular, öğrenci kazanımları).

## Ekler

- Commit: https://github.com/hamzaonver/quizyarismasi/commits/main ("Hafta 11: Süre bonuslu puan, canlı lider tablosu ve güç kartları ...")
- Entegrasyon testi: TÜM KONTROLLER BAŞARILI (80 kontrol)
- Notlar: docs/haftalar/hafta-11.md
