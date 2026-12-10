# Teknik Dokümantasyon — QuizArena

> Final sürüm **v1.0.0** (Hafta 15) · güncel **v1.2.0** (v1.1: soru türleri ve cevap serisi, bkz. [kahoot-analizi.md](kahoot-analizi.md); v1.2: rozet, bilgi kartı, yazılı cevap, takım, resim, bkz. [cesitlilik-v1.2.md](cesitlilik-v1.2.md)). Kurulum için [README](../README.md), dağıtım için [dagitim.md](dagitim.md), kullanım için [kullanim-kilavuzu.md](kullanim-kilavuzu.md).

## 1. Genel bakış

QuizArena, sınıf içinde canlı quiz yarışması yapmak için yazılmış bir ASP.NET Core MVC web uygulamasıdır. Öğretmen quiz hazırlar (elle ya da yapay zekâ yardımıyla), canlı oturum açar; öğrenciler 6 haneli katılım koduyla telefon ya da bilgisayardan bağlanıp süreye karşı yarışır. Ekranlar WebSocket (SignalR) ile anlık güncellenir. Oturum sonunda soru zorluk analizi ve sınıf raporu çıkar.

| Rol | Yapabildikleri |
|---|---|
| **Öğretmen** | Quiz oluşturma/düzenleme/kopyalama/yayınlama, soru ekleme (elle ya da AI), canlı oturum açma ve yönetme, sonuç raporu ve CSV |
| **Öğrenci** | Kodla oturuma katılma, cevap verme, güç kartı kullanma, lider tablosunu ve kendi sonucunu görme |

## 2. Mimari

Dört projeli katmanlı mimari. Bağımlılık tek yönlü: **Web → Business → Data → Entities**.

![Mimari](mimari.png)

| Proje | Sorumluluk | Önemli klasörler |
|---|---|---|
| `QuizArena.Entities` | Tablo sınıfları ve enum'lar (iş mantığı yok) | `Enums/` (UserRole, SessionStatus, PowerCardType) |
| `QuizArena.Data` | EF Core `DbContext`, Fluent API (ilişki, indeks, CHECK), repository'ler, migration'lar, örnek veri | `Repositories/`, `Migrations/`, `Seed/` |
| `QuizArena.Business` | İş kuralları, doğrulama, sahiplik kontrolü, DTO'lar | `Services/`, `Validation/`, `Ai/`, `Scoring/`, `Analysis/`, `Common/` |
| `QuizArena.Web` | Controller'lar, Razor View'lar, çerez kimlik doğrulama, SignalR hub'ı, ara katmanlar | `Controllers/`, `Views/`, `Hubs/`, `Infrastructure/`, `wwwroot/` |
| `tests/QuizArena.Tests` | xUnit birim ve entegrasyon testleri | `Unit/`, `Integration/`, `Helpers/` |

**Neden katmanlı?** Her katmanın tek işi var; iş kuralları (Business) arayüzden bağımsız, bu yüzden bellekte veritabanıyla test edilebiliyor. Veritabanı değişse (ör. SQL Server) sadece Data katmanında bir satır değişiyor.

## 3. Modüller

