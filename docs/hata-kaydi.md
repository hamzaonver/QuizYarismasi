# Hata Kaydı (Düzeltilen ve Bilinen Hatalar)

Projede bulduğum hatalar, nasıl bulduğum ve nasıl düzelttiğim. Her düzeltmeden sonra ilgili test eklendi ya da var olan test tekrar çalıştırıldı (regresyon).

## Düzeltilen hatalar

| # | Hafta | Hata | Nasıl bulundu | Düzeltme | Testi |
|---|---|---|---|---|---|
| 1 | 8 | Açık oturumu olan quiz yayından kaldırılabiliyordu; öğrenciler soruların kaybolduğu bir oturumda kalıyordu | Elle deneme | `QuizService.SetPublishedAsync` önce açık oturum var mı bakıyor | Entegrasyon testi "7) Hafta 8" |
| 2 | 8 | İki öğrenci aynı anda aynı takma adla katılınca sayfa hata veriyordu | Kod incelemesi (yarış durumu) | `JoinAsync` veritabanı hatasını (`DbUpdateException`) yakalayıp anlaşılır mesaj veriyor | Entegrasyon testi |
| 3 | 8 | Telefonda menü (hamburger) simgesi görünmüyordu | Telefonda deneme | Bootstrap 5.1 için `navbar-dark` eklendi | Elle |
| 4 | 8 | Testte Türkçe kelimeler bulunamıyordu (Razor `ç` → `&#xE7;` yazıyor) | Test hata verdi | Test, sayfa metnini `HtmlDecode` ile çözüyor | — |
| 5 | 9 | Cevap süresi saniyeye yuvarlanıyordu (`(int)Math.Min(...) * 1000`) | Kod incelemesi | Parantez düzeltildi: `(int)(Math.Min(...) * 1000)` | `SessionFlowTests.HizliCevap_SureBonusuAlir` |
| 6 | 9 | Öğrencinin puanı cevap verir vermez artıyordu, doğru yaptığı hemen anlaşılıyordu | Tarayıcıda deneme | Açık sorunun puanı soru kapanana kadar gizleniyor | `LeaderboardBuilderTests.AcikSorununPuaniGizlenir` |
| 7 | 10 | AI önizlemesinde işareti kaldırılan sorular da quize ekleniyordu | Kendi yazdığım test (4 yerine 2 bekledim) | İşaretsiz kutu formda gönderilmiyor; modelde varsayılan `true` idi, `false` yapıldı | Entegrasyon testi "9) Hafta 10" |
| 8 | 10 | Gerçek API'ye istek "chunked" gidiyordu (boyut başlığı yok) | Sahte sunucuyla deneme | `JsonContent` yerine `StringContent` | — |
| 9 | 11 | +10 sn kartı kullanan öğrenci varken öğretmen ekranı doğru cevabı erken gösteriyordu | İş kuralı incelemesi | Soru kapanma süresi ek süre kadar uzatıldı | `PowerCardTests.EkSureKarti_GecCevabiKabulEttirir` |
| 10 | 11 | Entegrasyon testi PowerShell 7'de yarıda kalıyordu (302 hatası) | Test hata verdi, hata kaydına satır bilgisi ekleyip izledim | `-MaximumRedirection 0` oturuma kaydediliyordu; kaldırıldı | Entegrasyon testi |
| 11 | 13 | **Türkçe büyük/küçük harf hatası:** "HEPSİ" yasaklı şıklarda yakalanmıyor, "IŞIK" ile "ışık" farklı şık / farklı takma ad sayılıyordu | **Birim testi** (aşağıda adım adım) | `TextHelper.Normalize` (Türkçe kurallarıyla küçük harf) her yerde kullanılıyor | `AiOutputValidatorTests`, `QuizValidatorTests`, `SessionFlowTests.AyniTakmaAd_TurkceHarflerle` |
| 12 | 13 | Test sonucu dosyasında Türkçe harfler bozuk çıkıyordu ("BaÅŸarÄ±lÄ±") ve bu yüzden geçen testlerin çoğu dosyaya yazılmıyordu | Testleri kendi bilgisayarımda çalıştırınca sonuç dosyasını okudum | `dotnet test` çıktısı UTF-8; betikte `[Console]::OutputEncoding = UTF8` eklendi | `birim-testleri.bat` |
| 13 | 14 | Klavye kısayolu için butona `data-key` eklenince entegrasyon testindeki 50:50 kontrolü kırıldı (test, özelliklerin sırasına bağlıydı) | Entegrasyon testi | Testteki desen özelliklerin arasına başka özellik gelebilecek şekilde düzeltildi | Entegrasyon testi "10) Hafta 11" |
| 14 | v1.1 | Soru formunda "Doğru"/"Yanlış" JS'e HTML kodlu gidiyordu (`Do&#x11F;ru`), türler arası geçişte hazır şıklar temizlenmiyordu | Ekran görüntüsü alırken tarayıcıda | `@Json.Serialize(...)` ile JS'e güvenli metin | `QuestionForm.cshtml` |
| 15 | v1.1 | Cevap hız sınırı ad-soyada göre sayılıyordu; aynı isimli iki öğrenci aynı sayacı paylaşırdı. Ayrıca uçtan uca test Windows'ta 429'a takıldı | Kendi bilgisayarımda entegrasyon testi | Sayaç kullanıcı Id'sine göre; testte sayacın sıfırlanması bekleniyor | `Program.cs`, entegrasyon testi "14) v1.1" |

