# Dağıtım (Yayına Alma) Rehberi — QuizArena

> Hafta 14. Kısa sürüm: `scripts\yayin-paketi.bat` → oluşan `yayin\QuizArena` klasörünü sunucuya kopyala → `BASLAT.bat`.

## Seçenekler

| Seçenek | Ne zaman | Zorluk |
|---|---|---|
| **A. Okulda bir bilgisayar (yerel ağ)** | Sınıfta kullanmak için en kolayı; öğrenciler aynı Wi-Fi'dan bağlanır | Kolay |
| **B. Geçici demo linki** | Hocaya/arkadaşlara internetten göstermek için (Hafta 8) | Kolay, adres her seferinde değişir |
| **C. Sunucu / bulut (IIS, Linux + Nginx, Azure App Service)** | Kalıcı, her yerden erişilen site | Orta |

## A. Okul bilgisayarında çalıştırma (önerilen)

1. Geliştirme bilgisayarında `scripts\yayin-paketi.bat` dosyasına çift tıkla. `yayin\QuizArena` klasörü oluşur (Release derlemesi, yaklaşık 15-20 MB; geliştirme ayarları ve veritabanı **içinde yok**).
2. Klasörü okul bilgisayarına kopyala. O bilgisayarda **.NET 8 ASP.NET Core Runtime** kurulu olmalı ([indir](https://dotnet.microsoft.com/download/dotnet/8.0) → "ASP.NET Core Runtime 8.x · Windows Hosting Bundle").
3. `BASLAT.bat` → öğretmen davet kodunu sorar (kendin belirle, öğretmenlere söyle) → site `http://0.0.0.0:5000` adresinde açılır.
4. Bilgisayarın IP adresini öğren (`ipconfig` → IPv4, ör. `192.168.1.25`). Öğrenciler telefondan `http://192.168.1.25:5000` adresine girer.
5. Windows Güvenlik Duvarı ilk açılışta izin sorarsa **Özel ağlar** için izin ver.

Veritabanı `veri\quizarena.db` dosyasında tutulur. **Yedek almak** için site kapalıyken bu dosyayı kopyalamak yeterli. v1.2: öğretmenlerin yüklediği soru resimleri `wwwroot\uploads\sorular\` klasöründe; onu da yedekle.

## C. Sunucuya dağıtım (genel adımlar)

```bash
dotnet publish src/QuizArena.Web -c Release -o /var/www/quizarena
```

Sunucuda ortam değişkenleri (gizli bilgiler dosyaya değil buraya):

```bash
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5000
ConnectionStrings__Default="Data Source=/var/lib/quizarena/quizarena.db"
Auth__TeacherInviteCode="<gizli-kod>"
QUIZARENA_AI_API_KEY="<varsa-anahtar>"     # yoksa AI demo modunda çalışır
```

Önüne bir ters vekil (reverse proxy: Nginx, IIS, Caddy) koyup HTTPS'i orada aç. Site `X-Forwarded-Proto` başlığını okuyor (Hafta 8), yani proxy arkasında HTTPS'i doğru algılar.

## Dağıtım kontrol listesi

- [ ] `ASPNETCORE_ENVIRONMENT=Production` (geliştirme modunda demo hesap bilgileri görünür, hata ayrıntıları açılır)
- [ ] `Auth__TeacherInviteCode` ayarlandı (boşsa kimse öğretmen olarak kayıt olamaz)
- [ ] Gizli anahtarlar sadece ortam değişkeninde; `appsettings.json`'da ve GitHub'da **yok**
- [ ] Veritabanı dosyasının klasörüne yazma izni var; düzenli yedek alınıyor
- [ ] v1.2: `wwwroot/uploads/sorular/` klasörüne yazma izni var ve yedekleniyor (soru resimleri)
- [ ] HTTPS açık (proxy üzerinde); HSTS Production'da kendiliğinden açılıyor
- [ ] Proxy **WebSocket**'i geçiriyor (Nginx: `proxy_set_header Upgrade $http_upgrade; proxy_set_header Connection "upgrade";`). Geçirmezse site çalışır ama 3 sn'lik yedek moda düşer.
- [ ] `/saglik` adresi `Healthy` dönüyor (izleme aracına bu adres verilebilir)
- [ ] Sunucu saat dilimi doğru (raporlardaki tarih/saatler sunucu saatine göre gösteriliyor)

## Dağıtımda karşılaşılabilecek sorunlar

| Sorun | Belirti | Çözüm |
|---|---|---|
| WebSocket engelli (proxy, okul ağı) | Rozet "Yedek mod" yazıyor, güncellemeler 3 sn gecikmeli | Proxy'de WebSocket'i aç; site yine de yedek modda çalışır |
| Veritabanı klasörüne yazma izni yok | Site açılmıyor, logda "unable to open database file" | `ConnectionStrings__Default` ile yazılabilir bir yol ver |
| Öğretmen kaydı olmuyor | "Öğretmen kaydı şu an kapalıdır." mesajı | `Auth__TeacherInviteCode` ayarla |
| Yeniden başlatınca herkesin oturumu düşüyor | Kullanıcılar tekrar giriş yapmak zorunda | Linux/container'da ASP.NET Data Protection anahtarlarını kalıcı bir klasöre yaz (`AddDataProtection().PersistKeysToFileSystem(...)`). Windows'ta kendiliğinden kalıcı |
| Türkçe harf karşılaştırması | "IŞIK/ışık" aynı sayılmıyor | Sunucuda ICU (Türkçe kültür) olmalı; `InvariantGlobalization` açılmamalı (Alpine container'da `icu-libs` kur) |
| Birden fazla sunucu | Bir sunucudaki olay diğerindeki öğrencilere gitmiyor | Tek sunucu yeterli; ölçeklemede SignalR Redis backplane |
| Port kullanımda | "address already in use" | `ASPNETCORE_URLS` ile başka port |

## Sürüm notu

Her yayından önce: `scripts\birim-testleri.bat` (94 test) ve `scripts\entegrasyon-testi.bat` (95 kontrol) yeşil olmalı; `scripts\temiz-kurulum-testi.bat` README adımlarının boş bir klasörde çalıştığını doğrular. Sürüm numarası `src/QuizArena.Web/QuizArena.Web.csproj` → `<Version>` ve [CHANGELOG.md](../CHANGELOG.md).
