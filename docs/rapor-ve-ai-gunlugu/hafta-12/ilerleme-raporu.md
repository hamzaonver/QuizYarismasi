# Haftalık İlerleme Raporu — Hafta 12

> Şablon 9 · Yazdırılabilir sürüm: `Hafta-12-Ilerleme-Raporu.docx`

| Öğrenci | Numara | Proje | Tarih |
|---|---|---|---|
| Hamza Önver | 251161043 | P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena) | 01.12.2026 |

**Hafta No:** 12 · Analiz ve Raporlama: Oturum Sonuç Analizi

## Bu hafta tamamlanan işler

- SessionReportBuilder: oturum sonunda sınıf başarısı, ortalama puan, cevaplama oranı, ortalama cevap süresi, en zor soru.
- Soru bazında doğru/yanlış/boş oranı ve zorluk etiketi (Kolay ≥%70, Orta ≥%40, Zor); boş bırakanlar paydada.
- En çok seçilen yanlış şık ve öğrenci bazlı sonuç tablosu; kısa yorum (özet cümleler) otomatik yazılıyor.
- Rapor sayfası: istatistik kutuları, yığılmış çubuk grafik, başarı dağılımı histogramı, yazdır/PDF.
- CSV dışa aktarma (öğrenciler ve sorular): UTF-8 BOM, ; ayırıcı, formül enjeksiyonuna karşı koruma.
- Öğrenciye oturum sonunda kendi özeti ('3 sorudan 2 tanesini bildin'); entegrasyon testine Hafta 12 bölümü.

## Karşılaşılan sorunlar

- Oturum erken bitirilince sorulmamış sorular raporda %0 doğru görünüp 'en zor soru' seçiliyordu.
- CSV Excel'de açılınca Türkçe harfler bozuk çıkıyordu.
- Takma adı '=' ile başlayan öğrenci CSV'de Excel formülü olarak çalışabilirdi.
- Raporu başka bir öğretmen adres çubuğuna id yazarak açabilir miydi?

## Uygulanan çözümler

- Sadece sorulan sorular hesaba katılıyor; raporda 'erken bitirildi, 2 soru sorulmadı' notu gösteriliyor.
- Dosyanın başına UTF-8 BOM eklendi, ayırıcı ; yapıldı (Türkçe Excel).
- =, +, -, @ ile başlayan hücrelerin başına ' ekleniyor (ReportCsvExporter.Escape).
- GetReportAsync sahiplik kontrolü yapıyor; başkasının oturumu için 404 dönüyor ve test bunu kontrol ediyor.

## Yapay zekâ kullanımı özeti (günlüğe atıf)

Hangi metriklerin öğretmene faydalı olduğunu tartışmak, zorluk eşiklerini seçmek, CSV güvenliğini araştırmak ve rapor sayfasının grafik tasarımı için kullandım; sayıları elle hesaplayıp raporla karşılaştırdım (günlük 1-4). → [ai-kullanim-gunlugu.md](ai-kullanim-gunlugu.md)

## Sonraki hafta planı

Hafta 13: Birim testleri, test kapsamı ve hata ayıklama.

## Ekler

- Commit: https://github.com/hamzaonver/quizyarismasi/commits/main ("Hafta 12: Oturum sonuç raporu ...")
- Entegrasyon testi: Hafta 12 bölümü dahil tüm kontroller başarılı
- Notlar: docs/haftalar/hafta-12.md
