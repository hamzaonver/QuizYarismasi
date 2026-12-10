# Sürüm Geçmişi (CHANGELOG)

Sürüm numaraları **semantic versioning** (anlamsal sürümleme) kuralına göre verilir: `MAJOR.MINOR.PATCH`

- **MAJOR** (büyük): Eski kullanımı bozan büyük değişiklik. Proje tamamlanınca `1.0.0` olacak.
- **MINOR** (küçük): Yeni özellik eklendi, eskiler bozulmadı. Bu projede her hafta bir MINOR artış gibi düşünüyorum.
- **PATCH** (yama): Sadece hata düzeltmesi.

`0.x.y` olması, projenin henüz geliştirme aşamasında olduğu anlamına gelir.
Her sürüm GitHub'da **Git tag** ile etiketlenir (ör. `v0.8.0`).

---

## [1.2.0] — 10.12.2026 · Çeşitlilik: rozetler, bilgi kartı, yazılı cevap, takım modu, resimli soru

Ayrıntı ve gerekçeler: [docs/cesitlilik-v1.2.md](docs/cesitlilik-v1.2.md)

### Eklendi
- **🏅 Rozetler:** oturum sonunda 7 rozet (Tam İsabet, Hızlı Parmak, Seri Ustası, Hiç Pes Etmedi, Yükselen Yıldız, Fikir Sahibi, Takım Ruhu). Öğrenci ekranında, öğretmen ekranında ve raporda görünür; puan vermez.
- **📖 Bilgi kartı:** sorular arasında bilgi/ipucu ekranı. Cevap, puan ve güç kartı yok; hesaplara girmez.
- **🎲 Takma ad önerici:** katılım formunda "🎲 Öner" (sıfat + hayvan, hepsi 20 karakterden kısa).
- **✍️ Yazılı cevap:** birden çok kabul edilen cevap. Türkçe küçük harf, boşluk ve noktalama önemsiz. Kabul edilen cevaplar öğrenciye gönderilmez. Öğretmen soru kapanınca sınıfın en çok yazdıklarını görür; raporda "en çok yazılan yanlış cevap". 50:50 kartı kullanılamaz.
- **👥 Takım modu:** bekleme salonunda 2–4 takım. Dengeli dağıtım; takım puanı üyelerin ortalaması. Takım tablosu öğretmen ve öğrenci ekranında, raporda takım tablosu.
- **🖼️ Resimli soru:** PNG/JPG/GIF/WEBP, en fazla 2 MB. Tür ilk baytlardan kontrol edilir, SVG kabul edilmez, rastgele adla `wwwroot/uploads/sorular/` altına kaydedilir.
- Uç noktalar: `POST /Student/AnswerText/{id}`, `GET /Student/SuggestNickname`, `POST /Session/SetTeams/{id}`. Lider tablosu JSON'una `team`, takım JSON'u `teams`.
- Migration `V12_Cesitlilik` (+ CHECK kuralları); örnek veri "Karışık Etkinlikler 2" ve `img/ornek/sekiller.png`.
- Testler: +43 xUnit (toplam 161: 124 birim + 37 entegrasyon); uçtan uca testte "15) v1.2" bölümü (toplam 144 kontrol).

### Değişti
- Cevap kaydetme ortak bir yardımcıya taşındı (`CheckCanAnswer` + `SaveAnswerAsync`); şıklı ve yazılı cevap aynı kuralları kullanıyor.
- Seri ve rapor "puanlı soru" kuralını (`QuestionTypeRules.IsScored`) kullanıyor: anket ve bilgi kartı hariç.
- Sürüm `1.2.0`.

## [1.1.0] — 09.12.2026 · Kahoot'tan esinlenen etkinlikler

Final sürümün (1.0.0) üzerine, Kahoot referans alınarak çeşitlilik için 3 etkinlik eklendi. Ayrıntı ve gerekçeler: [docs/kahoot-analizi.md](docs/kahoot-analizi.md)

### Eklendi
- **⚖️ Doğru / Yanlış sorusu:** şıklar "Doğru" ve "Yanlış" olarak hazır gelir, değiştirilemez (sunucu düzeltir).
- **📊 Anket sorusu:** doğru cevap ve puan yok, güç kartı kullanılmaz. Öğretmen ekranında dağılım, raporda ayrı "Anket sonuçları" bölümü; sınıf başarısına katılmaz.
- **🔥 Cevap serisi:** üst üste doğrular öğrenci ekranında ve lider tablosunda gösterilir. Ek puan vermez (bilinçli karar); anket seriyi bozmaz.
- Soru formunda soru türü seçimi; quiz sayfasında "+ Doğru / Yanlış" ve "+ Anket" butonları.
- Örnek veri: "Karışık Etkinlikler: Doğa ve Hayvanlar" quizi (önceden kurulmuş veritabanına da eklenir).
- Migration `V11_SoruTurleri`: `Questions.Type` sütunu + CHECK kuralı. Eski sorular çoktan seçmeli olarak kalır.
- Testler: +21 birim, +3 entegrasyon (toplam 118); uçtan uca testte "14) v1.1" bölümü (toplam 119 kontrol).

