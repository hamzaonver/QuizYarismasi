# Jüri Soruları — Kısa Cevaplar

Her cevap 20–40 saniyelik. 📂 = gösterilecek dosya.

## Genel

**Projen ne yapıyor?**
Öğretmen quiz hazırlıyor (elle ya da yapay zekâ önerisiyle), canlı oturum açıyor; öğrenciler 6 haneli kodla telefondan katılıp süreye karşı yarışıyor. Puan, güç kartları, canlı lider tablosu var; sonunda öğretmen soru bazlı zorluk raporu ve CSV alıyor.

**Neden oyunlaştırma?**
Hedef çocukları teşvik etmek: süre, puan ve sıralama motivasyon veriyor. Ama yanlışa eksi puan yok, her sorudan sonra cesaretlendirici mesaj var; son sıradaki öğrenci de "yarıştım" hissiyle çıksın.

**En zorlandığın kısım?**
Canlı oturumda zamanlama: herkesin aynı anda aynı soruyu görmesi ve sürenin hile yapılamayacak şekilde ölçülmesi. Çözüm: sorunun başlama zamanı sunucuda (`QuestionStartedAt`) tutuluyor, puan sunucu saatine göre hesaplanıyor; tarayıcının saati önemsiz.

## Güvenlik

**Doğru cevap öğrenciye gidiyor mu?**
Hayır. Öğrenciye giden DTO'da (`StudentSessionDto`) doğru cevap alanı soru kapanana kadar hiç doldurulmuyor (null); öğretmen ekranında da gizli (tahtaya yansıyor). Entegrasyon testi sayfa kaynağında doğru cevabın olmadığını kontrol ediyor. 📂 `Business/Dtos/SessionDtos.cs`

**Öğrenci iki kez cevap verebilir mi?**
Hayır. Hem kodda kontrol var hem veritabanında `(ParticipantId, QuestionId)` UNIQUE; aynı anda iki istek gelse bile ikincisi reddediliyor.

**Parolalar nasıl saklanıyor?**
BCrypt ile tuzlu özet; düz metin hiçbir yerde yok. Giriş denemeleri hız sınırlayıcıyla sınırlı; formlarda CSRF token var.

**Başka öğretmen benim raporumu görebilir mi?**
Hayır: her sorguda `TeacherId` sahiplik kontrolü var, değilse 404 dönüyor (varlığını da sızdırmıyor).

## Mimari ve veritabanı

**Neden katmanlı mimari?**
Sorumluluk ayrımı ve test edilebilirlik. Puanlama gibi kurallar Business'ta olduğu için tarayıcı açmadan birim testiyle test edebiliyorum. Eksisi: küçük bir özellik için birkaç dosyaya dokunmak gerekiyor.

**Neden SQLite?**
Kurulum gerektirmiyor, tek dosya, sınıf ölçeğinde (30–40 kişi) yeterli. EF Core sayesinde SQL Server'a geçmek bağlantı dizesi + provider değişikliği.

**Migration nedir?**
Veritabanı şemasının sürüm geçmişi. Kodda modeli değiştirince migration üretiyorum, uygulama açılırken eksik olanlar uygulanıyor; herkesin veritabanı aynı şemada oluyor.

**SignalR neden?**
Sayfa yenilemeden anlık güncelleme için. WebSocket kullanıyor, olmazsa diğer yöntemlere düşüyor; o da olmazsa benim yazdığım 3 saniyelik yoklama devreye giriyor.

## Yapay zekâ

**AI nerede, neden?**
Öğretmenin soru hazırlama yükünü azaltmak için soru önerisinde. Konu + seviye + sayı → istem → JSON çıktı → 10 kurallı doğrulama → öğretmen seçiyor. Anahtar yoksa demo modunda çalışıyor.

**AI yanlış soru üretirse?**
Kod biçim hatalarını eliyor (çift doğru, boş şık, "hepsi" şıkkı, tekrar eden soru…). İçerik doğruluğunu ise öğretmen kontrol ediyor: hiçbir soru onaysız eklenmiyor, varsayılan olarak seçili gelmiyor.

**Geliştirirken AI kullandın mı?**
Evet, yardımcı olarak. Her hafta ne için kullandığımı ve nasıl doğruladığımı AI günlüğüne yazdım. Kodu açıklayabiliyorum ve testlerle doğruladım. 📂 `docs/rapor-ve-ai-gunlugu/`

## Test

**Nasıl test ettin?**
3 seviye: 161 birim + entegrasyon testi (xUnit, gerçek migration'lı bellek içi SQLite), 144 kontrollük uçtan uca script, temiz kurulum testi. Business katmanı kapsamı ~%60, kritik kurallar (puan, güç kartı, rapor) tamamen test edildi.

**Testlerin bulduğu bir hata?**
`ToLowerInvariant` Türkçe "İ"yi "i"ye çevirmiyordu; "HEPSİ" şıkkı yakalanmıyordu. `tr-TR` kültürüyle `TextHelper.Normalize` yazdım. 📂 `docs/hata-kaydi.md`

## Ölçek ve gelecek

**1000 öğrenci aynı anda girse?**
Tek sunucu + SQLite darboğaz olur. SQLite → SQL Server/PostgreSQL, SignalR için Redis backplane ya da Azure SignalR, birden fazla sunucu + yük dengeleyici, lider tablosu için önbellek.

**Yeniden yapsan neyi farklı yapardın?**
Testleri ilk haftadan yazardım (13. haftada Türkçe harf hatası çıktı; erken yazsam erken bulurdum). Bir de soru bankası/etiket sistemi ve görselli soru eklerdim.

## v1.1 — Kahoot'tan esinlenen etkinlikler

**Kahoot'tan ne aldın, neden?**
Doğru/Yanlış sorusu, Anket ve 🔥 cevap serisi. Amaç çeşitlilik: hep aynı tip soru dersi monotonlaştırıyor. Üçü de tek bir `Type` sütunu ve küçük bir hesap sınıfıyla mevcut yapıya oturdu. Puzzle ve yazılı cevap yeni bir cevap modeli istediği için sonraya kaldı. 📂 `docs/kahoot-analizi.md`

**Anket neden başarıya katılmıyor, seri neden puan vermiyor?**
Anketin doğru cevabı yok; katılsaydı herkes yanlış yapmış gibi görünürdü. Seriye bonus puan verilince alttaki öğrenciler küsüyor (Kahoot da bu yüzden kaldırdı); bizim hedefimiz teşvik, o yüzden seri sadece 🔥.

## v1.2 — Çeşitlilik

**Yazılı cevapta doğru cevap nasıl gizli kalıyor?**
Kabul edilen cevaplar öğrenciye giden veride hiç yok; öğrenci metni gönderiyor, sunucu Türkçe küçük harf ve noktalamadan bağımsız karşılaştırıyor. 📂 `QuestionTypeRules.MatchTypedAnswer`, `SessionService.GetCurrentQuestion`

**Resim yüklemeyi nasıl güvenli yaptın?**
Dosyanın ilk baytlarına bakıyorum (adına güvenmiyorum), SVG yok, 2 MB sınırı, rastgele ad, adres deseni kontrolü. 📂 `ImageRules`

**Takım puanı ve rozetler nasıl hesaplanıyor?**
Takım puanı üyelerin ortalaması (kalabalık takım avantajlı olmasın). Rozetler cevaplardan hesaplanıyor, puan vermiyor; amaç kürsüye çıkamayanı da ödüllendirmek. 📂 `TeamRules`, `BadgeCalculator`
