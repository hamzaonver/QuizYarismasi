# Hafta 13 — Test ve Hata Ayıklama

**Amaç:** Temel birim ve entegrasyon testleri yazmak, hataları ayıklamak ve kararlılığı artırmak.

**Sürüm:** `v0.13.0` · Sürüm geçmişi: [CHANGELOG.md](../../CHANGELOG.md) · Hata listesi: [hata-kaydi.md](../hata-kaydi.md)

## Yapılan teknik çalışmalar

| PDF'teki görev | Ne yaptım | Nerede |
|---|---|---|
| Kritik iş kuralları için birim testleri | **65 birim testi** (xUnit): puan formülü, lider tablosu, AI çıktı doğrulama, soru kuralları, 50:50 kartı, sonuç raporu, CSV güvenliği. Veritabanı yok, saniyeden kısa sürede bitiyor | `tests/QuizArena.Tests/Unit/` |
| Temel entegrasyon testleri | **29 entegrasyon testi**: servis + repository + **bellekte gerçek SQLite** (gerçek migration'lar, UNIQUE/CHECK kuralları). Kayıt/giriş, tam oturum akışı, cevap kuralları, güç kartları, AI servisi (sahte istemciyle) | `tests/QuizArena.Tests/Integration/`, `Helpers/TestDatabase.cs` |
| Uçtan uca test | Hafta 8'den beri olan `entegrasyon-testi.bat` (siteyi gerçekten açıp tarayıcı gibi istek atıyor): **90 kontrol** | `scripts/entegrasyon-testi.ps1` |
| Sınır ve hata senaryoları | Süre sınırı (21. sn kabul, 23. sn ret), sınır değerler (5/300 sn, %70/%40), bölme sıfıra (kimse katılmadı), negatif süre, bozuk/boş AI cevabı, uydurma kart türü (7), CSV formülü, eşit puanda sıralama, Türkçe büyük harf | Test adlarında "Sinir", "Bozuk", "Gecersiz" |
| Hata ayıklama ve düzeltme | Testler gerçek bir hata buldu: **Türkçe büyük/küçük harf** ("HEPSİ", "IŞIK"). Adım adım ayıklayıp düzelttim; bütün hatalar kayıt altında | `Common/TextHelper.cs`, [hata-kaydi.md](../hata-kaydi.md) |
| Test sonuç raporu | `scripts\birim-testleri.bat` çift tıklanınca testleri çalıştırıp sonucu ve **test kapsamını** dosyaya yazıyor | `scripts/birim-testleri-sonuc.txt` |

## Test piramidi (projedeki karşılığı)

```
            /\        Uçtan uca (E2E): 90 kontrol, ~2 dk      → entegrasyon-testi.bat
           /  \       Site açılır, gerçek HTTP istekleri, gerçek SignalR el sıkışması
          /----\
         /      \     Entegrasyon: 29 test, ~5 sn              → tests/.../Integration
        /        \    Servis + repository + bellekte SQLite
       /----------\
      /            \  Birim: 65 test, < 1 sn                   → tests/.../Unit
     /______________\ Tek sınıf, veritabanı yok
```

Altta çok sayıda hızlı test, üstte az sayıda yavaş ama "her şey birlikte çalışıyor mu" testi.

## Test listesi

| Dosya | Tür | Ne deniyor | Örnek sınır durumu |
|---|---|---|---|
| `ScoreCalculatorTests` (11) | Birim | Süre bonuslu puan formülü | Süre aşılınca taban altına düşmüyor; süre 0 → bölme hatası yok; negatif süre |
| `LeaderboardBuilderTests` (5) | Birim | Sıralama, eşitlik, açık sorunun gizlenmesi | Tam eşitlikte 1, 1, 3 |
| `AiOutputValidatorTests` (21) | Birim | JSON ayrıştırma ve 10 doğrulama kuralı | ```json bloğu, boş cevap, `correctIndex: [0,2]`, "HEPSİ" |
| `QuizValidatorTests` (10) | Birim | Soru kuralları (Hafta 6) | Süre 4/5/300/301; boş şıklar sayılmıyor |
| `PowerCardRulesTests` (3) | Birim | 50:50 | 200 farklı öğrencide doğru şık asla elenmiyor; hep aynı sonuç |
| `SessionReportBuilderTests` (10) | Birim | Sonuç analizi (Hafta 12) | Boşlar paydada; erken bitirme; kimse katılmadı; %70/%40 sınırları |
| `ReportCsvExporterTests` (5) | Birim | CSV güvenliği | `=HYPERLINK(...)` takma adı |
| `SessionFlowTests` (13) | Entegrasyon | Katıl → başlat → cevapla → bitir → rapor | Süre + 2 sn payı; olmayan şık (-1, 4, 99); katılmayan öğrenci; başka öğretmen |
| `PowerCardTests` (7) | Entegrasyon | Kart kuralları + veritabanı UNIQUE indeksi | Servis atlansa bile veritabanı ikinci kartı reddediyor |
| `AiQuestionServiceTests` (5) | Entegrasyon | AI servisi, **sahte istemciyle** | Servis hatası aynen iletiliyor; konuya yazılan talimat istemi bozmuyor |
| `AuthServiceTests` (4) | Entegrasyon | Kayıt/giriş | Büyük harfli aynı e-posta; 5 yanlış denemede kilit; parola düz metin değil |

## Nasıl çalıştırılır?

- **Çift tıkla:** `scripts\birim-testleri.bat` → sonuç `scripts\birim-testleri-sonuc.txt` (ilk seferde test paketleri internetten iner).
- **Visual Studio:** Test → Test Gezgini (Test Explorer) → Tümünü Çalıştır.
- **Komut satırı:** `dotnet test`

## Test sonuç raporu

| Katman | Test | Sonuç |
|---|---|---|
| Birim | 65 | ✅ hepsi geçti |
| Entegrasyon | 29 | ✅ hepsi geçti |
| Uçtan uca (entegrasyon-testi.bat) | 90 kontrol | ✅ hepsi geçti |
| **Bulunan hata** | 1 (Türkçe harf) | ✅ düzeltildi, 4 test kırmızıdan yeşile döndü |

Test kapsamı `birim-testleri.bat` çalışınca proje proje yüzde olarak yazılıyor (`coverlet`). En çok test edilen yer iş kurallarının olduğu `QuizArena.Business`; arayüz (View'lar) uçtan uca testle deneniyor.

## Gösterilecek ilerleme

**Testlerin çalıştığı ve geçtiği:** `scripts\birim-testleri.bat` → yeşil "BÜTÜN TESTLER GEÇTİ" + kapsam yüzdeleri. Visual Studio'da Test Gezgini'nde yeşil tikler. Ardından `entegrasyon-testi.bat` → 90/90.

İsteğe bağlı canlı gösterim: `TextHelper.Normalize` içindeki `Turkish`'i silip `ToLowerInvariant()` yaz → testleri çalıştır → 4 test kırmızı → geri al → yeşil. (Testin hatayı nasıl yakaladığını gösterir.)

## Kontrol kriterleri

- [x] Kritik akışlar test ediliyor → kayıt/giriş, quiz kuralları, oturum akışı, cevap, puan, kart, AI, rapor
- [x] Testler geçiyor → 94 + 90
- [x] Bilinen hatalar kayıtlı → [hata-kaydi.md](../hata-kaydi.md) (düzeltilen hatalar + 5 bilinen kısıt)

---

## Sözlü sınav soruları — cevaplar

### 1) Birim ve entegrasyon testi farkı nedir?

> "**Birim testi** tek bir parçayı yalnız başına dener; veritabanı, internet yok. Mesela `ScoreCalculator.Calculate(true, 1000, 20, 5000, false)` sonucu 875 mi diye bakıyorum. Çok hızlı, hata çıkınca yeri hemen belli.
>
> **Entegrasyon testi** birkaç parçanın birlikte çalışmasını dener. Benim testlerimde servis + repository + gerçek SQLite veritabanı (bellekte) birlikte çalışıyor; gerçek migration'lar uygulanıyor. Mesela 'aynı kartı iki kez kullanma' kuralının sadece serviste değil veritabanının UNIQUE indeksinde de olduğunu bu testle gördüm.
>
> Bir de **uçtan uca** test var: siteyi gerçekten açıp tarayıcı gibi istek gönderiyor (`entegrasyon-testi.bat`). En yavaşı ama 'her şey birlikte çalışıyor mu' sorusunu cevaplıyor."

📂 Göster: `Unit/ScoreCalculatorTests.cs` ve `Integration/SessionFlowTests.cs` yan yana

### 2) Hangi senaryoları test ettin, neden?

> "Bozulursa en çok zarar verecek yerleri seçtim:
> - **Puan hesabı:** yanlış olursa yarışmanın adaleti bozulur.
> - **Cevap kuralları:** süre, tek cevap, geçerli şık. Bunlar hileyi engelliyor.
> - **Güç kartları:** her biri bir kez, cevaptan önce.
> - **AI çıktı doğrulama:** yanlış soru çocuklara gitmesin.
> - **Yetki:** başka öğretmen raporu göremiyor, katılmayan öğrenci cevap veremiyor.
> - **Rapor hesapları:** öğretmen bunlara bakıp karar veriyor.
>
> Sadece 'her şey yolunda' durumunu değil, **hatalı girdileri** de test ettim (bozuk JSON, olmayan şık, uydurma kart türü), çünkü sık yapılan hata sadece mutlu yolu test etmek."

### 3) Bir sınır durumu (edge case) örnekle.

> "**Cevap süresi sınırı:** Soru 20 saniye, ağ gecikmesi için 2 saniye pay veriyorum. Testte sorunun başlangıç zamanını geriye alıyorum: 21. saniyede gelen cevap kabul edilmeli, 23. saniyede gelen reddedilmeli. Tam sınırın iki yanını deniyorum.
>
> Başka örnekler: zorluk sınırında %70 'Kolay', %69,9 'Orta'; kimse katılmamış oturumun raporu sıfıra bölmeden çalışmalı; +10 sn kartıyla süre aşıldığında hız bonusu eksiye düşmemeli; puanı ve süresi tamamen eşit iki öğrenci aynı sırayı paylaşmalı (1, 1, 3)."

📂 Göster: `SessionFlowTests.SureSiniri` (`[InlineData(21, true)]`, `[InlineData(23, false)]`)

### 4) Bulduğun bir hatayı nasıl ayıkladın?

> "AI çıktısında 'Hepsi' gibi şıkları yasaklıyordum. Test yazarken büyük harfle **'HEPSİ'** denedim ve test kırmızı oldu.
> 1. Testi tek başına çalıştırıp hatayı her seferinde tekrar ürettim.
> 2. Aynı hata başka yerde de olabilir diye 'IŞIK' ile 'ışık' testlerini ekledim, onlar da kırmızıydı (soru doğrulama ve takma ad).
> 3. Küçük bir deneme programı yazdım: `"HEPSİ".ToLowerInvariant()` sonucu `"hepsİ"` çıktı, yani İ harfi küçülmüyordu. `"IŞIK"` ise `"işik"` oluyordu.
> 4. Kök neden: .NET'in dilden bağımsız küçük harf çevirisi Türkçe kurallarını bilmiyor. Diğer yerdeki `ToLower()` ise bilgisayarın diline bağlıydı; Türkçe Windows'ta çalışıp sunucuda bozulabilirdi.
> 5. `TextHelper.Normalize` yazdım, her zaman Türkçe kurallarıyla çeviriyor; dört yerde bunu kullandım.
> 6. 4 kırmızı test yeşile döndü, diğer bütün testler de geçti. Hatayı `hata-kaydi.md`'ye yazdım."

📂 Göster: `docs/hata-kaydi.md` → "Hata ayıklama raporu", `Common/TextHelper.cs`

### 5) Neden %100 kapsam hedeflenmez?

> "Çünkü maliyeti faydasından çok. Kapsam sadece 'bu satır testte çalıştı mı' diye bakar, 'doğru mu kontrol edildi mi' diye bakmaz; %100 kapsamlı ama hiç `Assert` yazılmamış testler de olabilir. Ayrıca View'lar, `Program.cs` gibi ayar kodları ya da basit get/set'leri birim testiyle denemek çok zahmetli ve az şey kazandırır. Ben önemli iş kurallarına (puan, cevap, kart, AI doğrulama, rapor) yoğunlaştım; arayüzü uçtan uca testle deniyorum. Önemli olan yüzde değil, kritik akışların ve sınır durumlarının test edilmesi."

---

## Teorik kavramlar (kısa)

| Kavram | Kısaca | Projede |
|---|---|---|
| **Birim testi** | Tek parça, bağımlılık yok | `tests/.../Unit` (65) |
| **Entegrasyon testi** | Parçalar birlikte, gerçek veritabanı | `tests/.../Integration` (29), bellekte SQLite |
| **Edge case (sınır durumu)** | Sınırın tam üstü/altı, boş, sıfır, negatif, bozuk girdi | 21/23 sn, %70/%69,9, kimse katılmadı, bozuk JSON |
| **Regresyon** | Düzeltme ya da yeni özellik eski bir şeyi bozdu mu? | Her değişiklikten sonra 94 test + 90 kontrol yeniden |
| **Test kapsamı (coverage)** | Testlerde çalışan kod satırı oranı | `coverlet` ile ölçülüyor, sonuç dosyasında |
| **Test dublörü (fake)** | Gerçek bağımlılığın yerine geçen sahte sınıf | `FakeAiClient`: gerçek API'yi çağırmadan AI servisini deniyor |

## Sık yapılan hatalar ve benim önlemim

| Hata | Önlem |
|---|---|
| Yalnızca mutlu yolu test etmek | Her test sınıfında hatalı/sınır girdiler var (yaklaşık yarısı) |
| Testleri sona bırakmak | Uçtan uca test Hafta 8'den beri her hafta büyüdü; birim testleri bu hafta eklendi ve hemen bir hata buldu |
| Hataları belgelememek | [hata-kaydi.md](../hata-kaydi.md): ne, nasıl bulundu, düzeltme, testi |

## Bu haftanın AI günlüğü

[rapor-ve-ai-gunlugu/hafta-13/](../rapor-ve-ai-gunlugu/hafta-13/)
