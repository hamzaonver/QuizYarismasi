# Haftalık İlerleme Raporu — Hafta 13

> Şablon 9 · Yazdırılabilir sürüm: `Hafta-13-Ilerleme-Raporu.docx`

| Öğrenci | Numara | Proje | Tarih |
|---|---|---|---|
| Hamza Önver | 251161043 | P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena) | 01.12.2026 |

**Hafta No:** 13 · Test, Kalite ve Hata Ayıklama

## Bu hafta tamamlanan işler

- xUnit test projesi (tests/QuizArena.Tests): 65 birim testi (puan, lider tablosu, güç kartı, AI doğrulayıcı, quiz doğrulayıcı, rapor, CSV).
- 29 entegrasyon testi: gerçek migration'lı bellek içi SQLite ile katılım, cevap, güç kartı, AI ve giriş akışları; sahte AI istemcisi.
- Test kapsamı (coverlet): Business %59,9, Data %73, Entities %94,3; birim-testleri.bat sonucu dosyaya yazıyor.
- Testlerin bulduğu hata: ToLowerInvariant Türkçe İ'yi küçültmüyordu; TextHelper.Normalize (tr-TR) yazıldı ve 4 yerde kullanıldı.
- Hata kaydı (docs/hata-kaydi.md): düzeltilen hatalar ve 5 bilinen kısıt, adım adım hata ayıklama örneği.
- Test projesi çözüme eklendi; README'ye test tablosu.

## Karşılaşılan sorunlar

- 'HEPSİ' yazılan şık 'hepsi' kuralına takılmıyordu, aynı takma adın büyük/küçük harfli hali iki kişi gibi sayılıyordu.
- Entegrasyon testleri gerçek veritabanını bozabilirdi.
- Gerçek AI çağrısı testte hem ücretli hem değişken sonuçlu olurdu.
- birim-testleri.bat sonucunda Türkçe karakterler bozuk görünüyordu.

## Uygulanan çözümler

- TextHelper.Normalize = Trim + ToLower(tr-TR); dört yerde kullanıldı, test eklendi.
- Her test kendi bellek içi SQLite veritabanını açıyor, gerçek migration'lar uygulanıyor, test bitince kapanıyor.
- IAiClient arayüzü sayesinde FakeAiClient ile sabit cevaplar verildi.
- PowerShell konsol kodlaması UTF-8 yapıldı.

## Yapay zekâ kullanımı özeti (günlüğe atıf)

Test senaryoları çıkarmak (sınır değerler, hile denemeleri), xUnit kalıplarını öğrenmek ve hata ayıklama sırasında hipotez üretmek için kullandım; her testi önce bilerek kırıp kırmızıya düştüğünü gördüm (günlük 1-4). → [ai-kullanim-gunlugu.md](ai-kullanim-gunlugu.md)

## Sonraki hafta planı

Hafta 14: Dokümantasyon, arayüz iyileştirme ve dağıtım hazırlığı.

## Ekler

- Commit: https://github.com/hamzaonver/quizyarismasi/commits/main ("Hafta 13: Birim ve entegrasyon testleri ...")
- scripts\birim-testleri.bat: 94 test geçti, kapsam raporu
- Notlar: docs/haftalar/hafta-13.md · docs/hata-kaydi.md
