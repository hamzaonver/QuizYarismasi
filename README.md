# QuizArena — Sınıf İçi Oyunlaştırılmış Quiz Yarışması

> Bilgisayar Uygulamaları I · Proje P60 · Bingöl Üniversitesi Bilgisayar Programcılığı
> Hazırlayan: **Hamza Önver** (251161043) · Güncel sürüm: **v1.2.0** (final v1.0.0 + Kahoot'tan esinlenen etkinlikler + çeşitlilik) · [Sürüm geçmişi](CHANGELOG.md)

Öğretmenin quiz hazırlayıp (isterse yapay zekâ yardımıyla) sınıfta canlı yarışma başlattığı, öğrencilerin telefonlarından 6 haneli kodla katılıp süreye karşı yarıştığı web uygulaması. Amaç: çocukları **yarışarak öğrenmeye teşvik etmek**. Yanlışa eksi puan yok, her cevaptan sonra cesaretlendirici bir geri bildirim var.

![Öğretmenin canlı ekranı](docs/ekran-goruntuleri/06-ogretmen-canli-ekran.png)

## Özellikler

| | |
|---|---|
| 👩‍🏫 **Quiz hazırlama** | 2–6 şıklı sorular, süre ve puan, sıralama, yayınlama, kopyalama |
| 🎲 **Soru türleri** | **Çoktan seçmeli**, **⚖️ Doğru / Yanlış**, **📊 Anket** (v1.1), **✍️ Yazılı cevap** ve **📖 Bilgi kartı** (v1.2); her soruya **🖼️ resim** eklenebilir. [Kahoot analizi](docs/kahoot-analizi.md) · [Çeşitlilik v1.2](docs/cesitlilik-v1.2.md) |
| 🤖 **Yapay zekâ ile soru üretimi** | Konu yaz → sorular gelir → kod kontrol eder (çift doğru şık, "hepsi/hiçbiri" vb. elenir) → öğretmen seçer. Anahtar yoksa demo modu |
| ⚡ **Gerçek zamanlı yarışma** | WebSocket (SignalR): katılım, soru geçişi, cevap sayacı anında; bağlantı koparsa kendisi yeniden bağlanır |
| 🏆 **Puan ve lider tablosu** | Doğru cevap yarı puan + hız bonusu; canlı lider tablosu; sonunda kürsü |
| 🃏 **Güç kartları** | 2x Puan, 50:50, +10 saniye (her biri oturumda bir kez) |
| 🔥 **Cevap serisi (v1.1)** | Üst üste doğrular 🔥 ile gösterilir; ek puan vermez (alttaki öğrenciler küsmesin) |
| 👥 **Takım modu (v1.2)** | 2–4 takım, dengeli dağıtım; takım puanı üyelerin ortalaması |
| 🏅 **Rozetler (v1.2)** | Oturum sonunda 7 rozet (Tam İsabet, Hızlı Parmak, Hiç Pes Etmedi, Yükselen Yıldız…); kürsüye çıkamayan da ödül alır |
| 🎲 **Takma ad önerici (v1.2)** | "Cesur Yunus" gibi çocuk dostu hazır adlar |
| 📊 **Sonuç raporu** | Sınıf başarısı, soru zorluk analizi, en çok karıştırılan şık, öğrenci durumu, grafikler, CSV ve PDF |
| 🔒 **Güvenlik** | BCrypt parola, hesap kilidi, rol ve sahiplik kontrolü, CSRF, hız sınırı, güvenlik başlıkları; doğru cevap soru kapanana kadar hiçbir ekrana gitmez |
| ♿ **Erişilebilirlik** | Klavyeyle cevap (1–4 / A–D), "içeriğe geç" bağlantısı, ekran okuyucu etiketleri, odak çerçeveleri, hareket azaltma desteği, mobil uyumlu |

<details>
<summary>📸 Daha fazla ekran görüntüsü</summary>

| | |
|---|---|
| ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | ![AI ile soru üretimi](docs/ekran-goruntuleri/03-ai-soru-uretimi.png) |
| ![Bekleme salonu](docs/ekran-goruntuleri/04-bekleme-salonu.png) | ![Kürsü](docs/ekran-goruntuleri/08-kursu.png) |
| ![Sonuç raporu](docs/ekran-goruntuleri/09-sonuc-raporu.png) | <img src="docs/ekran-goruntuleri/05-ogrenci-soru-mobil.png" width="220"> <img src="docs/ekran-goruntuleri/07-guc-karti-mobil.png" width="220"> |
| ![Soru türü seçimi (v1.1)](docs/ekran-goruntuleri/11-soru-turu-dogru-yanlis.png) | <img src="docs/ekran-goruntuleri/14-anket-mobil.png" width="220"> <img src="docs/ekran-goruntuleri/13-seri-mobil.png" width="220"> |
| ![Takım modu (v1.2)](docs/ekran-goruntuleri/21-takim-modu-bekleme.png) | <img src="docs/ekran-goruntuleri/23-resimli-soru-mobil.png" width="220"> <img src="docs/ekran-goruntuleri/27-rozetler-mobil.png" width="220"> |

</details>

## Hızlı başlangıç

**Gereksinim:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). (İsteğe bağlı: Visual Studio 2022 17.8+ ya da VS Code + C# Dev Kit.)

```bash
git clone https://github.com/hamzaonver/QuizYarismasi.git
cd QuizYarismasi
dotnet run --project src/QuizArena.Web
```

Konsolda yazan adresi aç (ör. `http://localhost:5xxx`). **Visual Studio ile:** `QuizArena.sln` → başlangıç projesi **QuizArena.Web** → **F5**.

İlk çalıştırmada:
- `src/QuizArena.Web/quizarena.db` (SQLite) **kendiliğinden** oluşur; tablolar migration'larla kurulur. Ayrıca veritabanı programı ya da `dotnet-ef` gerekmez.
- Geliştirme ortamında örnek veri (sentetik) yüklenir: hazır quizler ve bitmiş örnek bir oturum (`DEMO01`, raporu dolu).

### Demo hesaplar (sadece geliştirme ortamı)

| Rol | E-posta | Parola |
|---|---|---|
| Öğretmen | `ogretmen@quizarena.test` | `Ogretmen123!` |
| Öğretmen 2 | `ogretmen2@quizarena.test` | `Ogretmen123!` |
| Öğrenci | `ogrenci1@quizarena.test` … `ogrenci4@quizarena.test` | `Ogrenci123!` |

Yeni öğretmen hesabı açmak için davet kodu (geliştirme): `OGRETMEN-2026`

**Denemek için:** bir pencerede öğretmen, gizli pencerede (Ctrl+Shift+N) öğrenci olarak gir. Ayrıntılı adımlar: [Kullanım kılavuzu](docs/kullanim-kilavuzu.md)

## Yapılandırma (ortam değişkenleri)

Gizli bilgiler (**davet kodu, AI anahtarı**) koda ve `appsettings.json`'a yazılmaz; ortam değişkeniyle verilir. Ortam değişkeninde `:` yerine `__` yazılır.

| Ayar | Ortam değişkeni | Varsayılan | Açıklama |
|---|---|---|---|
| Ortam | `ASPNETCORE_ENVIRONMENT` | `Production` | `Development`: örnek veri + demo bilgileri |
| Veritabanı | `ConnectionStrings__Default` | `Data Source=quizarena.db` | SQLite dosyası |
| Öğretmen davet kodu | `Auth__TeacherInviteCode` | boş (kapalı) | Geliştirmede `OGRETMEN-2026` |
| Örnek veri | `Database__SeedDemoData` | `false` | Geliştirmede `true` |
| Yapay zekâ anahtarı | `QUIZARENA_AI_API_KEY` | yok → **demo modu** | Claude API anahtarı |
| Yapay zekâ modeli | `Ai__Model` | `claude-haiku-5-5` | |

Yapay zekâ anahtarı tanımlamak (Windows): `setx QUIZARENA_AI_API_KEY "sk-ant-..."` → Visual Studio'yu kapatıp aç. Site açılırken konsolda "Yapay zekâ: gerçek API kullanılacak" yazar.

## Testler

| Test | Ne yapar | Çalıştırma |
|---|---|---|
| **Birim + entegrasyon** (xUnit) | 124 birim testi (puan, lider tablosu, seri, rozet, takım, resim, AI doğrulama, soru türleri, kurallar, rapor) + 37 entegrasyon testi (servis + bellekte SQLite). Test kapsamını da yazar | `dotnet test` · `scripts\birim-testleri.bat` |
| **Uçtan uca** | Siteyi açıp kayıt → quiz → oturum → cevap → AI → puan → rapor akışını dener; **144 kontrol**. Geçici veritabanı kullanır | `scripts\entegrasyon-testi.bat` |
| **Temiz kurulum** | Projeyi boş bir klasöre kopyalayıp bu README'deki adımları uygular (restore, build, test, çalıştır) | `scripts\temiz-kurulum-testi.bat` |

Sonuçlar `scripts\*-sonuc.txt` dosyalarına yazılır. Test raporu ve hata kaydı: [hafta-13.md](docs/haftalar/hafta-13.md) · [hata-kaydi.md](docs/hata-kaydi.md)

## Dağıtım

- **Okul bilgisayarında / sunucuda:** `scripts\yayin-paketi.bat` → `yayin\QuizArena\BASLAT.bat`. Ayrıntı ve kontrol listesi: [docs/dagitim.md](docs/dagitim.md)
- **Geçici canlı link (sunum için):** `scripts\demo-link.bat` → internetten açılabilen `https://...trycloudflare.com` linki verir; pencere kapanınca link de kapanır. Ayrıntı: [demo senaryosu](docs/demo-senaryosu.md#demo-linki-hoca-link-isterse)
- **Sağlık kontrolü:** `/saglik` → `Healthy`

## Proje yapısı

```
QuizArena.sln
src/
├── QuizArena.Entities   → Tablo sınıfları ve enum'lar
├── QuizArena.Data       → DbContext, ilişki/indeks/CHECK ayarları, repository'ler, migration'lar, örnek veri
├── QuizArena.Business   → İş kuralları: Services/, Validation/, Ai/ (yapay zekâ), Scoring/ (puan),
│                          Analysis/ (rapor), Common/
└── QuizArena.Web        → Controller'lar, Razor View'lar, Hubs/ (SignalR), Infrastructure/, wwwroot/
tests/QuizArena.Tests    → xUnit: Unit/, Integration/
docs/                    → Teknik dokümantasyon, mimari, ER, dağıtım, kullanım kılavuzu, haftalık notlar, AI günlüğü
scripts/                 → Testler, yayın paketi, demo linki
```

Bağımlılık yönü: **Web → Business → Data → Entities**.

## Dokümantasyon

| Belge | İçerik |
|---|---|
| [Teknik dokümantasyon](docs/teknik-dokumantasyon.md) | Mimari, modüller, veri modeli, **HTTP ve SignalR uç noktaları**, iş kuralları, ayarlar |
| [Mimari](docs/mimari.md) · [ER diyagramı](docs/er-diyagrami.md) | Katmanlar, tablolar ve ilişkiler |
| [Kullanım kılavuzu](docs/kullanim-kilavuzu.md) | Öğretmen ve öğrenci için adım adım |
| [Dağıtım rehberi](docs/dagitim.md) | Yayın paketi, sunucu, kontrol listesi, olası sorunlar |
| [Güvenlik notu](docs/guvenlik-notu.md) · [Hata kaydı](docs/hata-kaydi.md) | Tehditler ve önlemler · düzeltilen ve bilinen hatalar |
| [Kahoot analizi (v1.1)](docs/kahoot-analizi.md) · [Çeşitlilik (v1.2)](docs/cesitlilik-v1.2.md) | Kahoot ile karşılaştırma, eklenen etkinlikler ve gerekçeleri |
| [Savunma senaryosu](docs/savunma/savunma-senaryosu.md) · [Jüri soruları](docs/savunma/juri-sorulari.md) | Final demo akışı, B planları, olası sorular ve kısa cevaplar |
| [Haftalık notlar](docs/haftalar/) | Her haftanın yapılanları ve sözlü sınav cevapları |
| [Rapor ve AI günlüğü](docs/rapor-ve-ai-gunlugu/) | Haftalık ilerleme raporları (Şablon 9) ve yapay zekâ kullanım günlükleri (Şablon 8) |

## Teknolojiler

C# · .NET 8 · ASP.NET Core MVC · Entity Framework Core 8 · SQLite · ASP.NET Core SignalR · BCrypt.Net · Bootstrap 5 · Claude API (isteğe bağlı) · xUnit

## Yol haritası

| Hafta | Konu | Durum |
|---|---|---|
| 3 | Kurulum, mimari ve veri modeli | ✅ [notlar](docs/haftalar/hafta-03.md) |
| 4 | Veritabanı tasarımı ve veri erişim katmanı | ✅ [notlar](docs/haftalar/hafta-04.md) |
| 5 | Kullanıcı yönetimi ve kimlik doğrulama | ✅ [notlar](docs/haftalar/hafta-05.md) · [güvenlik notu](docs/guvenlik-notu.md) |
| 6 | Çekirdek Modül A: Quiz oluşturma | ✅ [notlar](docs/haftalar/hafta-06.md) |
| 7 | Çekirdek Modül B: Canlı oturum ve katılım | ✅ [notlar](docs/haftalar/hafta-07.md) |
| 8 | VİZE: Ara sürüm, entegrasyon | ✅ [notlar](docs/haftalar/hafta-08.md) · [demo senaryosu](docs/demo-senaryosu.md) |
| 9 | Gerçek zamanlı iletişim (SignalR / WebSocket) | ✅ [notlar](docs/haftalar/hafta-09.md) |
| 10 | Yapay zekâ ile otomatik soru üretimi | ✅ [notlar](docs/haftalar/hafta-10.md) |
| 11 | Puan, lider tablosu, güç kartları | ✅ [notlar](docs/haftalar/hafta-11.md) · [demo 9-11](docs/demo-hafta-09-11.md) |
| 12 | Sonuç analizi ve rapor | ✅ [notlar](docs/haftalar/hafta-12.md) |
| 13 | Test ve hata ayıklama | ✅ [notlar](docs/haftalar/hafta-13.md) |
| 14 | Dokümantasyon, arayüz iyileştirme, dağıtım hazırlığı | ✅ [notlar](docs/haftalar/hafta-14.md) |
| 15 | Final sürüm (v1.0.0) ve savunma | ✅ [notlar](docs/haftalar/hafta-15.md) · [savunma](docs/savunma/) |
| + | v1.1.0: Doğru/Yanlış, Anket, 🔥 cevap serisi (Kahoot'tan esinlenildi) | ✅ [Kahoot analizi](docs/kahoot-analizi.md) |
| + | v1.2.0: Rozetler, bilgi kartı, takma ad önerici, yazılı cevap, takım modu, resimli soru | ✅ [Çeşitlilik v1.2](docs/cesitlilik-v1.2.md) |

## Yapay zekâ kullanımı

Projede yapay zekâ iki şekilde var: (1) **ürünün parçası olarak** soru üretiminde (Hafta 10), (2) **geliştirme sırasında** yardımcı araç olarak. Her kullanım [docs/rapor-ve-ai-gunlugu/](docs/rapor-ve-ai-gunlugu/) klasöründe haftalık AI günlüğüne işlenmiştir; teslim edilen her kod parçası açıklanabilir durumdadır.

## Lisanslar

Kullanılan açık kaynak bileşenler: Bootstrap, jQuery (MIT), @microsoft/signalr (MIT, `wwwroot/lib/microsoft-signalr/LICENSE.txt`), Nunito yazı tipi (SIL OFL, `wwwroot/lib/nunito/OFL.txt`).
