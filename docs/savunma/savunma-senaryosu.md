# Final Savunması — Sunum ve Demo Senaryosu (v1.0.0)

**Toplam:** ~12 dakika sunum + demo, ardından sorular. Slaytlar: [QuizArena — Final Savunması](https://claude.ai/artifact/C39CieafuBnCDw23o913qW) (11 slayt, 16:9; PowerPoint/PDF olarak indirilebilir). Jüri soruları ve kısa cevaplar: [juri-sorulari.md](juri-sorulari.md)

## Savunmadan önce (bir gün önce + 10 dakika önce)

**Bir gün önce (prova):**
1. `scripts\birim-testleri.bat` → "BÜTÜN TESTLER GEÇTİ" (161 test)
2. `scripts\entegrasyon-testi.bat` → "TÜM KONTROLLER BAŞARILI" (144 kontrol)
3. Demoyu baştan sona **bir kez sesli prova et** (aşağıdaki akış). Son gün kodda büyük değişiklik yapma.
4. Telefonu şarj et (öğrenci ekranı için), gerekirse hotspot için hazır olsun.

**10 dakika önce:**
1. Visual Studio → **F5** (ya da canlı link gerekiyorsa `scripts\demo-link.bat`).
2. Tarayıcıda iki pencere yan yana: **normal pencere = öğretmen**, **gizli pencere (Ctrl+Shift+N) = öğrenci**. Telefonda ikinci öğrenci.
3. Öğretmen: Oturumlarım → yarım kalmış oturum varsa bitir/iptal et.
4. Açık sekmeler: GitHub depo sayfası, `README.md`, `docs/teknik-dokumantasyon.md`, Visual Studio'da `SessionService.cs` ve `ScoreCalculator.cs`.

| Rol | E-posta | Parola |
|---|---|---|
| Öğretmen | `ogretmen@quizarena.test` | `Ogretmen123!` |
| Öğrenci 1 | `ogrenci1@quizarena.test` | `Ogrenci123!` |
| Öğrenci 2 | `ogrenci2@quizarena.test` | `Ogrenci123!` |

---

## Akış

### 1. Giriş — problem ve hedef (1 dk) · Slayt 1-2
> "Merhaba, ben Hamza Önver. Projem P60, QuizArena: sınıf içi oyunlaştırılmış quiz yarışması. Hedefim çocukları yarışarak öğrenmeye teşvik etmek. Öğretmen quizini hazırlıyor, öğrenciler telefondan 6 haneli kodla katılıp süreye karşı yarışıyor. Yanlışa eksi puan yok, her sorudan sonra cesaretlendirici bir mesaj var. Oturum bitince öğretmen hangi konunun anlaşılmadığını rapordan görüyor."

### 2. Mimari (1,5 dk) · Slayt 3-4
> "C# .NET 8, ASP.NET Core MVC, EF Core ve SQLite kullandım. Dört katman var: Web, Business, Data, Entities. Bağımlılık tek yönlü: Web, Business'ı; Business, Data'yı çağırıyor. İş kuralları Business katmanında olduğu için arayüzden bağımsız test edebiliyorum. Canlı kısım SignalR ile WebSocket üzerinden, yapay zekâ kısmı Claude API ile. Veri modelinde 8 tablo var; önemli kurallar veritabanında da UNIQUE ve CHECK olarak duruyor."

📂 `docs/mimari.png`, `docs/er-diyagrami.png`

### 3. Canlı demo (6 dk) · Slayt 5-8
| # | Ekran | Ne yap | Ne söyle |
|---|---|---|---|
| 1 | Öğretmen | Yeni Quiz → "Hayvanlar" → **🤖 AI ile soru üret** → 5 soru | "Konuyu yazıyorum, istem hazırlanıp yapay zekâya gidiyor." |
| 2 | Öğretmen | Önizleme: "7 soru geldi · 5 tanesi kontrollerden geçti", sarı kutu | "AI çıktısına körü körüne güvenmiyorum: çift doğru şıklı ve boş şıklı soruyu kod eledi. Sorular ben seçmeden eklenmiyor." |
| 3 | Öğretmen | 3 soruyu seç → ekle → **Yayınla** → **▶ Canlı oturum başlat** | "6 haneli kod çıktı." |
| 4 | Öğrenci (gizli pencere + telefon) | Kod + takma ad → Katıl | "Öğretmen ekranına bakın: isim sayfa yenilenmeden geldi. Bu WebSocket." |
| 5 | Öğretmen | **Oturumu başlat** | "Öğrencinin ekranında soru anında açıldı, geri sayım sunucu saatiyle." |
| 6 | Öğrenci 1 | **2x Puan** → klavyede doğru harfe bas | "Güç kartı cevaptan önce; klavyeyle de cevap verilebiliyor." |
| 7 | Öğrenci 2 | Biraz bekleyip cevapla | "Herkes cevaplayınca soru kapandı: doğru şık ve dağılım göründü. Daha önce görünmüyordu çünkü bu ekran tahtaya yansıyor." |
| 8 | Öğretmen | Lider tablosu | "Hızlı cevaplayan daha çok puan aldı: puanın yarısı doğru cevap, yarısı hız bonusu; 2x kartıyla ikiye katlandı." |
| 9 | Öğrenci | Sonraki soru → **50:50** | "İki yanlış şık elendi; sayfayı yenilesem de aynı şıklar elenir." |
| 10 | Öğretmen | **Oturumu erken bitir** → kürsü → **📊 Sonuç raporu** | "Sınıf başarısı, en zor soru, en çok seçilen yanlış şık ve kısa yorum. CSV'yi Excel'de açabilirim." |
| 11 | (isteğe bağlı) | Visual Studio'da Shift+F5 → F5 | "Bağlantı koparsa rozet sarı oluyor, kendisi yeniden bağlanıyor." |
| 12 | (isteğe bağlı, v1.1) Öğretmen: **Karışık Etkinlikler** quiziyle oturum | "Kahoot'tan esinlenip üç etkinlik ekledim: Doğru/Yanlış, puansız Anket ve 🔥 cevap serisi. Anket sonucu doğru cevap yerine dağılım olarak çıkıyor; seri puan vermiyor ki alttakiler küsmesin." |
| 13 | (isteğe bağlı, v1.2) Öğretmen: **Karışık Etkinlikler 2**, bekleme salonunda **2 takım** | "Bilgi kartıyla küçük bir ders, resimli soru, yazılı cevap: öğrencinin yazdığı cevabı sunucu karşılaştırıyor, doğru cevap telefona hiç gitmiyor. Sonunda herkes bir rozet kazanabiliyor." |

### 4. Test ve kalite (1,5 dk) · Slayt 9
> "161 birim ve entegrasyon testi, 144 kontrollük uçtan uca test var. Testler gerçek bir hata buldu: Türkçe 'İ' harfi küçük harfe çevrilmiyordu, 'HEPSİ' şıkkı yakalanmıyordu. Adım adım ayıklayıp düzelttim, hata kaydına yazdım. Bir de temiz kurulum testi var: README'deki adımları boş klasörde uygulayıp projenin kurulduğunu doğruluyor."

📂 `scripts\birim-testleri-sonuc.txt`, `docs/hata-kaydi.md`

### 5. Yapay zekâ kullanımı (1 dk) · Slayt 7 (tekrar)
> "Yapay zekâyı iki yerde kullandım. Birincisi ürünün içinde: soru üretimi. Orada istemi ben tasarladım, çıktıyı 10 kuralla doğruluyorum ve öğretmen onaylamadan hiçbir şey eklenmiyor. İkincisi geliştirmede yardımcı olarak: her hafta ne için kullandığımı, istemi ve nasıl doğruladığımı AI günlüğüne yazdım. Teslim ettiğim her kod parçasını açıklayabilirim."

### 6. Kapanış (30 sn) · Slayt 10-11
> "Özetle: 15 haftada 8 modüllü, testli, belgeli ve dağıtıma hazır bir sistem. Ölçeklemek için SignalR'a Redis backplane ve SQLite yerine SQL Server eklerdim. Teşekkür ederim, sorularınızı alabilirim."

---

## Bir şey ters giderse

| Durum | Ne yap |
|---|---|
| Site açılmıyor | Visual Studio'yu kapat-aç, F5. Olmazsa `yayin\QuizArena\BASLAT.bat` (önceden `yayin-paketi.bat` ile hazırla) |
| İnternet yok | Sorun değil: site yerelde çalışır, yazı tipi de yerelde. AI demo modunda zaten internetsiz |
| Telefon bağlanamıyor | Gizli pencereyi öğrenci olarak kullan; ya da `demo-link.bat` ile internet linki |
| Rozet "Yedek mod" | Ağ WebSocket'i engelliyor; site 3 sn gecikmeyle çalışmaya devam eder. "İşte yedek plan bu" diye göster |
| Demo sırasında hata mesajı | Sakin ol, mesajı oku: kurallar anlaşılır Türkçe mesaj veriyor; bunu da göster |