| Modül (hafta) | Ne yapar | Ana sınıflar |
|---|---|---|
| Kullanıcı (5) | Kayıt, giriş, BCrypt parola, 5 hatalı denemede 5 dk kilit, rol (öğretmen davet koduyla) | `AuthService`, `UserValidator`, `PasswordHelper`, `AccountController` |
| Quiz yönetimi (6) | Quiz/soru CRUD, 2–6 şık tek doğru, sıralama, yayınlama, oturumda kullanılan quizi kilitleme, kopyalama | `QuizService`, `QuizValidator`, `QuizController` |
| Canlı oturum (7) | Oturum açma, 6 haneli kod, katılım, başlat/sonraki/bitir/iptal | `SessionService`, `SessionController`, `StudentController` |
| Gerçek zamanlı (9) | SignalR hub, oturum grupları, olay yayını, yeniden bağlanma, yedek polling, cevap verme, süre, hız sınırı | `QuizHub`, `SessionNotifier`, `site.js → connectToSession` |
| AI soru üretimi (10) | İstem → Claude API → JSON ayrıştırma → doğrulama → öğretmen onayı; anahtar yoksa demo | `AiQuestionService`, `AiPromptBuilder`, `AiOutputValidator`, `AnthropicAiClient`, `DemoAiClient` |
| Puan ve lider tablosu (11) | Süre bonuslu puan, sıralama, güç kartları (2x, 50:50, +10 sn) | `ScoreCalculator`, `LeaderboardBuilder`, `PowerCardRules` |
| Sonuç analizi (12) | Toplulaştırma, zorluk, en çok seçilen yanlış, grafikler, CSV | `SessionReportBuilder`, `ReportCsvExporter`, `Views/Session/Report.cshtml` |
| Test (13) | 124 birim + 37 entegrasyon + 144 kontrollük uçtan uca test (v1.2) | `tests/QuizArena.Tests`, `scripts/*-test*.ps1` |
| Dağıtım (14) | Sağlık kontrolü, güvenlik başlıkları, yayın paketi, temiz kurulum testi | `DatabaseHealthCheck`, `SecurityHeadersMiddleware`, `scripts/yayin-paketi.ps1` |
| Soru türleri ve seri (v1.1) | Çoktan seçmeli / Doğru-Yanlış / Anket; 🔥 cevap serisi (puansız) | `QuestionTypeRules`, `StreakCalculator`, `site.js → setupQuestionTypeForm` |
| Çeşitlilik (v1.2) | Yazılı cevap, bilgi kartı, resimli soru, takım modu, rozetler, takma ad önerici | `QuestionTypeRules`, `ImageRules`, `TeamRules`, `BadgeCalculator`, `NicknameGenerator` |

## 4. Veri modeli

8 tablo. Ayrıntı ve Mermaid diyagramı: [er-diyagrami.md](er-diyagrami.md) · EF'nin ürettiği SQL: [database/migration.sql](database/migration.sql)

![ER diyagramı](er-diyagrami.png)

Önemli kurallar veritabanı seviyesinde de var:
- `Users.Email`, `QuizSessions.JoinCode` **UNIQUE**
- `Participants (SessionId, Nickname)` **UNIQUE** (aynı takma ad iki kez yok; aynı öğrencinin iki kez katılmasını servis engelliyor)
- CHECK kuralları: rol `IN (1,2)`, süre `BETWEEN 5 AND 300`, puan `BETWEEN 0 AND 5000`, soru türü `IN (0,1,2,3,4)` (v1.1/v1.2), takım sayısı `0` ya da `2–4`, takım no `1–4` (v1.2)
- `ParticipantAnswers (ParticipantId, QuestionId)` **UNIQUE** (bir soruya bir cevap)
- `PowerCardUses (ParticipantId, CardType)` ve `(ParticipantId, QuestionId)` **UNIQUE**; `CardType IN (1,2,3)` **CHECK**
- Silme davranışı: oturum silinince katılımcılar, cevaplar ve kartlar da silinir (Cascade); soru, cevabı varken silinemez (Restrict).

Migration'lar: `InitialCreate` (Hafta 4) → `Hafta9_SoruBaslangicZamani` → `Hafta11_GucKartlari` → `V11_SoruTurleri` (v1.1: `Questions.Type`, eski sorular 0 = çoktan seçmeli) → `V12_Cesitlilik` (v1.2: `Questions.ImagePath`, `ParticipantAnswers.AnswerText`, `QuizSessions.TeamCount`, `Participants.TeamNo`). Site açılırken eksik migration'lar kendiliğinden uygulanır (`DbInitializer`).

## 5. HTTP uç noktaları

Bütün POST istekleri CSRF anahtarı ister (`AutoValidateAntiforgeryToken`). "Rol" sütunu: 🌐 herkes, 👤 giriş yapmış, 🧑‍🏫 öğretmen, 🧒 öğrenci.