## Hata ayıklama raporu — Hata 11 (adım adım)

1. **Belirti:** `AiOutputValidatorTests.BelirsizSik_Hata("HEPSİ")` testi kırmızı oldu. "Hepsi" geçiyordu ama "HEPSİ" geçmiyordu.
2. **Tekrar üretme:** Testi tek başına çalıştırdım, her seferinde kırmızı. Aynı hatanın başka yerde de olabileceğini düşünüp "IŞIK / ışık" testlerini ekledim; onlar da kırmızı (`QuizValidator` ve takma ad kontrolü).
3. **Daraltma:** Kodda karşılaştırmadan önce `ToLowerInvariant()` çağrıldığını gördüm. Küçük bir deneme programı yazdım: `"HEPSİ".ToLowerInvariant()` sonucu `"hepsİ"` çıktı, yani büyük **İ** harfi hiç küçülmedi (karakter kodu hâlâ U+0130). `"IŞIK".ToLowerInvariant()` ise `"işik"` oldu (I → i, ama Türkçede ı olmalı). Bu yüzden listedeki `"hepsi"` ile eşleşmiyordu, "IŞIK" ile "ışık" da farklı çıkıyordu.
4. **Kök neden:** .NET'te `ToLowerInvariant()` Türkçe harf kurallarını bilmiyor (İ'yi küçültmüyor, I'yı i yapıyor). `QuizValidator`'daki `ToLower()` ise bilgisayarın diline bağlıydı: Türkçe Windows'ta doğru, İngilizce Windows'ta ya da sunucuda yanlış çalışıyordu. Yani hata, kodun çalıştığı bilgisayara göre değişiyordu (en sinsi türden).
5. **Düzeltme:** `Business/Common/TextHelper.cs` → `Normalize()` metodu her zaman `tr-TR` kültürüyle küçük harfe çeviriyor. Dört yerde (AI doğrulama, AI tekrar kontrolü, soru doğrulama, takma ad) bu metot kullanılıyor. E-posta karşılaştırması bilerek `Invariant` kaldı (e-postalar İngilizce harf).
6. **Doğrulama:** Kırmızı 4 test yeşile döndü, diğer 90 test de geçti (regresyon yok). Uçtan uca entegrasyon testi de o gün 90/90 geçti.

## Bilinen hatalar ve kısıtlar (açık)

| # | Konu | Etkisi | Neden şimdilik bırakıldı / çözüm fikri |
|---|---|---|---|
| B1 | Hafta 9'dan önce başlatılıp hâlâ "devam ediyor" durumunda kalan eski oturumlarda soru başlangıç zamanı yok | Bu eski oturumlarda süre dolmuyor | Sadece eski veriyi etkiliyor; öğretmen eski oturumu bitirebilir |
| B2 | Giriş sayfasında IP bazlı hız sınırı yok | Biri başkasının e-postasıyla 5 yanlış deneme yapıp hesabı 5 dk kilitleyebilir | `AddRateLimiter` zaten var; giriş için de politika eklenebilir |
| B3 | SignalR tek sunucuda çalışıyor | Birden fazla sunucuya dağıtılırsa olaylar diğer sunucudaki öğrencilere gitmez | Ölçeklemede Redis backplane ya da Azure SignalR |
| B4 | SQLite | Çok sayıda sınıf aynı anda yazarsa yavaşlayabilir | Büyük kullanımda SQL Server / PostgreSQL (EF Core sayesinde az değişiklik) |
| B5 | Ücretsiz tünel (demo linki) | Adres ara sıra değişebiliyor | Kalıcı dağıtımda sabit adres (Hafta 14, `docs/dagitim.md`) |
