# Kısa Güvenlik Notu — QuizArena (Hafta 5, Hafta 9-14'te güncellendi; final v1.0.0)

## Alınan önlemler

| Tehdit (OWASP Top 10 2021) | Önlem | Kod |
|---|---|---|
| **A07 Kimlik doğrulama hataları** — parola tahmini, kaba kuvvet | Parola politikası (≥8, büyük/küçük harf, rakam); 5 hatalı denemede 5 dk kilit; genel hata mesajı ("E‑posta veya parola hatalı") | `UserValidator`, `AuthService.LoginAsync` |
| **A02 Kriptografik hatalar** — parola sızıntısı | Parolalar BCrypt (maliyet 11, rastgele tuz) ile özetlenir, düz metin hiçbir yerde tutulmaz/loglanmaz | `Helpers/PasswordHelper.cs` |
| **A01 Erişim kontrolü** — yetkisiz sayfa/kayıt erişimi | Sunucu tarafı rol kontrolü `[Authorize(Roles=…)]`; her quiz/soru işleminde sahiplik kontrolü (IDOR'a karşı); `TeacherId` formdan değil oturumdan alınır | `QuizController`, `QuizService.CheckOwner` |
| Yetki yükseltme — herkesin öğretmen olması | Öğretmen kaydı davet kodu ister; kod yapılandırmadan gelir, boşsa öğretmen kaydı kapalı | `AuthService.RegisterAsync`, `AuthSettings` |
| Oturum çalınması | Çerez: HttpOnly (JS okuyamaz), ASP.NET Core tarafından şifreli ve imzalı; 2 saat süre, kullandıkça yenilenir | `Program.cs` |
| CSRF (siteler arası istek sahteciliği) | Tüm POST isteklerinde antiforgery token zorunlu (`AutoValidateAntiforgeryTokenAttribute`) — token'sız istek 400 alır | `Program.cs` |
| Açık yönlendirme (open redirect) | Giriş sonrası `ReturnUrl` sadece yerel adresse kullanılır (`Url.IsLocalUrl`) | `AccountController.Login` |
| **A03 Enjeksiyon** — SQL / XSS | EF Core parametreli sorgular üretir (elle SQL birleştirme yok); Razor çıktıyı otomatik HTML‑encode eder | Tüm repository'ler ve view'lar |
| Kullanıcı tespiti (user enumeration) | E‑posta yanlış da olsa parola yanlış da olsa aynı mesaj gösterilir ("E‑posta veya parola hatalı") | `AuthService.LoginAsync` |
| **A05 Güvenlik yapılandırması** — gizli bilgi sızıntısı | `appsettings.json` içinde gizli bilgi yok; geliştirme davet kodu sadece `appsettings.Development.json`'da; üretimde ortam değişkeni `Auth__TeacherInviteCode`. `.env`, `*.db` .gitignore'da | `.gitignore`, `appsettings*.json` |
| KVKK | Örnek veriler tamamen sentetik ("Demo …", `@quizarena.test`) | `DbInitializer` |
| **Hafta 9** · Gerçek zamanlı bağlantıya yetkisiz erişim | Hub'da `[Authorize]` (giriş çereziyle doğrulama); gruba sadece oturumun öğretmeni ve katılımcıları girebilir (`CanWatchAsync`); olaylarda doğru cevap yok | `QuizHub.cs` |
| **Hafta 9** · Hile (süre, çift cevap, uydurma şık) | Süre sunucu saatiyle ölçülür; bir soruya bir cevap (servis + UNIQUE indeks); şık numarası sunucuda kontrol edilir; doğru cevap soru kapanana kadar hiçbir ekrana gitmez | `SessionService.SubmitAnswerAsync` |
| **Hafta 9** · Hizmet engelleme / spam | Hız sınırı: cevap ve güç kartı isteği kullanıcı başına 10 sn'de 10 (aşarsa 429); AI üretimi öğretmen başına dakikada 5 | `Program.cs` → `AddRateLimiter` |
| **Hafta 10** · API anahtarının sızması | Anahtar sadece `QUIZARENA_AI_API_KEY` ortam değişkeninde; kodda, `appsettings*.json`'da ve GitHub'da yok. Entegrasyon testi anahtarı geçici olarak gizler | `Program.cs`, `AiSettings.cs` |
| **Hafta 10** · İstem enjeksiyonu (prompt injection) / hatalı AI çıktısı | Konu en fazla 100 karakter, satır sonları siliniyor; AI çıktısı JSON olarak ayrıştırılıp 10 kurala göre doğrulanıyor; öğretmen onaylamadan quize eklenmiyor; modele öğrenci bilgisi gönderilmiyor (sadece konu) | `AiPromptBuilder`, `AiOutputValidator`, `AiController` |
| **Hafta 11** · Güç kartı hilesi | Kart türü sunucuda kontrol; her kart bir kez ve bir soruda tek kart (servis + UNIQUE indeks + CHECK); cevaptan sonra kart yok; 50:50 ile elenen şık sunucuda da reddediliyor | `UsePowerCardAsync`, `PowerCardUses` tablosu |
| **Hafta 12** · Raporun başkasına görünmesi / CSV enjeksiyonu | Rapor ve CSV sadece oturumun öğretmenine (değilse 404); CSV'de `=`, `+`, `-`, `@` ile başlayan hücreler Excel formülü sayılmasın diye başına `'` ekleniyor | `SessionService.GetReportAsync`, `ReportCsvExporter.Escape` |
| **Hafta 14** · Tıklama hırsızlığı (clickjacking), tür tahmini, bilgi sızıntısı | Güvenlik başlıkları: `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `Permissions-Policy`; Production'da HSTS ve genel hata sayfası, demo bilgileri gizli | `Infrastructure/SecurityHeadersMiddleware.cs`, `Program.cs` |
| **Hafta 14** · Üçüncü tarafa veri gitmesi (KVKK) | Yazı tipi Google Fonts yerine kendi sunucumuzda: öğrencinin IP adresi dışarıya gitmiyor | `wwwroot/lib/nunito/` |
| **v1.1** · Formu değiştirerek kural dışı soru kaydetme (Doğru/Yanlış'a başka şık, ankete puan, uydurma tür) | Sunucu türe göre düzeltiyor (`Prepare`) ve doğruluyor; tür veritabanında CHECK ile sınırlı. Öğrenciye sadece tür gidiyor, doğru şık bilgisi yine yok | `QuestionTypeRules`, `QuizValidator`, `CK_Questions_Type` |
| **v1.2** · Zararlı dosya yükleme (resim gibi görünen script, SVG içinde JavaScript, `../` ile başka klasöre yazma), formdan uydurma resim adresi | Tür dosyanın ilk baytlarından kontrol ediliyor (PNG/JPG/GIF/WEBP), SVG yok, 2 MB sınırı, rastgele dosya adı, adres deseni kontrolü; `nosniff` başlığı (Hafta 14) tarayıcının türü tahmin etmesini engelliyor | `ImageRules`, `QuizController.SaveUploadedImageAsync` |
| **v1.2** · Yazılı cevapta doğru cevabın sızması | Kabul edilen cevaplar öğrenciye giden veride hiç yok (şık listesi boş); karşılaştırma sunucuda | `SessionService.GetCurrentQuestion`, `SubmitTextAnswerAsync` |

## Bilinen sınırlamalar / sonraki adımlar

- **HTTPS:** Yayına alırken çerez için `Cookie.SecurePolicy = Always` ayarlanmalı ve HTTPS zorunlu olmalı (Hafta 14).
- **Rol değişince oturum:** Çerezdeki rol, oturum süresi dolana kadar geçerli. Rol/şifre değişikliğinde oturumu düşürmek için "security stamp" kontrolü eklenebilir.
- **Kilitleme ile hizmet engelleme:** Saldırgan başkasının e‑postasıyla bilerek 5 hatalı deneme yapıp hesabı kilitleyebilir. Hafta 9'da `AddRateLimiter` eklendi (cevap ve AI için); giriş sayfasına da IP bazlı sınır eklenebilir.
- **Parola sıfırlama** henüz yok (e‑posta servisi gerektirir).
- Hafta 7: Katılım kodu 6 karakter ve rastgele (karışan 0/O, 1/I yok), benzersizliği kontrol ediliyor. Katılım sadece giriş yapmış öğrenciyle; `UserId` formdan değil giriş çerezinden alınıyor. Öğrenci ekranına doğru cevap bilgisi gönderilmiyor.