### Hesap ve genel

| Yöntem | Adres | Rol | Açıklama |
|---|---|---|---|
| GET | `/` | 🌐 | Ana sayfa (giriş yapmışsa paneline yönlenir) |
| GET/POST | `/Account/Register` | 🌐 | Kayıt (öğretmen için davet kodu) |
| GET/POST | `/Account/Login` | 🌐 | Giriş (5 hatalı denemede kilit) |
| POST | `/Account/Logout` | 👤 | Çıkış |
| GET | `/Home/StatusCodePage?code=404` | 🌐 | 403/404/429 sayfaları |
| GET | `/saglik` | 🌐 | Sağlık kontrolü: `Healthy` / `Unhealthy` (Hafta 14) |

### Quiz (öğretmen)

| Yöntem | Adres | Açıklama |
|---|---|---|
| GET | `/Quiz` | Quizlerim |
| GET | `/Quiz/Details/{id}` | Quiz ve soruları |
| GET/POST | `/Quiz/Create`, `/Quiz/Edit/{id}` | Quiz oluştur/düzenle |
| POST | `/Quiz/Delete/{id}`, `/Quiz/Publish/{id}?publish=true`, `/Quiz/Duplicate/{id}` | Sil, yayınla/kaldır, kopyala |
| GET/POST | `/Quiz/AddQuestion?quizId=&type=`, `/Quiz/EditQuestion/{id}` | Soru ekle/düzenle. `type`/`Type`: 0 çoktan seçmeli, 1 doğru/yanlış, 2 anket (v1.1) |
| POST | `/Quiz/DeleteQuestion/{id}`, `/Quiz/MoveQuestion/{id}` | Soru sil, sırasını değiştir |
| GET/POST | `/Ai/Generate?quizId=` | AI ile soru üret (önizleme). Hız sınırı: dakikada 5 |
| POST | `/Ai/AddSelected` | Seçilen AI sorularını ekle |

### Oturum (öğretmen)

| Yöntem | Adres | Açıklama |
|---|---|---|
| GET | `/Session` | Oturumlarım |
| POST | `/Session/Create?quizId=` | Oturum aç (6 haneli kod) |
| GET | `/Session/Host/{id}` | Öğretmen ekranı (kod, sayaç, lider tablosu) |
| GET | `/Session/State/{id}` | **JSON**: `{ status, currentQuestionIndex, participants, answeredCount }` (yedek polling) |
| POST | `/Session/Start/{id}`, `/Session/Next/{id}`, `/Session/Finish/{id}`, `/Session/Cancel/{id}` | Oturum akışı |
| POST | `/Session/SetTeams/{id}` | v1.2 takım modu (`teamCount`: 0, 2, 3, 4; sadece bekleme salonunda) |
| GET | `/Session/Report/{id}` | Sonuç raporu (sadece biten oturum) |
| GET | `/Session/ExportStudents/{id}`, `/Session/ExportQuestions/{id}` | CSV indir |

### Öğrenci

| Yöntem | Adres | Açıklama |
|---|---|---|
| GET | `/Student` | Panel (kodla katıl, katıldığım oturumlar) |
| POST | `/Student/Join` | Katıl (`Join.JoinCode`, `Join.Nickname`) |
| GET | `/Student/Play/{id}` | Oyun ekranı |
| POST | `/Student/Answer/{id}` | Cevap (`optionIndex`: 0 = A). Hız sınırı: 10 sn'de 10 |
| POST | `/Student/UsePowerCard/{id}` | Güç kartı (`cardType`: 1, 2, 3) |
| POST | `/Student/AnswerText/{id}` | v1.2 yazılı cevap (`answerText`, en fazla 100 karakter). Hız sınırı: cevapla aynı |
| GET | `/Student/SuggestNickname` | v1.2 **JSON**: `{ nickname }` |
| GET | `/Student/PlayState/{id}` | **JSON**: `{ status, currentQuestionIndex, participantCount }` |
| GET | `/Student/Leaderboard/{id}` | **JSON**: `{ myRank, myScore, top: [{ rank, nickname, score, streak, team }], teams: [{ rank, teamNo, name, icon, score, members }] }` (`streak` v1.1, `team`/`teams` v1.2) |

