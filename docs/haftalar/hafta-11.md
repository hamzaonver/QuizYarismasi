# Hafta 11 — İleri Modül: Puan ve Lider Tablosu

**Amaç:** Puanlama ve canlı lider tablosu modülünü geliştirmek.

**Sürüm:** `v0.11.0` · Sürüm geçmişi: [CHANGELOG.md](../../CHANGELOG.md)

## Yapılan teknik çalışmalar

| PDF'teki görev | Ne yaptım | Nerede |
|---|---|---|
| Puanlama (süre bonusu) | Doğru cevap sorunun puanının **yarısını** garanti ediyor, diğer yarısı **hız bonusu**: ne kadar hızlı cevaplarsan o kadar çok. Yanlış/boş = 0 (eksi puan yok, çocuklar cesaretini kaybetmesin). Süre sunucuda ölçülüyor | `Business/Scoring/ScoreCalculator.cs` |
| Lider tablosu | Puana göre sıralama, eşitlikte hızlı olan önde, tam eşitse aynı sıra. Öğretmen ekranında ilk 10 (bitince herkes), öğrenci ekranında ilk 5 + kendi sırası. **Soru açıkken o sorunun puanları gizli**, soru kapanınca açılıyor | `Business/Scoring/LeaderboardBuilder.cs`, `Views/Shared/_Leaderboard.cshtml` |
| Canlı güncelleme | Herkes cevaplayınca sunucu `LeaderboardChanged` olayını yayınlıyor (Hafta 9'daki SignalR), öğrenci ekranındaki tablo ve sıra **sayfa yenilenmeden** güncelleniyor. Süre bitince de öğrenci ekranı tabloyu JSON olarak çekiyor | `SessionNotifier.LeaderboardChangedAsync`, `StudentController.Leaderboard`, `site.js` → `refreshLeaderboard` |
| Güç kartları | Her öğrencinin 3 kartı var, her biri oturumda **1 kez**: **2x Puan** (bilirse puan ikiye katlanır), **50:50** (iki yanlış şık elenir), **+10 sn** (o soruda fazladan süre) | `PowerCardType.cs`, `PowerCardUse.cs`, `SessionService.UsePowerCardAsync`, `PowerCardRules.cs` |
| Veri modeli | Yeni tablo **PowerCardUses** (katılımcı + soru + kart türü). Puanlar Hafta 4'ten beri olan `ParticipantAnswers.PointsAwarded`, `ResponseTimeMs` ve `Participants.TotalScore` alanlarında | `Migrations/..._Hafta11_GucKartlari.cs`, `QuizArenaDbContext.cs` |
| Kürsü | Oturum bitince öğretmen ekranında ilk 3 kürsüde, öğrenci "1. oldun · Muhteşemsin, kürsüdesin!" ya da teşvik mesajı görüyor | `Session/Host.cshtml`, `Student/Play.cshtml` |

## Puan formülü

```
taban      = soru puanı / 2                                   (doğru cevabın garantisi)
hız bonusu = (soru puanı - taban) x (1 - geçen süre / soru süresi)
puan       = (taban + hız bonusu) x (2x kartı varsa 2, yoksa 1)
yanlış / boş cevap = 0
```

| Örnek (1000 puan, 20 sn) | Hesap | Puan |
|---|---|---|
| 0. saniyede doğru | 500 + 500 x 1 | **1000** |
| 5. saniyede doğru | 500 + 500 x 0,75 | **875** |
| 20. saniyede doğru | 500 + 0 | **500** |
| 5. saniyede doğru + 2x kartı | 875 x 2 | **1750** |
| Yanlış | — | **0** |

Neden yarısı garanti? Sadece hıza göre verseydim, yavaş okuyan ama doğru bilen bir çocuk neredeyse hiç puan alamazdı. Projenin amacı çocukları **teşvik etmek**; doğru bilmek her zaman iyi puan getiriyor, hız sadece bonus.

Öğrenci sonraki soruda puanının dökümünü görüyor: *"🎉 Bildin! +875 puan · 500 doğru cevap + 375 hız bonusu"*.

## Veri modeli

```
Participants (1) ──< ParticipantAnswers >── (1) Questions        (Hafta 4)
     │                PointsAwarded, ResponseTimeMs, IsCorrect
     │
     └──────────< PowerCardUses >──────────── (1) Questions        (Hafta 11, yeni)
                   CardType (1=2x, 2=50:50, 3=+10sn), UsedAt
                   UNIQUE (ParticipantId, CardType)   -> her kart oturumda 1 kez
                   UNIQUE (ParticipantId, QuestionId) -> bir soruda en fazla 1 kart
                   CHECK  CardType IN (1, 2, 3)
```

Lider tablosu ayrı bir tabloda **tutulmuyor**; her seferinde cevaplardan hesaplanıyor. Böylece puanlar iki yerde tutulup birbirini tutmaz hale gelemiyor. (Toplam puan hızlı göstermek için `Participants.TotalScore`'da da var, cevap kaydedilirken aynı anda güncelleniyor.)

## İş kuralları

| # | Kural | Neden | Nerede |
|---|---|---|---|
| 1 | Her kart oturumda 1 kez | Kart değerli olsun, öğrenci ne zaman kullanacağını düşünsün (strateji) | `UsePowerCardAsync` Kural 5 + UNIQUE indeks |
| 2 | Bir soruda en fazla 1 kart | 2x + 50:50 + 10 sn aynı soruda çok güçlü olur | Kural 6 + UNIQUE indeks |
| 3 | Kart cevaptan **önce** kullanılır | Yoksa öğrenci doğru bildiğini anladıktan sonra 2x yapardı | Kural 3 |
| 4 | Süre bittiyse kart yok | — | Kural 4 |
| 5 | 50:50 en az 3 şıklı soruda | 2 şıklı soruda bir şık elenince cevap direkt belli olur | Kural 7 |
| 6 | 50:50'de elenen şıklar sayfa yenilenince **değişmiyor** | Yoksa yenileyerek doğru şıkkı bulabilirdi | `PowerCardRules.GetFiftyFiftyHiddenIndexes` (sabit tohumlu Random) |
| 7 | Elenen şık seçilemez | Butonu formdan elle gönderse bile sunucu reddediyor | `SubmitAnswerAsync` |
| 8 | +10 sn kullanan varsa soru 10 sn geç kapanır | Öğretmen ekranında doğru cevap erken görünmesin, o öğrenci tahtadan bakmasın | `GetCloseLimitSeconds` |
| 9 | Açık sorunun puanı tabloda ve öğrencinin puanında gizli | Biri cevap verince puanı artarsa "o doğru yaptı" diye anlaşılır, doğru cevap ortaya çıkar | `LeaderboardBuilder.Build(session, hiddenQuestionId)` |
| 10 | Eksi puan yok | Çocuklar yanlış yapmaktan korkmasın | `ScoreCalculator` |
| 11 | Sahiplik: kartı ve tabloyu sadece o oturumun katılımcısı kullanabilir/görebilir | — | `me == null` → 403 |

## Test

- `scripts\entegrasyon-testi.bat` → yeni **"10) Hafta 11"** bölümü (18 kontrol): kartların görünmesi, 2x, aynı soruda ikinci kart, uydurma kart türü, açık soruda puanın gizli olması, cevaptan sonra kart yok, süre bonusu (Ali ≈ 2000, Ayse ≈ 875), sıralama, JSON lider tablosu, puan dökümü, 50:50 (doğru şık kalıyor), elenen şık seçilemez, +10 sn, 2 şıklıda 50:50 yok, aynı kart ikinci kez yok, kürsü, öğrencinin sırası. Toplam **80 kontrol**, önceki haftaların hepsi hâlâ geçiyor.

## Gösterilecek ilerleme

**Puan ve Lider Tablosu çalışır hâlde:** iki tarayıcı (öğretmen + öğrenci). Öğrenci 2x kartını kullanıp hemen cevaplar → herkes cevaplayınca öğretmen ekranında lider tablosu güncellenir, öğrencinin ekranındaki sıra sayfa yenilenmeden değişir → sonraki soruda puan dökümü → 50:50 → bitir → kürsü.

## Kontrol kriterleri

- [x] Puan ve Lider Tablosu çalışıyor
- [x] Doğrulama/iş kuralları uygulanıyor (11 kural; önemlileri veritabanında da UNIQUE/CHECK ile)
- [x] Önceki modüllerle tutarlı (Hafta 4 tabloları, Hafta 7 oturum, Hafta 9 SignalR ve cevap, entegrasyon testi 80/80)

---

## Sözlü sınav soruları — cevaplar

### 1) Puanı nasıl hesapladın?

> "Puanı `ScoreCalculator` sınıfı hesaplıyor; veritabanına dokunmuyor, sadece matematik. Doğru cevap sorunun puanının yarısını garanti ediyor, diğer yarısı hız bonusu: `(1 - geçen süre / soru süresi)` ile çarpılıyor. 1000 puanlık 20 saniyelik soruyu 5. saniyede bilen 500 + 375 = 875 alıyor. 2x kartı varsa ikiyle çarpılıyor. Yanlışa 0 veriyorum, eksi yok.
>
> Süre **sunucuda** ölçülüyor: soru ekrana geldiği an `QuestionStartedAt` olarak kaydediliyor (Hafta 9), cevap gelince aradaki fark hesaplanıyor. Tarayıcının saatine güvenmiyorum, yoksa öğrenci saatini değiştirip hızlı cevaplamış gibi görünebilirdi."

📂 Göster: `ScoreCalculator.Calculate`, `SessionService.SubmitAnswerAsync` → `ScoreCalculator.Calculate(...)` satırı

### 2) Lider tablosunu nasıl güncelledin?

> "Lider tablosunu ayrı bir tabloda tutmuyorum, `LeaderboardBuilder` her seferinde cevaplardan hesaplıyor: puana göre sırala, eşitse doğru cevaplardaki toplam süresi az olan önde, o da eşitse aynı sırayı paylaşırlar.
>
> Güncelleme Hafta 9'daki SignalR ile oluyor: son öğrenci de cevap verince soru kapanıyor, `StudentController.Answer` içinde `LeaderboardChangedAsync` çağrılıyor ve o oturumdaki herkese yeni tablo gidiyor. Öğrencinin tarayıcısı `/Student/Leaderboard/5` adresinden kendi sırasıyla birlikte tabloyu JSON alıp ekrana çiziyor, sayfa yenilenmiyor. Süre bittiğinde de (herkes cevaplamadıysa) öğrencinin sayfası 1,5 saniye sonra tabloyu kendisi çekiyor. Öğretmen ekranı ise soru kapanınca yenilenip doğru cevapla birlikte güncel tabloyu gösteriyor.
>
> Önemli nokta: soru açıkken o sorunun puanlarını tabloya katmıyorum. Yoksa Ali cevap verince puanı artar ve herkes 'Ali'nin seçtiği doğruymuş' diye anlardı."

📂 Göster: `LeaderboardBuilder.Build` (hiddenQuestionId), `StudentController.Answer` → `if (result.Data.QuestionClosed)`, `site.js` → `refreshLeaderboard`

### 3) Bu modülün verisini nasıl modelledin?

> "Puanın verisi Hafta 4'te zaten tasarlanmıştı: `ParticipantAnswers` tablosunda her cevabın `PointsAwarded`, `ResponseTimeMs` ve `IsCorrect` alanları var; `Participants` tablosunda `TotalScore`. Bu hafta sadece güç kartları için **`PowerCardUses`** tablosu ekledim: hangi katılımcı, hangi soruda, hangi kartı kullandı. Kart türü bir enum (`PowerCardType`: 1, 2, 3), veritabanında CHECK kuralıyla sadece bu üç değer kabul ediliyor.
>
> İki UNIQUE indeks var: `(ParticipantId, CardType)` her kartın oturumda bir kez kullanılmasını, `(ParticipantId, QuestionId)` bir soruda tek kart kullanılmasını **veritabanı seviyesinde** garanti ediyor. Katılımcı silinirse kartları da silinsin diye Cascade, soru silinmesin diye Restrict. Değişikliği migration ile yaptım (`Hafta11_GucKartlari`); site açılınca kendisi uygulanıyor, eski verilere dokunmuyor."

📂 Göster: `PowerCardUse.cs`, `QuizArenaDbContext.cs` → `PowerCardUses` bölümü, `Migrations/..._Hafta11_GucKartlari.cs`

### 4) Bu modülde hangi iş kuralını neden koydun?

> "En önemlileri:
> - **Kart cevaptan önce kullanılmalı:** Yoksa öğrenci cevap verip doğru olduğuna emin olunca 2x yapardı.
> - **Her kart oturumda 1 kez, bir soruda 1 kart:** Kartlar değerli olsun, öğrenci ne zaman kullanacağını düşünsün. Bunlar hem serviste kontrol ediliyor hem veritabanında UNIQUE indeks var; öğrenci butona çok hızlı iki kez basarsa ikinci kayıt veritabanında takılıyor.
> - **50:50 sadece 3+ şıklı soruda ve elenen şıklar sabit:** 2 şıklıda cevabı direkt verir; elenenler sayfa yenilenince değişseydi öğrenci yenileyerek doğruyu bulurdu. O yüzden Random'a sabit tohum veriyorum.
> - **+10 sn kullanan varsa soru geç kapanır:** Öğretmen ekranı doğru cevabı erken gösterirse o öğrenci tahtadan bakardı.
> - **Eksi puan yok, doğru bilen en az yarı puan alır:** Çocuklar yanlış yapmaktan ya da yavaş kalmaktan korkmasın.
>
> Formdan gelen kart türüne de güvenmiyorum: biri `cardType=7` gönderirse 'Böyle bir güç kartı yok' diyor."

📂 Göster: `SessionService.UsePowerCardAsync` (Kural 1-7)

### 5) Bu modülü diğer modüllerle nasıl entegre ettin?

> "- **Hafta 4 (veritabanı):** Puan alanları oradaydı, yeni tablo migration ile eklendi.
> - **Hafta 7 (canlı oturum):** Puan ve kartlar `SessionService` içinde, oturumun mevcut sorusu ve durumuna göre çalışıyor; sahiplik kontrolleri aynı (`me == null` → 403).
> - **Hafta 9 (gerçek zamanlı):** Cevap kaydı oradaydı, sadece puan satırı `ScoreCalculator`'a bağlandı. Lider tablosu aynı SignalR grubuna `LeaderboardChanged` olayıyla gidiyor. Süre kontrolü +10 sn kartını biliyor.
> - **Hafta 10 (AI):** AI ile üretilen sorular normal soru olduğu için puanlama onlarda da aynı.
>
> Hesap kısmını ayrı sınıflara koydum (`ScoreCalculator`, `LeaderboardBuilder`, `PowerCardRules`) ki `SessionService` şişmesin ve her parça ayrı açıklanabilsin (modülerlik). Entegrasyon testi 80 kontrolle bütün haftaları birlikte deniyor."

📂 Göster: `Business/Scoring/` klasörü, `scripts/entegrasyon-testi.bat` sonucu

---

## Teorik kavramlar (kısa)

| Kavram | Kısaca | Projede |
|---|---|---|
| **Veri modeli** | Tablolar, alanlar ve aralarındaki ilişkiler | `PowerCardUses` (Participant 1-N, Question 1-N), UNIQUE ve CHECK kuralları |
| **İş kuralı / doğrulama** | Uygulamanın uyması gereken kurallar ve bunların kontrolü | 11 kural; serviste + veritabanında |
| **Modülerlik** | Her parçanın tek bir işi olması, diğerlerinden ayrı değiştirilebilmesi | Hesap (`Scoring`), kurallar (`PowerCardRules`), yayın (`SessionNotifier`) ayrı |

## Sık yapılan hatalar ve benim önlemim

| Hata | Önlem |
|---|---|
| Doğrulamayı atlamak | Kart türü, zaman, cevap durumu, şık sayısı serviste kontrol ediliyor; formdaki değere güvenilmiyor |
| Erişim/sahiplik kontrolünü unutmak | Sadece o oturumun katılımcısı kart kullanabilir ve tabloyu görebilir; öğretmen ekranı sadece oturumu açan öğretmende |
| İlişkili kayıtları yönetmemek | Oturum iptal edilince katılımcılar ve kartları Cascade ile siliniyor; soru Restrict ile korunuyor |

## Bu haftanın AI günlüğü

[rapor-ve-ai-gunlugu/hafta-11/](../rapor-ve-ai-gunlugu/hafta-11/)
