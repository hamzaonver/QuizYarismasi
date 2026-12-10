# v1.1 — Kahoot Analizi ve Eklenen Etkinlikler

**Sürüm:** `v1.1.0` (final v1.0.0'ın üzerine) · Sürüm geçmişi: [CHANGELOG.md](../CHANGELOG.md)

Kahoot, sınıf içi quiz yarışmalarının en bilinen örneği. Projeyi bitirdikten sonra onu referans aldım: hangi etkinlik türleri var, biz hangilerine sahibiz, hangilerini eklemek mantıklı? Amaç **çeşitlilik**: her soru aynı tipte olunca ders monotonlaşıyor.

## 1) Kahoot'ta neler var? (karşılaştırma)

| Kahoot özelliği | Ne işe yarıyor | QuizArena'da | Karar |
|---|---|---|---|
| **Quiz** (çoktan seçmeli) | Klasik soru, hız + doğruluk puanı | ✅ Hafta 6'dan beri (2–6 şık) | Zaten var |
| **True or false** (doğru/yanlış) | Şıklar hazır gelir, değiştirilemez; hızlı dikkat kontrolü | ❌ yoktu | ✅ **Eklendi** |
| **Poll** (anket) | Doğru cevap yok, **puan verilmez**; geri bildirim, yarışmaya mola | ❌ yoktu | ✅ **Eklendi** |
| **Answer streak** (cevap serisi) | Üst üste doğruları 🔥 ile gösterir | ❌ yoktu | ✅ **Eklendi** (puansız) |
| Double points / no points | Soru başına puanı 0, 1000, 2000 yapma | ✅ Puan 0–5000 arası ayarlanabiliyor + 2x güç kartı | Zaten var |
| Podium, lider tablosu | Sonunda ilk 3 | ✅ Hafta 11 | Zaten var |
| Rapor | Soru bazında doğruluk | ✅ Hafta 12 (daha ayrıntılı: zorluk, en çok karıştırılan şık) | Zaten var |
| AI ile soru oluşturma | Konudan soru üretme | ✅ Hafta 10 (doğrulama + öğretmen onayı) | Zaten var |
| Puzzle (sıralama) | Şıkları doğru sıraya dizme | ❌ | ⏳ Sonraya: sürükle-bırak + yeni cevap modeli gerekir |
| Type answer (yazılı cevap) | Kısa cevap yazma | ✅ **v1.2** | [çeşitlilik v1.2](cesitlilik-v1.2.md) |
| Slide (bilgi ekranı) | Sorular arasında bilgi | ✅ **v1.2** (Bilgi kartı) | [çeşitlilik v1.2](cesitlilik-v1.2.md) |
| Team mode, resimli soru, nickname generator | Takım, görsel, takma ad önerisi | ✅ **v1.2** | [çeşitlilik v1.2](cesitlilik-v1.2.md) |
| Slider, word cloud | Sayı tahmini, kelime bulutu | ❌ | ⏳ Sonraya |

Bizde olup Kahoot'ta olmayanlar da var: **güç kartları** (50:50, +10 sn), **AI çıktısının kodla doğrulanması**, **en çok karıştırılan şık** analizi, yanlışa her zaman cesaretlendirici mesaj.

## 2) Eklenen 3 etkinlik

### ⚖️ Doğru / Yanlış sorusu
- Öğretmen bir cümle yazıp **doğru mu yanlış mı** olduğunu işaretliyor. Şıklar **"Doğru"** ve **"Yanlış"** olarak hazır geliyor ve değiştirilemiyor (Kahoot'taki gibi).
- Formdan başka metin gönderilse bile sunucu düzeltiyor (`QuestionTypeRules.Prepare`).
- Öğrenci ekranında "⚖️ Doğru mu, yanlış mı?" rozeti var. Klavyede 1/2 ya da A/B ile cevap verilebiliyor.
- Puanlama, güç kartları ve rapor normal sorudaki gibi çalışıyor. 50:50 kartı 2 şıklı soruda zaten kullanılamıyordu (Hafta 11 kuralı).

### 📊 Anket sorusu
- **Doğru cevap yok, puan yok.** Sınıfın fikrini sormak ("En sevdiğin hayvan?") ya da yarışma çok kızışınca mola vermek için.
- Formdan "doğru" işareti ya da puan gelse bile sunucu sıfırlıyor. Veritabanında anketin hiç doğru şıkkı yok.
- Ankette **güç kartı kullanılamıyor**: puan olmadığı için anlamsız olurdu. Hem ekranda gizli hem sunucuda reddediliyor.
- Öğretmen ekranında soru kapanınca "Doğru cevap: …" yerine **sınıfın dağılımı** gösteriliyor.
- Öğrenciye "fikrini paylaştığın için teşekkürler, senin seçimin: …" mesajı çıkıyor.
- Raporda **ayrı bir "Anket sonuçları" bölümü** var. Anketler sınıf başarısına, zorluğa ve öğrenci başarısına **katılmıyor**; yoksa doğru cevabı olmayan soru herkesi "yanlış yaptı" gibi gösterirdi.

### 🔥 Cevap serisi (answer streak)
- Üst üste en az 2 soru bilen öğrencinin ekranında "🔥 3 soru üst üste doğru! Seri devam ediyor!" yazıyor. Lider tablosunda isminin yanında 🔥3 görünüyor, oturum sonunda en uzun serisi yazıyor.
- Yanlış ya da boş cevap seriyi sıfırlıyor. **Anket seriyi bozmuyor**, çünkü anketin doğrusu yok.
- **Önemli karar — seri ek puan vermiyor.** Kahoot bir dönem seriye bonus puan veriyordu. Öğretmenlerin itirazı, bonusun lider tablosunun altındaki çocukları demotive etmesi ve güçlü öğrencilerle aradaki farkı açmasıydı; Kahoot da seri puanını kaldırdı. Bizim hedefimiz de çocukları teşvik etmek, bu yüzden seri sadece motivasyon için 🔥 olarak gösteriliyor.
- Serisi olmayan öğrenciye "serin bozuldu" gibi olumsuz bir mesaj gösterilmiyor.
- Açık sorunun cevabı seriye sayılmıyor. Yoksa seri artınca "doğru yaptı" anlaşılırdı; aynı kural lider tablosunda da var.

## 3) Teknik olarak ne değişti?

| Katman | Değişiklik | Dosya |
|---|---|---|
| Entities | `QuestionType` enum (0 Çoktan seçmeli, 1 Doğru/Yanlış, 2 Anket), `Question.Type` | `Enums/QuestionType.cs`, `Question.cs` |
| Data | Yeni sütun + `CHECK ("Type" IN (0,1,2))`, migration `V11_SoruTurleri`. Eski sorular otomatik 0 oluyor, veri bozulmuyor | `QuizArenaDbContext.cs`, `Migrations/…V11_SoruTurleri.cs` |
| Data (örnek veri) | "Karışık Etkinlikler: Doğa ve Hayvanlar" quizi; önceden kurulmuş veritabanına da eksikse ekleniyor | `Seed/DbInitializer.cs` |
| Business | Tür kuralları: `Prepare` + doğrulama | `Validation/QuestionTypeRules.cs`, `QuizValidator.cs` |
| Business | Seri hesabı | `Scoring/StreakCalculator.cs`, `LeaderboardBuilder.cs` |
| Business | Ankette kart yok, anket geri bildirimi, seri | `Services/SessionService.cs` |
| Business | Rapor: anketler ayrı, başarıya katılmıyor | `Analysis/SessionReportBuilder.cs`, `Dtos/ReportDtos.cs` |
| Web | Soru türü seçimi (kartlar), "+ Doğru / Yanlış" ve "+ Anket" butonları, tür rozetleri, 🔥 rozetleri, anket sonuçları | `QuestionForm`, `Details`, `Play`, `Host`, `Report`, `_Leaderboard`, `site.js` (`setupQuestionTypeForm`), `site.css` |

**Doğru cevap kuralı korunuyor:** öğrenciye giden `LiveQuestionDto`'ya sadece soru **türü** eklendi; doğru şık bilgisi hâlâ yok.

**Eski haftalar bozulmadı:** tür belirtilmeyen her soru çoktan seçmeli. AI ile üretilen sorular da öyle. Eski testlerin hepsi geçiyor.

## 4) Test

| Test | Sonuç |
|---|---|
| Birim (xUnit) | +21 test: tür kuralları (`QuestionTypeRulesTests`), seri hesabı ve anketli rapor (`StreakCalculatorTests`) |
| Entegrasyon (xUnit) | +3 test: türlerin veritabanına kaydı, ankette puan/kart yok, serinin öğrenci ekranı (`QuestionTypeTests`) |
| Uçtan uca | Yeni **"14) v1.1"** bölümü, 20 kontrol. Toplam **119 kontrol** |
| Toplam xUnit | **118 test** (86 birim + 32 entegrasyon) |

## 5) Ekran görüntüleri

| | |
|---|---|
| ![Karışık quiz](ekran-goruntuleri/10-karisik-quiz.png) | ![Soru türü seçimi](ekran-goruntuleri/11-soru-turu-dogru-yanlis.png) |
| ![Anket - öğretmen](ekran-goruntuleri/15-anket-ogretmen.png) | ![Rapor - anket sonuçları](ekran-goruntuleri/17-rapor-anket.png) |
| <img src="ekran-goruntuleri/12-dogru-yanlis-mobil.png" width="220"> <img src="ekran-goruntuleri/13-seri-mobil.png" width="220"> | <img src="ekran-goruntuleri/14-anket-mobil.png" width="220"> <img src="ekran-goruntuleri/16-oturum-sonu-seri.png" width="220"> |

## 6) Olası sorular — kısa cevaplar

**Neden bu üçünü seçtin?**
> "Kahoot'ta en çok kullanılan türler bunlar ve hepsi çocuklar için anlaşılır. Hepsi mevcut yapıya küçük bir değişiklikle oturuyor: tek bir `Type` sütunu ve tek bir hesap sınıfı. Puzzle ve yazılı cevap ise yeni bir cevap modeli istiyor, onları sonraya bıraktım."

**Anketi raporda neden başarıya katmadın?**
> "Anketin doğru cevabı yok. Katsaydım herkes 'yanlış yapmış' gibi görünür, sınıf başarısı haksız yere düşerdi. O yüzden anketi ayrı bölümde, sadece dağılım olarak gösteriyorum."

**Seri neden puan vermiyor?**
> "Kahoot'ta da önce puan veriyordu. Öğretmenler, bonusun güçlü öğrencilerle diğerleri arasındaki farkı açtığını ve alttakileri küstürdüğünü söyledi; Kahoot da kaldırdı. Bizim hedefimiz teşvik etmek, o yüzden seri sadece 🔥 olarak gösteriliyor."

**Doğru/Yanlış'ta öğretmen şıkları değiştirirse?**
> "Değiştiremez. Form kutuları salt okunur, ama asıl koruma sunucuda: `QuestionTypeRules.Prepare` şıkları her zaman 'Doğru' ve 'Yanlış' yapıyor. Tarayıcıdan sahte istek gönderilse bile böyle kaydediliyor; entegrasyon testi bunu deniyor."

**Veritabanı değişikliği eski veriyi bozdu mu?**
> "Hayır. Migration yeni sütunu varsayılan 0 ile ekliyor, yani eski sorular çoktan seçmeli kalıyor. CHECK kısıtı sadece 0, 1 ve 2'ye izin veriyor."

---

Kaynaklar:
- [Kahoot! question types (support.kahoot.com)](https://support.kahoot.com/hc/articles/115002308428)
- [How points work (support.kahoot.com)](https://support.kahoot.com/hc/articles/115002303908)
- [Experimenting with Answer Streaks (Inside Kahoot!, Medium)](https://medium.com/inside-kahoot/experimenting-with-answer-streaks-to-help-make-learning-awesome-3b3357e42595)
- [Disable Answer Streak Bonus (Kahoot! topluluk forumu)](https://support.kahoot.com/hc/en-us/community/posts/360033686653/comments/360010904914)