### Gerçek zamanlı (SignalR) — `/hubs/quiz`

| Yön | Ad | Veri | Ne zaman |
|---|---|---|---|
| İstemci → sunucu | `JoinSession(sessionId)` | oturum no | Sayfa açılınca; sadece oturumun öğretmeni ve katılımcıları |
| Sunucu → istemci | `StateChanged` | `{ sessionId }` | Başlat / sonraki soru / bitir / iptal |
| Sunucu → istemci | `ParticipantsChanged` | takma ad listesi | Öğrenci katılınca |
| Sunucu → istemci | `AnswerCountChanged` | `{ answered, total }` | Cevap gelince |
| Sunucu → istemci | `LeaderboardChanged` | `[{ rank, nickname, score }]` | Herkes cevaplayınca (soru kapandı) |

Hiçbir olayda doğru cevap yok. Bağlantı: `withAutomaticReconnect([0, 2000, 5000, 10000, 20000])`, sunucu zaman aşımı 30 sn, kurulamazsa 3 sn'lik polling.

### Dış servis — Claude API (Hafta 10)

`POST {Ai:ApiUrl}` · başlıklar `x-api-key` (ortam değişkeninden), `anthropic-version: 2023-06-01` · zaman aşımı 30 sn. Cevaptaki `content[].text` alanı okunur, içindeki JSON `AiOutputValidator` ile doğrulanır. İstem: [haftalar/hafta-10.md](haftalar/hafta-10.md).

## 6. Önemli iş kuralları (özet)

| Alan | Kural | Yer |
|---|---|---|
| Soru | 2–6 şık, tam 1 doğru, aynı şık iki kez yok, süre 5–300 sn, puan 0–5000 | `QuizValidator` |
| Soru türü (v1.1) | Doğru/Yanlış: şıklar her zaman "Doğru"/"Yanlış", tek doğru. Anket: doğru yok, puan 0, kart yok, raporda başarıya katılmaz | `QuestionTypeRules`, `SessionReportBuilder` |
| Soru türü (v1.2) | Yazılı cevap: ≥1 kabul edilen cevap, hepsi doğru, öğrenciye gönderilmez, eşleşme Türkçe küçük harf + boşluk/noktalama önemsiz, 50:50 yok. Bilgi kartı: şık/puan/cevap yok, hesaplara girmez | `QuestionTypeRules`, `SubmitTextAnswerAsync` |
| Resim (v1.2) | PNG/JPG/GIF/WEBP (ilk baytlara göre), ≤ 2 MB, SVG yok, rastgele ad; adres deseni kontrol edilir | `ImageRules`, `QuizController` |
| Takım (v1.2) | 0 ya da 2–4 takım, sadece başlamadan; katılım sırasıyla dengeli; puan = ortalama | `TeamRules`, `SetTeamCountAsync` |
| Rozet (v1.2) | 7 rozet, cevaplardan hesaplanır, puan vermez; "en" rozetleri ≥ 2 öğrenci | `BadgeCalculator` |
| Seri (v1.1) | Kapanmış puanlı sorularda üst üste doğru sayısı; yanlış/boş sıfırlar, anket atlanır; **puan vermez** | `StreakCalculator`, `LeaderboardBuilder` |
| Quiz | Oturumda kullanılan quizin soruları değişmez (kopyalanır); açık oturumu olan quiz yayından kaldırılamaz | `QuizService` |
| Katılım | Takma ad 2–20 karakter, oturumda benzersiz (Türkçe harf duyarlı), en fazla 50 kişi | `SessionService.JoinAsync` |
| Cevap | Oturum aktif, bir soruya bir cevap, geçerli şık, süre + 2 sn içinde (süre sunucuda ölçülür) | `SubmitAnswerAsync` |
| Puan | Doğru: puanın yarısı + hız bonusu; 2x kartıyla ikiye katlanır; yanlış 0 | `ScoreCalculator` |
| Gizlilik | Doğru cevap ve açık sorunun puanı soru kapanana kadar hiçbir ekrana gitmez | `GetHostViewAsync`, `LeaderboardBuilder` |
| Güç kartı | Her biri oturumda 1 kez, soruda en fazla 1, cevaptan önce, 50:50 en az 3 şıkta | `UsePowerCardAsync` |
| AI | 10 doğrulama kuralı + öğretmen onayı; konu en fazla 100 karakter | `AiOutputValidator`, `AiController` |
| Rapor | Sadece oturumun öğretmeni, sadece biten oturum; boş cevaplar paydada | `GetReportAsync`, `SessionReportBuilder` |

