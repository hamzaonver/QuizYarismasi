# Hafta 12 — İleri Modül: Sonuç Analizi ve Rapor

**Amaç:** Oturum sonuç ve kazanım analizini gösteren modülü geliştirmek.

**Sürüm:** `v0.12.0` · Sürüm geçmişi: [CHANGELOG.md](../../CHANGELOG.md)

## Yapılan teknik çalışmalar

| PDF'teki görev | Ne yaptım | Nerede |
|---|---|---|
| Sonuç toplulaştırma | Bitmiş oturumun cevaplarından sınıf geneli (katılımcı, sınıf başarısı, ortalama/en yüksek puan, cevaplanma oranı, ortalama süre), soru bazında ve öğrenci bazında istatistik | `Business/Analysis/SessionReportBuilder.cs` |
| Soru zorluk analizi | Her sorunun doğru oranı → **Kolay** (≥%70), **Orta** (%40–70), **Zor** (<%40). En zor/en kolay soru, şık dağılımı, **en çok seçilen yanlış şık** (sınıfın neyi karıştırdığı) | aynı dosya |
| Görselleştirme | 6 özet kutucuğu, "Soru başına sonuçlar" (doğru/yanlış/boş yatay çubuk), "Başarı dağılımı" (histogram), soru ve öğrenci tabloları, kısa yorum | `Views/Session/Report.cshtml`, `site.css` |
| Dışa aktarma | Öğrenciler ve sorular için **CSV** (Excel'de açılır), **Yazdır / PDF** (yazıcı dostu görünüm) | `ReportCsvExporter.cs`, `SessionController.ExportStudents / ExportQuestions` |
| Kazanım | Öğrenci başına başarı yüzdesi ve durum: Çok iyi / İyi / Gelişiyor / Desteklenmeli. Öğrenci de oturum sonunda "4 sorudan 3 tanesini bildin" görüyor | `SessionReportBuilder.LevelLabel`, `Student/Play.cshtml` |
| Erişim | Raporu sadece oturumu açan öğretmen görebilir; oturum bitmeden rapor yok | `SessionService.GetReportAsync` |

**Nereden açılır:** Oturum bitince öğretmen ekranında **📊 Sonuç raporunu aç**, ya da **Oturumlarım** → biten oturumun yanında **📊 Rapor**. Örnek veriyle denemek için: `DEMO01` oturumunun raporu (`/Session/Report/1`).

## Metrikler ve neden seçtim

| Metrik | Formül | Neden |
|---|---|---|
| Sınıf başarısı | doğru cevap / (öğrenci × sorulan soru) | Sınıfın konuyu ne kadar anladığını tek sayıyla gösteriyor |
| Soru doğru oranı | soruyu bilen / **tüm katılımcılar** | Zorluğu ölçüyor; boş bırakanlar da paydada |
| Ortalama cevap süresi | sadece cevap verenlerin süresi | Uzun süre = öğrenciler düşünmüş, soru zorlamış |
| Cevaplanma oranı | boş olmayan / toplam | Sürenin yetip yetmediğini gösteriyor |
| En çok seçilen yanlış şık | yanlış şıklar içinde en çok seçilen (en az 2 kişi) | Öğretmene "şunu karıştırıyorlar" ipucu veriyor |
| Öğrenci başarı yüzdesi ve durumu | doğru / sorulan soru | Kimin desteğe ihtiyacı olduğunu gösteriyor; etiketler bilerek olumlu ("Gelişiyor", "Desteklenmeli") |

**En zor soru:** doğru oranı en düşük olan. Eşitlik varsa ortalama cevap süresi daha uzun olan (öğrencileri daha çok düşündüren) seçiliyor.

## Eksik / yanlış veri nasıl ele alınıyor?

- **Boş cevap:** "boş" olarak sayılıyor ve paydada kalıyor. Sadece cevap verenleri saysaydım, 30 kişiden 2'si cevaplayıp ikisi de bilse soru %100 "kolay" görünürdü (yanıltıcı olurdu).
- **Erken bitirilen oturum:** hiç sorulmayan sorular hesaba katılmıyor ve raporun üstünde sarı notla yazıyor.
- **Kimse katılmadıysa:** bölme sıfıra düşmüyor; "istatistik hesaplanamadı" notu çıkıyor, zorluk "Veri yok".
- **Çok boş varsa:** kısa yorumda "Cevapların %X'i boş kaldı; soru süreleri kısa gelmiş olabilir" uyarısı var.
- **CSV güvenliği:** "=", "+", "-", "@" ile başlayan hücrelerin başına `'` konuyor. Yoksa takma adı `=HYPERLINK(...)` olan biri Excel'de formül çalıştırabilirdi (CSV injection).

## Grafik kararları (yanıltıcı görsel olmasın)

- Çubuklar **%0'dan başlıyor**, eksen %0–%50–%100 yazıyor.
- Renk tek başına anlam taşımıyor: yanında ✓ Doğru / ✗ Yanlış / – Boş yazısı ve her satırda "%75 doğru" sayısı var. Aynı veri altındaki tabloda da var.
- Çubuğun üzerine gelince ipucu (tooltip) kişi sayısını söylüyor.
- Grafikler saf HTML/CSS; dış kütüphane yok, yazdırınca da renkli çıkıyor, telefonda da okunuyor.

## Test

- `scripts\entegrasyon-testi.bat` → yeni **"11) Hafta 12"** bölümü (10 kontrol): rapor bağlantısı, sayfa, **sınıf başarısı %33 doğru hesaplanıyor mu** (6 cevaptan 2 doğru), **en zor soru doğru mu**, eksik veri notu, iki CSV (BOM ve ayraç), öğrenci raporu açamıyor, öğrencinin kendi özeti, DEMO01 raporu. Toplam **90 kontrol**.

## Gösterilecek ilerleme

**Sonuç Analizi ve Rapor örnek veriyle:** Oturumlarım → DEMO01 → 📊 Rapor → özet kutucukları, kısa yorum, grafikler, soru tablosunda soruya tıklayıp şık dağılımı, öğrenci tablosu → **⬇ CSV** indir, Excel'de aç → **Yazdır / PDF**.

## Kontrol kriterleri

- [x] Hesaplar doğru → entegrasyon testi elle hesapladığım değerlerle karşılaştırıyor (%33, en zor soru 2)
- [x] Görseller okunaklı → %0'dan başlayan eksen, etiket + sayı + tablo, mobilde de okunuyor
- [x] Dışa aktarma çalışıyor → iki CSV + yazdır/PDF

---

## Sözlü sınav soruları — cevaplar

### 1) En zor soruyu nasıl buldun?

> "Her soru için doğru cevap veren öğrenci sayısını **tüm katılımcı sayısına** bölüp doğru oranını buluyorum; boş bırakanlar da paydada. Oranı en düşük olan soru en zor soru. İki sorunun oranı eşitse, ortalama cevap süresi daha uzun olanı seçiyorum, çünkü öğrencileri daha çok düşündürmüş demektir. Ayrıca her soruyu doğru oranına göre Kolay (%70 ve üstü), Orta (%40–70) ve Zor (%40 altı) diye etiketliyorum."

📂 Göster: `SessionReportBuilder.Build` → `report.HardestQuestionNo = report.Questions.OrderBy(q => q.CorrectPercent).ThenByDescending(q => q.AverageResponseSeconds)...`

### 2) Sınıf başarısını nasıl gösterdin?

> "Üç şekilde: Üstte **'Sınıf başarısı %81'** gibi büyük bir sayı var; bu, bütün cevaplar içinde doğruların oranı. Sonra **'Soru başına sonuçlar'** grafiği her soruda kaç kişinin doğru, yanlış ya da boş bıraktığını gösteriyor. **'Başarı dağılımı'** grafiği de kaç öğrencinin %0–20, %20–40... aralığında olduğunu gösteriyor. Böylece hem genel ortalamayı hem de sınıfın dengeli mi yoksa ikiye mi ayrıldığını görüyoruz. En altta öğrenci tablosunda her öğrencinin başarısı ve durumu var. Bir de sayıları cümleye çeviren 'Kısa yorum' bölümü var."

📂 Göster: Rapor sayfası (`/Session/Report/1`)

### 3) Hangi metrikleri neden seçtin?

> "Öğretmenin işine yarayacak olanları seçtim: **Sınıf başarısı** konunun genel olarak anlaşılıp anlaşılmadığını, **soru doğru oranı ve zorluk** hangi konunun tekrar edilmesi gerektiğini, **en çok seçilen yanlış şık** öğrencilerin neyi karıştırdığını, **cevaplanma oranı ve süre** sürelerin yetip yetmediğini, **öğrenci başarısı** da kimin desteğe ihtiyacı olduğunu gösteriyor. Puanı tek başına kullanmadım, çünkü puanda hız da var; kazanımı doğru sayısı daha iyi gösteriyor."

📂 Göster: Bu dosyadaki "Metrikler ve neden seçtim" tablosu

### 4) Görseli hangi veriden ürettin?

> "Hepsi `ParticipantAnswers` tablosundan geliyor: her cevabın hangi soruya verildiği, seçilen şık, doğru mu ve süresi. `SessionReportBuilder` bunları gruplayıp sayıyor (toplulaştırma), `SessionReportDto` adında bir nesneye koyuyor. Sayfa bu nesneden çubukların genişliğini yüzde olarak hesaplıyor; mesela 4 kişiden 3'ü doğruysa yeşil kısım `width: 75%` oluyor. Grafik için ayrı bir kütüphane kullanmadım, saf HTML/CSS. Aynı sayılar altta tablo olarak da var, CSV'ye de aynı nesneden yazılıyor; yani ekranda, tabloda ve Excel'de aynı sayılar çıkıyor."

📂 Göster: `Report.cshtml` → `style="width:@wC%"` ve `ReportCsvExporter.cs`

### 5) Yanlış/eksik veri sonucu nasıl etkiler?

> "Çok etkiler, o yüzden bilerek karar verdim:
> - Boş bırakılan cevapları saymasaydım, az kişinin cevapladığı bir soru çok kolay görünürdü. Boşları paydada tutuyorum ve ayrıca gösteriyorum.
> - Öğretmen oturumu erken bitirdiyse sorulmayan sorular 'herkes yanlış yaptı' gibi görünmesin diye hesaba katılmıyor ve raporda not düşülüyor.
> - Kimse katılmadıysa sıfıra bölme olmuyor, 'veri yok' yazıyor.
> - Çok boş varsa 'süreler kısa gelmiş olabilir' uyarısı çıkıyor.
> - Bir de sayıyı yanlış yorumlamamak lazım: 4 kişilik bir sınıfta %75 ile %100 arasındaki fark sadece 1 öğrenci. O yüzden yüzdenin yanında kişi sayısını da (3/4) yazıyorum."

📂 Göster: `SessionReportBuilder.cs` baştaki yorum ("ÖNEMLİ KARARLAR") ve `DataNotes`

---

## Teorik kavramlar (kısa)

| Kavram | Kısaca | Projede |
|---|---|---|
| **Toplulaştırma** | Çok sayıda kaydı gruplayıp sayı, ortalama, yüzde çıkarmak | LINQ ile `Count`, `Average`, `Sum` (soru, öğrenci ve sınıf bazında) |
| **Görselleştirme** | Sayıları grafikle anlaşılır kılmak | Yığılmış yatay çubuk, histogram, özet kutucukları |
| **Raporlama** | Sonucu paylaşılabilir/saklanabilir biçime getirmek | CSV, yazdır/PDF, kısa yorum |

## Sık yapılan hatalar ve benim önlemim

| Hata | Önlem |
|---|---|
| Yanıltıcı görsel | Eksen %0'dan başlıyor; renk + yazı + sayı + tablo birlikte |
| Yanlış toplulaştırma | Payda açıkça tanımlı (tüm katılımcılar); testte elle hesaplanan değerle karşılaştırılıyor |
| Eksik veriyi göz ardı etmek | Boşlar ayrı sayılıyor, sorulmayan sorular dışarıda, notlar raporda |

## Bu haftanın AI günlüğü

[rapor-ve-ai-gunlugu/hafta-12/](../rapor-ve-ai-gunlugu/hafta-12/)