### Değişti
- Öğrencinin oturum sonu özeti ve rapordaki soru sayısı sadece puanlı soruları sayar (anketler hariç).
- Sürüm `1.1.0`.

### Düzeltildi
- Cevap hız sınırı kullanıcı Id'sine göre sayılıyor (önceden ad-soyada göreydi; aynı isimli iki öğrenci aynı sayacı paylaşıyordu).
- Uçtan uca test hızlı bilgisayarda hız sınırına (429) takılıyordu; v1.1 bölümünden önce sayacın sıfırlanması bekleniyor.

## [1.0.0] — 01.12.2026 · Hafta 15 · Final sürüm 🎉

Bütün modüller tek sürümde: kullanıcı ve rol, quiz yönetimi, canlı oturum, gerçek zamanlı bağlantı (SignalR + yedek mod), yapay zekâ ile soru önerisi (doğrulama + öğretmen onayı), süre bonuslu puan ve güç kartları, sonuç raporu ve CSV, testler ve dağıtım paketi.

### Eklendi
- Entegrasyon testine **"13) Final"** bölümü: ziyaretçi, öğretmen ve öğrenci için bütün ana ekranlar + 404 (toplam 99 kontrol).
- Savunma belgeleri: `docs/savunma/savunma-senaryosu.md` (dakika dakika demo, B planları), `docs/savunma/juri-sorulari.md`.
- Güvenlik notuna Hafta 12 ve 14 önlemleri.

### Değişti
- Sürüm `1.0.0`. Ana sayfadaki "Yakında" etiketi kaldırıldı; özellik metinleri final özelliklere göre (AI önerisi, rapor, CSV).
- README, teknik dokümantasyon ve mimari belgesi final sürüme göre.

## [0.14.0] — 01.12.2026 · Hafta 14 · Dokümantasyon, arayüz iyileştirme, dağıtım hazırlığı