## 7. Yapılandırma ve ortam değişkenleri

ASP.NET Core ayarları önce `appsettings.json`, sonra `appsettings.{Ortam}.json`, en son **ortam değişkenleri**nden okur (sonraki öncekini ezer). Ortam değişkeninde `:` yerine `__` (iki alt çizgi) yazılır.

| Ayar | Ortam değişkeni | Varsayılan | Açıklama |
|---|---|---|---|
| Ortam | `ASPNETCORE_ENVIRONMENT` | `Production` | `Development`'ta demo veri ve demo hesap bilgisi görünür |
| Adres | `ASPNETCORE_URLS` | `launchSettings` | Ör. `http://0.0.0.0:5000` |
| Veritabanı | `ConnectionStrings__Default` | `Data Source=quizarena.db` | SQLite dosya yolu |
| Öğretmen davet kodu | `Auth__TeacherInviteCode` | boş (öğretmen kaydı kapalı) | Gizli; depoya yazılmaz (geliştirmede `OGRETMEN-2026`) |
| Örnek veri | `Database__SeedDemoData` | `false` | Sadece geliştirmede `true` |
| AI anahtarı | `QUIZARENA_AI_API_KEY` | yok → demo modu | **Sadece** ortam değişkeni |
| AI modeli | `Ai__Model` | `claude-haiku-5-5` | |

## 8. Güvenlik

Özet: BCrypt parola özeti, hesap kilidi, rol ve sahiplik kontrolü (her serviste), CSRF, `HttpOnly` çerez, hız sınırı (cevap ve AI), SignalR'da `[Authorize]` + grup yetkisi, CSV formül enjeksiyonu önlemi, güvenlik başlıkları (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`), HSTS (Production), gizli bilgiler ortam değişkeninde, yazı tipleri kendi sunucumuzda (öğrencinin IP'si üçüncü tarafa gitmiyor). Ayrıntı: [guvenlik-notu.md](guvenlik-notu.md)

## 9. Testler

| Katman | Sayı | Nasıl çalışır |
|---|---|---|
| Birim | 124 | `dotnet test` ya da `scripts\birim-testleri.bat` |
| Entegrasyon (bellekte SQLite) | 37 | aynı |
| Uçtan uca (site açılır) | 144 kontrol | `scripts\entegrasyon-testi.bat` |
| Temiz kurulum | 8 adım | `scripts\temiz-kurulum-testi.bat` |

Ayrıntı: [haftalar/hafta-13.md](haftalar/hafta-13.md) · Hatalar: [hata-kaydi.md](hata-kaydi.md)

## 10. Bilinen kısıtlar

SignalR tek sunucuda (ölçeklemede Redis backplane gerekir), SQLite (çok yoğun kullanımda SQL Server/PostgreSQL), giriş sayfasında IP bazlı hız sınırı yok. Tam liste: [hata-kaydi.md](hata-kaydi.md#bilinen-hatalar-ve-kısıtlar-açık).
