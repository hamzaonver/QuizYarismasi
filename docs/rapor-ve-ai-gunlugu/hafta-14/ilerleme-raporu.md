# Haftalık İlerleme Raporu — Hafta 14

> Şablon 9 · Yazdırılabilir sürüm: `Hafta-14-Ilerleme-Raporu.docx`

| Öğrenci | Numara | Proje | Tarih |
|---|---|---|---|
| Hamza Önver | 251161043 | P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena) | 01.12.2026 |

**Hafta No:** 14 · Dokümantasyon, Arayüz İyileştirme ve Dağıtım Hazırlığı

## Bu hafta tamamlanan işler

- README baştan yazıldı: ekran görüntüleri, 3 komutluk hızlı başlangıç, demo hesaplar, ortam değişkenleri, testler, dağıtım.
- Teknik dokümantasyon (modüller, HTTP ve SignalR uç noktaları, iş kuralları), kullanım kılavuzu, dağıtım rehberi; diyagramlar ve migration.sql güncellendi.
- Erişilebilirlik: klavyeyle cevap (1–4 / A–D), 'İçeriğe geç', aria etiketleri, odak çerçevesi, hareket azaltma.
- Yazı tipi Google Fonts yerine kendi sunucumuzda (internetsiz çalışır, KVKK).
- Dağıtım: /saglik sağlık kontrolü, güvenlik başlıkları, yayin-paketi.bat (BASLAT.bat), temiz-kurulum-testi.bat.
- Entegrasyon testine Hafta 14 bölümü (95 kontrol); sürüm 0.14.0.

## Karşılaşılan sorunlar

- Eski README'de artık gerekmeyen 'migration oluştur' adımı vardı; yeni biri takılabilirdi.
- Okul ağında Google Fonts engelliyse sayfa yazı tipi olmadan açılıyordu.
- Şıklara data-key eklenince entegrasyon testindeki 50:50 kontrolü bozuldu.
- Yayın paketine geliştirme ayarları ve veritabanı girebilirdi.

## Uygulanan çözümler

- README sıfırdan yazıldı ve temiz-kurulum-testi.bat ile boş klasörde doğrulandı.
- Nunito woff2 dosyaları wwwroot/lib/nunito'ya alındı (SIL OFL lisansı eklendi).
- Testteki düzenli ifade yeni HTML'e göre düzeltildi, hata kaydına yazıldı.
- yayin-paketi.ps1 appsettings.Development.json ve .db dosyalarını siliyor; Production'da demo bilgisi gizli.

## Yapay zekâ kullanımı özeti (günlüğe atıf)

README ve kılavuz taslağı, erişilebilirlik kontrol listesi (WCAG), güvenlik başlıkları ve dağıtım sorunlarını araştırmak için kullandım; her komutu temiz klasörde, her iyileştirmeyi klavye ve tarayıcıyla denedim (günlük 1-4). → [ai-kullanim-gunlugu.md](ai-kullanim-gunlugu.md)

## Sonraki hafta planı

Hafta 15: Final entegrasyon, v1.0.0 ve savunma hazırlığı.

## Ekler

- Commit: https://github.com/hamzaonver/quizyarismasi/commits/main ("Hafta 14: Dokümantasyon, erişilebilirlik ve dağıtım hazırlığı (v0.14.0)")
- Entegrasyon testi 95/95, temiz kurulum testi başarılı
- Notlar: docs/haftalar/hafta-14.md · README.md · docs/teknik-dokumantasyon.md
