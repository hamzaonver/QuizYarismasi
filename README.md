# QuizArena — Sınıf İçi Oyunlaştırılmış Quiz Yarışması

> Bilgisayar Uygulamaları I · Proje P60 · Bingöl Üniversitesi Bilgisayar Programcılığı
> Hazırlayan: Hamza Önver (251161043) · Güncel sürüm: **v0.11.0** · [Sürüm geçmişi](CHANGELOG.md)

Öğretmenin quiz hazırlayıp (isterse yapay zekâ yardımıyla) sınıfta canlı oturum başlattığı, öğrencilerin katılım koduyla bağlanıp süreye karşı yarıştığı web uygulaması. Ekranlar WebSocket ile anlık güncellenir; süre bonuslu puan, canlı lider tablosu ve güç kartları (2x, 50:50, +10 sn) vardır. Oturum sonu analizi sonraki haftalarda eklenecek.

![Mimari](docs/mimari.png)

## Teknolojiler

C# · .NET 8 · ASP.NET Core MVC · Entity Framework Core 8 · SQLite · BCrypt · Bootstrap 5 · SignalR (WebSocket, Hafta 9) · Claude API (yapay zekâ ile soru üretimi, Hafta 10)

## Kurulum

### Gereksinimler
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 (17.8+) **veya** VS Code + C# Dev Kit
- (İsteğe bağlı) [DB Browser for SQLite](https://sqlitebrowser.org/) — veritabanını görmek için

### İlk kurulum (bir kez)

**Windows (PowerShell):**
```powershell
powershell -ExecutionPolicy Bypass -File scripts\ilk-kurulum.ps1
```
**macOS / Linux:**
```bash
bash scripts/ilk-kurulum.sh
```

Betik şunları yapar: paketleri indirir (`dotnet restore`), `dotnet-ef` aracını kurar, ilk migration'ı oluşturur (`InitialCreate`), migration'ın SQL'ini `docs/database/migration.sql` dosyasına yazar ve projeyi derler.

<details>
<summary>Betik yerine komutları elle çalıştırmak istersen</summary>

```bash
dotnet restore
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef migrations add InitialCreate --project src/QuizArena.Data --startup-project src/QuizArena.Web
dotnet build
```
</details>

> ⚠️ Migration'ı **uygulamayı ilk kez çalıştırmadan önce** oluştur. Migration yokken uygulama şemayı geçici olarak doğrudan oluşturur; sonradan migration eklersen `quizarena.db` dosyasını silip yeniden çalıştır.

### Çalıştırma

```bash
dotnet run --project src/QuizArena.Web
```
ya da Visual Studio'da `QuizArena.sln` → başlangıç projesi **QuizArena.Web** → F5.

İlk çalıştırmada `src/QuizArena.Web/quizarena.db` oluşturulur ve geliştirme ortamında sentetik örnek veriyle doldurulur.

### Demo hesaplar (yalnızca geliştirme ortamı, sentetik veri)

| Rol | E‑posta | Parola |
|---|---|---|
| Öğretmen | `ogretmen@quizarena.test` | `Ogretmen123!` |
| Öğretmen 2 | `ogretmen2@quizarena.test` | `Ogretmen123!` |
| Öğrenci | `ogrenci1@quizarena.test` … `ogrenci4@…` | `Ogrenci123!` |

Yeni öğretmen hesabı açmak için davet kodu (geliştirme): `OGRETMEN-2026`

## Canlı demo linki (Hafta 8)

`scripts\demo-link.bat` → siteyi açar ve ücretsiz bir tünelle (localhost.run, hesap gerekmez) `https://xxxx.lhr.life` gibi paylaşılabilir bir link verir. Link sadece pencere açıkken çalışır ve her seferinde değişir. Ayrıntı: [demo senaryosu](docs/demo-senaryosu.md#demo-linki-hoca-link-isterse)

**Hafta 9-11 gösterimi:** [docs/demo-hafta-09-11.md](docs/demo-hafta-09-11.md) (gerçek zamanlı bağlantı, AI ile soru üretimi, puan/lider tablosu/güç kartları adım adım)

## Testler

| Test | Ne yapar | Nasıl çalıştırılır |
|---|---|---|
| **Entegrasyon testi** (Hafta 8'den beri her hafta büyüyor) | Kayıt → giriş → quiz → oturum → katıl → başlat → cevap (H9) → AI ile soru (H10) → puan, lider tablosu, güç kartları (H11); **80 kontrol**. **Geçici veritabanı** kullanır, gerçek veriye dokunmaz; gerçek yapay zekâyı çağırmaz | `scripts\entegrasyon-testi.bat` (çift tıkla) |
| Hafta 7 testi | Canlı oturum akışını gerçek veritabanında dener, açtığı oturumu iptal eder | `scripts\hafta7-test.bat` |

Sonuçlar `scripts\*-sonuc.txt` dosyalarına yazılır (depoya gitmez).

## Yapılandırma

| Ayar | Dosya / ortam değişkeni | Açıklama |
|---|---|---|
| `ConnectionStrings:Default` | `appsettings.json` | SQLite dosya yolu |
| `Auth:TeacherInviteCode` | `appsettings.Development.json` · üretimde `Auth__TeacherInviteCode` | Öğretmen kayıt kodu (gizli) |
| `Auth:MaxFailedLoginAttempts`, `Auth:LockoutMinutes` | `appsettings.json` | Hesap kilitleme |
| `Database:SeedDemoData` | `appsettings.Development.json` | Örnek veri yüklensin mi |
| `QUIZARENA_AI_API_KEY` | **sadece ortam değişkeni** | Yapay zekâ (Claude API) anahtarı. Tanımlı değilse site **demo modunda** örnek sorular üretir |
| `Ai:Model`, `Ai:TimeoutSeconds` | `appsettings.json` | Yapay zekâ modeli ve zaman aşımı (anahtar burada değil) |

Gizli bilgiler depoya **girmez**; yerel ayarlar için `appsettings.Development.local.json` ya da ortam değişkeni kullan (`.gitignore`'da).

### Yapay zekâ anahtarını tanımlama (isteğe bağlı, Hafta 10)

```
setx QUIZARENA_AI_API_KEY "sk-ant-..."
```
Sonra Visual Studio'yu kapatıp aç. Site açılırken konsolda "Yapay zekâ: gerçek API kullanılacak" yazar. Anahtar yoksa her şey yine çalışır, sadece AI sayfası demo modundadır.

## Proje yapısı

```
src/
├── QuizArena.Entities   → Varlıklar (User, Quiz, Question, AnswerOption, QuizSession, Participant, ParticipantAnswer, PowerCardUse)
├── QuizArena.Data       → DbContext, Fluent API ayarları, Repository'ler, Migrations, Seed
├── QuizArena.Business   → Servisler, iş kuralları/doğrulama, BCrypt, DTO'lar
│                          Ai/ (yapay zekâ istemcisi ve istem), Scoring/ (puan ve lider tablosu)
└── QuizArena.Web        → MVC Controller'lar, View'lar, çerez kimlik doğrulama, Hubs/ (SignalR)
docs/                    → ER diyagramı, mimari, haftalık notlar, güvenlik notu, SQL betikleri, AI günlüğü
scripts/                 → İlk kurulum betikleri, otomatik testler
```

Ayrıntı: [docs/mimari.md](docs/mimari.md) · [docs/er-diyagrami.md](docs/er-diyagrami.md)

## Yol haritası

| Hafta | Konu | Durum |
|---|---|---|
| 3 | Kurulum, mimari ve veri modeli | ✅ [notlar](docs/haftalar/hafta-03.md) |
| 4 | Veritabanı tasarımı ve veri erişim katmanı | ✅ [notlar](docs/haftalar/hafta-04.md) |
| 5 | Kullanıcı yönetimi ve kimlik doğrulama | ✅ [notlar](docs/haftalar/hafta-05.md) · [güvenlik notu](docs/guvenlik-notu.md) |
| 6 | Çekirdek Modül A: Quiz oluşturma | ✅ [notlar](docs/haftalar/hafta-06.md) |
| 7 | Çekirdek Modül B: Canlı oturum ve katılım | ✅ [notlar](docs/haftalar/hafta-07.md) |
| 8 | VİZE: Ara sürüm (`v0.8.0` etiketi), entegrasyon | ✅ [notlar](docs/haftalar/hafta-08.md) · [demo senaryosu](docs/demo-senaryosu.md) |
| 9 | Gerçek zamanlı iletişim (SignalR / WebSocket) | ✅ [notlar](docs/haftalar/hafta-09.md) |
| 10 | Yapay zekâ ile otomatik soru üretimi | ✅ [notlar](docs/haftalar/hafta-10.md) |
| 11 | Puan, lider tablosu, güç kartları | ✅ [notlar](docs/haftalar/hafta-11.md) |
| 12 | Sonuç analizi ve rapor | ⏳ |
| 13 | Test ve hata ayıklama | ⏳ |
| 14 | Dokümantasyon ve dağıtım hazırlığı | ⏳ |
| 15 | Final sürüm ve savunma | ⏳ |

## Yapay zekâ kullanımı

Projede yapay zekâ destekli araçlar kullanılmaktadır; her kullanım [docs/rapor-ve-ai-gunlugu/](docs/rapor-ve-ai-gunlugu/) klasöründe (AI günlüğü + haftalık ilerleme raporu) belgelenir.
