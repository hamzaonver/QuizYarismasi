# Hafta 14 — Dokümantasyon, Arayüz İyileştirme ve Dağıtım Hazırlığı

**Amaç:** Teknik dokümantasyonu tamamlamak, kullanılabilirliği iyileştirmek ve dağıtıma hazırlamak.

**Sürüm:** `v0.14.0` · Sürüm geçmişi: [CHANGELOG.md](../../CHANGELOG.md)

## Yapılan teknik çalışmalar

| PDF'teki görev | Ne yaptım | Nerede |
|---|---|---|
| README ve kurulum yönergesi | README baştan yazıldı: özellikler, ekran görüntüleri, **3 komutluk hızlı başlangıç**, demo hesaplar, ortam değişkenleri tablosu, testler, dağıtım, proje yapısı, belge listesi. Eski "migration oluştur" adımı kaldırıldı (migration'lar zaten projede, site açılırken kendiliğinden uygulanıyor) | [README.md](../../README.md), `docs/ekran-goruntuleri/` |
| Teknik dokümantasyon | Mimari, modüller, veri modeli, **bütün HTTP uç noktaları ve SignalR olayları (API)**, iş kuralları, ayarlar, güvenlik, testler, kısıtlar tek belgede. ER ve mimari diyagramları güncellendi (PowerCardUses, SignalR, AI), `migration.sql` yeniden üretildi | [teknik-dokumantasyon.md](../teknik-dokumantasyon.md), `mimari.md/png`, `er-diyagrami.md/png`, `database/migration.sql` |
| Kullanım kılavuzu | Öğretmen ve öğrenci için ekran görüntülü adım adım anlatım + sık sorulanlar | [kullanim-kilavuzu.md](../kullanim-kilavuzu.md) |
| Arayüz / kullanılabilirlik | **Klavyeyle cevap** (1–4 / A–D, butonlarda numara), **"İçeriğe geç"** bağlantısı, ekran okuyucu etiketleri (`aria-label`, `role="status"`, `aria-live`), görünür **odak çerçevesi**, **hareket azaltma** (`prefers-reduced-motion`), yazı tipi kendi sunucumuzda | `_Layout.cshtml`, `Student/Play.cshtml`, `site.js → enableAnswerKeys`, `site.css`, `wwwroot/lib/nunito/` |
| Ortam değişkenleri | Bütün gizli/değişken ayarlar ortam değişkeniyle verilebiliyor; tablo README'de ve teknik belgede | `Program.cs`, `appsettings.json` (gizli bilgi yok) |
| Dağıtım hazırlığı | **Yayın paketi** (`yayin-paketi.bat` → Release + `BASLAT.bat`), **sağlık kontrolü** `/saglik`, **güvenlik başlıkları**, Production'da demo bilgileri gizli, dağıtım rehberi ve kontrol listesi | `scripts/yayin-paketi.ps1`, `Infrastructure/DatabaseHealthCheck.cs`, `Infrastructure/SecurityHeadersMiddleware.cs`, [dagitim.md](../dagitim.md) |
| Kurulumu temiz ortamda doğrulama | `temiz-kurulum-testi.bat`: projeyi bin/obj/veritabanı olmadan boş bir klasöre kopyalayıp README adımlarını uyguluyor (restore → build → test → çalıştır → sayfa ve sağlık kontrolü) ve klasörü siliyor | `scripts/temiz-kurulum-testi.ps1` |

## Arayüz iyileştirmeleri (önce / sonra)

| Önce | Sonra | Neden |
|---|---|---|
| Sadece fareyle/dokunarak cevap | 1–4 ya da A–D tuşları; butonda numara | Bilgisayardan oynayanlar için hızlı; fare kullanamayanlar için erişilebilir |
| Klavyeyle her sayfada menüyü baştan gezmek gerekiyordu | İlk Tab'da "İçeriğe geç" | Erişilebilirlik temeli (WCAG "blokları atlama") |
| Şıklar ekran okuyucuda sadece "A", "B" | "A şıkkı: Ankara (seçtiğin)", "B şıkkı: ... (elendi)" | Görme engelli öğrenci de oynayabilsin |
| Bağlantı durumu sadece renkle | `role="status"` + `aria-live`: değişince okunur | Renk tek başına bilgi taşımasın |
| Google Fonts'tan yazı tipi | Yazı tipi kendi sunucumuzda | İnternet yokken (okul ağı) de çalışır; öğrencinin IP'si Google'a gitmez (KVKK) |
| Animasyonlar herkese açık | Sistemde "hareketi azalt" açıksa kapalı | Hareket hassasiyeti olanlar için |

## Test

- `scripts\entegrasyon-testi.bat` → yeni **"12) Hafta 14"** bölümü: `/saglik` Healthy, güvenlik başlıkları, "İçeriğe geç", yazı tipi kendi sunucumuzda. Toplam **95 kontrol**.
- Tarayıcı testi: ilk Tab "İçeriğe geç"e gidiyor; öğrenci ekranında **B** tuşu B şıkkını seçiyor.
- Yayın paketi Production ortamında çalıştırıldı: `/saglik` → Healthy, demo hesap bilgileri görünmüyor, 404 sayfası çalışıyor, öğretmen kaydı sadece davet koduyla.
- `scripts\temiz-kurulum-testi.bat` → README ile proje sıfırdan kuruluyor.

## Gösterilecek ilerleme

**Dokümantasyondan yola çıkarak kurulum ve kullanım:** GitHub'da README'yi aç → "Hızlı başlangıç"taki komutları çalıştır (ya da `temiz-kurulum-testi.bat`) → site açılır → [kullanım kılavuzu](../kullanim-kilavuzu.md)'ndaki adımlarla öğretmen + öğrenci akışı → klavyeyle cevap ver → `yayin-paketi.bat` ile yayın paketi → `BASLAT.bat`.

## Kontrol kriterleri

- [x] README ile proje kurulabiliyor → `temiz-kurulum-testi.bat`
- [x] Dokümantasyon güncel → README, teknik belge, diyagramlar, migration.sql, kullanım kılavuzu, dağıtım rehberi v0.14.0'a göre
- [x] Gizli anahtar depoda yok → davet kodu ve AI anahtarı ortam değişkeninde; `appsettings.json`'da boş; yayın paketine `appsettings.Development.json` ve veritabanı konmuyor

---

## Sözlü sınav soruları — cevaplar

### 1) README'de hangi bölümler olmalı?

> "Projeyi hiç görmemiş biri README'yi okuyup projeyi çalıştırabilmeli. Benim README'de sırasıyla: **ne olduğu** (bir paragraf + ekran görüntüsü), **özellikler**, **hızlı başlangıç** (gereksinim + 3 komut), **demo hesaplar**, **yapılandırma** (ortam değişkenleri tablosu), **testler** ve nasıl çalıştırılacağı, **dağıtım**, **proje yapısı**, **belgelerin listesi**, **teknolojiler**, yol haritası, yapay zekâ kullanımı ve **lisanslar** var. Önce en önemli şey (nasıl çalıştırırım), ayrıntılar ayrı belgelerde ve README'den bağlantılı."

📂 Göster: [README.md](../../README.md)

### 2) Ortam değişkenlerini neden kullanıyorsun?

> "İki sebeple: **Güvenlik** ve **esneklik**. Öğretmen davet kodu ve yapay zekâ anahtarı gizli; koda ya da `appsettings.json`'a yazsam GitHub'a gider ve herkes görür. Ortam değişkeninde olunca sadece o bilgisayarda kalıyor. Esneklik: aynı paket hem benim bilgisayarımda hem okul sunucusunda çalışıyor; sadece ortam değişkenleri değişiyor (veritabanı yolu, port, Production/Development). ASP.NET Core ayarları önce `appsettings.json`'dan, sonra ortam değişkenlerinden okuyor; ortam değişkeni dosyadakini eziyor. Ortam değişkeninde `:` yerine `__` yazılıyor, mesela `Auth__TeacherInviteCode`."

📂 Göster: README "Yapılandırma" tablosu, `Program.cs` → `Environment.GetEnvironmentVariable(AiSettings.ApiKeyEnvironmentVariable)`, `appsettings.json` (davet kodu boş)

### 3) Projeni başka biri nasıl çalıştırır?

> "README'deki 3 komutla: `git clone`, `cd`, `dotnet run --project src/QuizArena.Web`. Tek gereksinim .NET 8 SDK. Veritabanı programı kurmaya gerek yok: SQLite tek bir dosya ve site ilk açılışta tabloları migration'larla kendisi oluşturuyor, örnek veriyi de yüklüyor. Demo hesaplar README'de yazıyor. Visual Studio kullanan `QuizArena.sln`'i açıp F5'e basıyor.
>
> Bunun gerçekten çalıştığını `temiz-kurulum-testi.bat` ile doğruladım: projeyi derleme çıktıları ve veritabanı olmadan boş bir klasöre kopyalıyor, bu adımları uyguluyor, testleri çalıştırıyor, siteyi açıp sağlık kontrolüne bakıyor. Okulda kalıcı kurmak için de `yayin-paketi.bat` var; çıkan klasör başka bilgisayara kopyalanıp `BASLAT.bat` ile açılıyor."

📂 Göster: README "Hızlı başlangıç", `scripts/temiz-kurulum-testi.ps1`

### 4) Hangi kullanılabilirlik iyileştirmesini yaptın?

> "En önemlisi **klavyeyle cevap verme**: öğrenci 1–4 ya da A–D tuşuna basınca o şık seçiliyor, butonların üstünde numara yazıyor. Bilgisayardan oynayan için hızlı, fare kullanamayan için erişilebilir. Ayrıca: sayfanın başında Tab'la çıkan **'İçeriğe geç'** bağlantısı, ekran okuyucu için şık etiketleri ('A şıkkı: Ankara, seçtiğin'), bağlantı durumu değişince okunması (`aria-live`), görünür odak çerçevesi, 'hareketi azalt' ayarı açıksa animasyonların kapanması. Bir de yazı tipini kendi sunucumuza aldım: okul ağında internet zayıfsa ya da Google engelliyse sayfa yine düzgün görünüyor."

📂 Göster: Öğrenci ekranında **B** tuşuna bas; `site.js → enableAnswerKeys`; Tab'a basınca "İçeriğe geç"

### 5) Dağıtımda karşılaşabileceğin bir sorun nedir?

> "Mesela **WebSocket'in engellenmesi**: okul ağı ya da sunucunun önündeki proxy WebSocket'i geçirmezse canlı güncelleme çalışmaz. Ben buna önlem aldım: bağlantı kurulamazsa site 3 saniyelik yoklamaya geçiyor, yani çalışmaya devam ediyor; ama proxy'de WebSocket'i açmak gerekiyor (Nginx'te `Upgrade` başlığı).
>
> Başka sorunlar: veritabanı klasörüne yazma izni olmaması, `Production`'da davet kodu ayarlanmazsa kimsenin öğretmen olamaması, sunucu yeniden başlayınca girişlerin düşmesi (Linux'ta Data Protection anahtarları kalıcı klasöre yazılmalı), Türkçe harf karşılaştırması için sunucuda Türkçe kültür desteği (ICU) olması. Hepsini `dagitim.md`'de tablo halinde yazdım. Sunucunun çalışıp çalışmadığını izlemek için `/saglik` adresi var."