### Eklendi
- **Dokümantasyon:** README baştan yazıldı (ekran görüntüleri, hızlı başlangıç, ortam değişkenleri); `teknik-dokumantasyon.md` (modüller, HTTP ve SignalR uç noktaları, iş kuralları), `kullanim-kilavuzu.md`, `dagitim.md`. Mimari ve ER diyagramları güncellendi, `migration.sql` yeniden üretildi.
- **Erişilebilirlik:** klavyeyle cevap (1–4 / A–D), "İçeriğe geç" bağlantısı, `aria-label`/`aria-live`, odak çerçevesi, `prefers-reduced-motion`.
- **Dağıtım:** `scripts/yayin-paketi.bat` (Release + `BASLAT.bat`), `/saglik` sağlık kontrolü, güvenlik başlıkları (`nosniff`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`), `scripts/temiz-kurulum-testi.bat`.
- Entegrasyon testine Hafta 14 bölümü (toplam 95 kontrol).

### Değişti
- Nunito yazı tipi Google Fonts yerine kendi sunucumuzdan (`wwwroot/lib/nunito`, SIL OFL): internetsiz çalışır, öğrenci IP'si üçüncü tarafa gitmez.

### Düzeltildi
- `birim-testleri.bat` sonucunda Türkçe harfler bozuk çıkıyordu (konsol kodlaması UTF-8 yapıldı).

## [0.13.0] — 01.12.2026 · Hafta 13 · Test ve hata ayıklama

### Eklendi
- **xUnit test projesi** `tests/QuizArena.Tests`: 65 birim testi (puan, lider tablosu, AI doğrulama, soru kuralları, 50:50, rapor, CSV) ve 29 entegrasyon testi (servis + repository + bellekte SQLite, gerçek migration'lar).
- Sahte AI istemcisi (`FakeAiClient`) ile AI servisinin hata senaryoları.
- `scripts/birim-testleri.bat`: testleri çalıştırıp sonucu ve test kapsamını (coverlet) dosyaya yazar.
- `docs/hata-kaydi.md`: düzeltilen 11 hata, adım adım hata ayıklama raporu, bilinen 5 kısıt.

### Düzeltildi
- **Türkçe büyük/küçük harf hatası:** "HEPSİ" yasaklı şıklarda yakalanmıyor, "IŞIK" ile "ışık" farklı şık ve farklı takma ad sayılıyordu. `TextHelper.Normalize` (tr-TR) her yerde kullanılıyor.

## [0.12.0] — 01.12.2026 · Hafta 12 · Sonuç analizi ve rapor

### Eklendi
- **Sonuç raporu** (`/Session/Report/{id}`): sınıf başarısı, ortalama/en yüksek puan, cevaplanma oranı, ortalama süre, en zor soru, kısa yorum.
- **Soru zorluk analizi**: doğru oranına göre Kolay/Orta/Zor, şık dağılımı, en çok seçilen yanlış şık.
- Grafikler (saf HTML/CSS): soru başına doğru/yanlış/boş çubukları ve öğrenci başarı dağılımı (histogram).
- **Dışa aktarma**: öğrenciler ve sorular için CSV (UTF-8 BOM, `;` ayraç, CSV injection önlemi), yazdır/PDF görünümü.
- Öğrenci oturum sonunda kendi özetini görüyor ("4 sorudan 3 tanesini bildin").
- Biten oturumlarda "📊 Rapor" bağlantıları; entegrasyon testine Hafta 12 bölümü (toplam 90 kontrol).

## [0.11.0] — 26.11.2026 · Hafta 11 · Puan ve lider tablosu

### Eklendi
- **Süre bonuslu puan** (`ScoreCalculator`): doğru cevap puanın yarısını garanti eder, diğer yarısı hız bonusu. Yanlış/boş = 0, eksi puan yok.
- **Lider tablosu** (`LeaderboardBuilder`): puan → hız → eşitse aynı sıra. Öğretmen ekranında ilk 10, öğrenci ekranında ilk 5 ve kendi sırası; açık sorunun puanları soru kapanana kadar gizli.
- Lider tablosu SignalR ile **canlı** güncelleniyor (`LeaderboardChanged`), öğrenci için JSON adresi: `/Student/Leaderboard/{id}`.
- **Güç kartları** (her biri oturumda 1 kez): 2x Puan, 50:50, +10 sn. Yeni tablo `PowerCardUses` (migration `Hafta11_GucKartlari`), UNIQUE ve CHECK kuralları.
- Öğrenciye puan dökümü (doğru cevap + hız bonusu, 2x), oturum sonunda sıra; öğretmen ekranında **kürsü**.
- Ana sayfadaki "Nasıl denenir?" rehberi güncellendi.
- Entegrasyon testine Hafta 11 bölümü (toplam 80 kontrol). Beklenmeyen hatada satır bilgisi yazılıyor.

### Düzeltildi
- Entegrasyon testi PowerShell 7'de çalıştırılınca hız sınırı denemesinden sonraki yönlendirmeler takip edilmiyordu (`-MaximumRedirection` oturuma kaydediliyordu).

## [0.10.0] — 26.11.2026 · Hafta 10 · Yapay zekâ ile otomatik soru üretimi

### Eklendi
- Quiz sayfasında **"🤖 AI ile soru üret"**: konu, sınıf düzeyi, zorluk ve soru sayısı girilir; Claude API'sine (REST) istem gönderilir.
- İstem tasarımı tek yerde: `AiPromptBuilder` (sistem + kullanıcı istemi, numaralı kurallar, örnek JSON). Konu metni temizleniyor.
- **Çıktı doğrulama** (`AiOutputValidator`): JSON ayıklama, eksik alan, çift doğru şık (`correctIndex` dizi), aynı şık, boş şık, "hepsi/hiçbiri", geçersiz numara, tekrar eden soru. Elenen soruların nedeni öğretmene gösteriliyor.
- **Öğretmen onayı:** sorular önizlemede seçilip ekleniyor; eklerken Hafta 6'daki `QuizValidator` tekrar çalışıyor.
- Hata yönetimi: 401, 403, 429, 5xx, 30 sn zaman aşımı, bağlantı yok, boş/anlamsız cevap.
- API anahtarı sadece `QUIZARENA_AI_API_KEY` **ortam değişkeninden** okunuyor; yoksa **demo modu** (örnek çarpım soruları + bilerek 2 hatalı soru, ekranda açıkça yazıyor).
- Öğretmen başına dakikada 5 üretim hız sınırı.
- Entegrasyon testine Hafta 10 bölümü (test sırasında gerçek API çağrılmıyor).

## [0.9.0] — 26.11.2026 · Hafta 9 · Gerçek zamanlı iletişim (WebSocket)

### Eklendi
- **SignalR hub'ı** (`/hubs/quiz`): öğretmen ve öğrenci ekranları WebSocket ile bağlı. Öğrenci katılınca, oturum başlayınca, soru değişince, cevap gelince ve oturum bitince ekranlar **anında** güncelleniyor.
- **Yeniden bağlanma:** bağlantı koparsa 0-2-5-10-20 sn aralıkla tekrar deniyor; ekranda bağlantı durumu rozeti (Canlı / yeniden bağlanıyor / yedek mod). Hiç bağlanamazsa Hafta 7'deki 3 saniyelik yoklamaya geçiyor.
- **Öğrenci cevap verebiliyor:** şıklar buton oldu. Sunucu kuralları: oturum aktif olmalı, bir soruya bir cevap, geçerli şık, süre içinde (2 sn ağ payı).
- Soru **geri sayımı** ve sunucu tarafında süre ölçümü (`QuizSessions.QuestionStartedAt`, migration `Hafta9_SoruBaslangicZamani`).
- Öğretmen ekranında "kaç kişi cevapladı" sayacı; süre bitince ya da herkes cevaplayınca doğru şık ve şık dağılımı.
- Öğrenciye önceki sorunun sonucu ve cesaretlendirici mesaj ("Bildin!" / "Sorun değil, bir sonrakinde yaparsın!").
- **Hız sınırı** (rate limit): cevap gönderme kullanıcı başına 10 sn'de 10 istek; aşılırsa 429 sayfası.
- Entegrasyon testine Hafta 9 bölümü eklendi.

## [0.8.0] — 12.11.2026 · Vize ara sürümü (Hafta 8)

**Uçtan uca çalışan modüller:** Kullanıcı yönetimi (Hafta 5) + Veritabanı (Hafta 4) + Quiz oluşturma (Hafta 6) + Canlı oturum ve katılım (Hafta 7)

### Eklendi
- Uçtan uca **entegrasyon testi**: `scripts/entegrasyon-testi.bat`. Geçici bir veritabanında kayıt, giriş, quiz oluşturma, soru ekleme, yayınlama, oturum açma, katılım, başlatma, sonraki soru ve bitirme akışını otomatik dener; gerçek veritabanına dokunmaz.
- Sayfanın altında sürüm numarası görünüyor (`v0.8.0`).
- Vize demo senaryosu: `docs/demo-senaryosu.md`
- **Canlı demo linki**: `scripts/demo-link.bat` siteyi açıp ücretsiz SSH tüneliyle (localhost.run) paylaşılabilir bir `https://...lhr.life` linki verir. Site, tünelin `X-Forwarded-Proto` başlığını okuyacak şekilde ayarlandı (`UseForwardedHeaders`). Betik QR kod gösterir, bağlantı koparsa yeniden bağlanır, demo sürerken bilgisayarın uykuya geçmesini engeller.
- Linke girenler için ana sayfada **"Nasıl denenir?"** rehberi; giriş/kayıt sayfalarında demo hesapları ve öğretmen davet kodu (sadece geliştirme ortamında).
- Sayfalar sıkıştırılarak gönderiliyor (gzip/brotli) ve CSS/JS tarayıcıda saklanıyor: link üzerinden açılış çok daha hızlı.

### Düzeltildi (bilinen hatalar)
- Açık (bekleyen ya da devam eden) oturumu olan bir quiz **yayından kaldırılabiliyordu**; öğrenciler bekleme salonunda taslak bir quizle kalıyordu. Artık önce oturumun bitirilmesi isteniyor.
- İki öğrenci **aynı anda aynı takma adla** katılırsa ikincisi hata sayfası görüyordu. Artık "Bu takma ad az önce alındı" mesajı çıkıyor.
- Ana sayfada "Canlı oturum" özelliği hâlâ "Yakında" yazıyordu; Hafta 7'de tamamlandığı için düzeltildi.
- Telefonda üst menü (hamburger) ikonu görünmüyordu; düzeltildi.

## [0.7.0] — 05.11.2026 · Hafta 7
- Canlı oturum ve katılım: katılım kodu, bekleme salonu, Başlat / Sonraki soru / Bitir / İptal, 3 saniyelik durum kontrolü.
- Hafta 7 testi: `scripts/hafta7-test.bat`

## [0.6.0] — 15.10.2026 · Hafta 6
- Quiz oluşturma: quiz, soru, 2–6 şık, tek doğru cevap, süre ve puan; yayınla/taslak, kopyala, soru sırala.

## [0.5.0] — 15.10.2026 · Hafta 5
- Kayıt ve giriş, BCrypt ile parola hash, öğretmen/öğrenci rolleri, hesap kilitleme, CSRF koruması.

## [0.4.0] — 15.10.2026 · Hafta 4
- Veritabanı: EF Core migration, ilişkiler, indeksler, sentetik veri, Repository katmanı.

## [0.3.0] — 15.10.2026 · Hafta 3
- Proje iskeleti (4 katman), ER diyagramı, mimari şema, GitHub deposu.