📂 Göster: [dagitim.md](../dagitim.md) → "Dağıtımda karşılaşılabilecek sorunlar"

---

## Teorik kavramlar (kısa)

| Kavram | Kısaca | Projede |
|---|---|---|
| **Teknik dokümantasyon** | Projeyi geliştirecek/kuracak kişi için: mimari, modüller, API, ayarlar | `teknik-dokumantasyon.md`, `mimari.md`, `er-diyagrami.md` |
| **Ortam değişkeni / gizli yönetimi** | Gizli ve ortama göre değişen ayarlar kodun dışında | `Auth__TeacherInviteCode`, `QUIZARENA_AI_API_KEY`, `ConnectionStrings__Default` |
| **Dağıtım** | Uygulamayı kullanıcıların erişeceği yere kurmak | `dotnet publish`, yayın paketi, `BASLAT.bat`, `/saglik`, dağıtım rehberi |
| **Erişilebilirlik** | Engelli kullanıcılar da kullanabilsin (klavye, ekran okuyucu, kontrast, hareket) | Klavyeyle cevap, "içeriğe geç", `aria-*`, odak çerçevesi, `prefers-reduced-motion` |

## Sık yapılan hatalar ve benim önlemim

| Hata | Önlem |
|---|---|
| Eksik/eski README | README v0.14.0'a göre baştan yazıldı; temiz kurulum testi README'yi doğruluyor |
| Gizli anahtarı depoya koymak | Gizliler ortam değişkeninde; yayın paketine geliştirme ayarları girmiyor |
| Dokümantasyonu son güne bırakmak | Her hafta `hafta-XX.md` + AI günlüğü yazıldı; bu hafta hepsi tek teknik belgede toplandı |

## Bu haftanın AI günlüğü

[rapor-ve-ai-gunlugu/hafta-14/](../rapor-ve-ai-gunlugu/hafta-14/)
