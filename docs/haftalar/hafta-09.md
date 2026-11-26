# Hafta 9 — Harici API Entegrasyonu: Gerçek Zamanlı İletişim (WebSocket)

**Amaç:** Canlı quiz için gerçek zamanlı iletişimi kurmak.

**Sürüm:** `v0.9.0` · Sürüm geçmişi: [CHANGELOG.md](../../CHANGELOG.md)

## Yapılan teknik çalışmalar

| PDF'teki görev | Ne yaptım | Nerede |
|---|---|---|
| WebSocket bağlantısı | **SignalR** ile `/hubs/quiz` adresinde bir hub açtım. Tarayıcı sayfa açılınca bağlanıyor ve `JoinSession(oturumId)` ile o oturumun grubuna giriyor. Sadece giriş yapmış kullanıcı bağlanabilir, gruba da sadece oturumun öğretmeni ve katılan öğrenciler girebilir | `Web/Hubs/QuizHub.cs`, `Program.cs` → `AddSignalR`, `MapHub` |
| Olay yayını | Bir şey olunca (öğrenci katıldı, oturum başladı, soru değişti, cevap geldi, oturum bitti) sunucu o oturumdaki herkese anında haber yolluyor | `Web/Hubs/SessionNotifier.cs`, `SessionController`, `StudentController` |
| Hata / yeniden bağlanma | Bağlantı koparsa 0-2-5-10-20 sn aralıklarla kendisi yeniden bağlanıyor, ekranda "Bağlantı koptu, yeniden bağlanıyor…" yazıyor. Bağlanınca gruba tekrar giriyor ve kaçırdığı bir şey var mı diye durumu bir kez soruyor. Hiç bağlanamazsa Hafta 7'deki 3 saniyelik yoklamaya (polling) geçiyor | `wwwroot/js/site.js` → `connectToSession`, `setLiveStatus` |
| Öğrencinin cevap vermesi | Şıklar artık buton. Basınca sunucu 4 kuralı kontrol ediyor (oturum aktif mi, daha önce cevapladı mı, şık geçerli mi, süre doldu mu) ve cevabı `ParticipantAnswers` tablosuna kaydediyor | `SessionService.SubmitAnswerAsync`, `StudentController.Answer`, `Views/Student/Play.cshtml` |
| Süre (zaman aşımı) | Sorunun başladığı an sunucuda tutuluyor (`QuestionStartedAt`, yeni migration). Kalan süre sunucu saatine göre hesaplanıyor, ekranda geri sayım var. Süre bitince gelen cevap reddediliyor (ağ gecikmesi için 2 sn pay) | `QuizSession.cs`, `Migrations/..._Hafta9_SoruBaslangicZamani.cs`, `SessionRules.AnswerGraceSeconds` |
| Hız sınırı (rate limit) | Bir öğrenci 10 saniyede en fazla 10 cevap isteği gönderebiliyor, fazlası **429** hatası alıyor | `Program.cs` → `AddRateLimiter`, `StudentController.Answer` → `[EnableRateLimiting("cevap")]` |
| Öğretmen ekranı | Katılımcı listesi ve "kaç kişi cevapladı" sayacı sayfa yenilenmeden güncelleniyor. Süre bitince ya da herkes cevaplayınca soru **kapanıyor**: doğru şık ve hangi şıkkı kaç kişinin seçtiği gösteriliyor | `Views/Session/Host.cshtml`, `SessionService.GetHostViewAsync` |
| Öğrenciye geri bildirim | Bir sonraki soruda "🎉 Bildin!" ya da "💪 Sorun değil, bir sonrakinde yaparsın!" mesajı ve doğru cevap çıkıyor (çocukları teşvik etmek için yanlışta da olumlu mesaj) | `Views/Student/Play.cshtml`, `AnswerFeedbackDto` |

## Gönderilen olaylar

| Olay | Ne zaman | Kime | Ekranda ne oluyor |
|---|---|---|---|
| `ParticipantsChanged` | Öğrenci katılınca | Oturumdaki herkes | Öğretmen listesine isim eklenir, öğrencide sayı artar |
| `StateChanged` | Başlat / Sonraki soru / Bitir / İptal | Oturumdaki herkes | Sayfa yenilenir, yeni soru gelir |
| `AnswerCountChanged` | Bir öğrenci cevap verince | Oturumdaki herkes | "3 / 20 cevapladı" sayacı artar; herkes cevaplayınca öğretmen ekranında doğru cevap açılır |

Olayın içinde **doğru cevap yok**. Öğrenci sayfası da doğru cevabı içermiyor; doğru cevap ancak soru kapandıktan sonra gösteriliyor.

## Akış (öğrenci cevap verince)

```
Öğrenci "B" butonuna basar
  → POST /Student/Answer/5  (optionIndex=1, CSRF anahtarıyla)
  → [Hız sınırı] 10 sn'de 10'dan fazlaysa 429
  → SessionService.SubmitAnswerAsync: aktif mi? daha önce cevapladı mı? şık geçerli mi? süre doldu mu?
  → ParticipantAnswers tablosuna kayıt (aynı soruya 2. kayıt UNIQUE indeks yüzünden olamaz)
  → SessionNotifier.AnswerCountChangedAsync → hub → öğretmenin ekranı: "2 / 2 cevapladı"
  → Öğrenciye "Cevabın kaydedildi!" (sayfa yenilenir)
```

## Test

- `scripts\entegrasyon-testi.bat` → yeni **"8) Hafta 9"** bölümü: SignalR istemcisi yükleniyor mu, girişsiz bağlantı reddediliyor mu, cevap kaydı, ikinci cevap engeli, geçersiz şık, doğru cevabın erken gösterilmemesi, süre dolunca cevap reddi, hız sınırı (429). Önceki haftaların kontrolleri aynen duruyor.
- Elle deneme: iki tarayıcı aç (biri gizli pencere). Birinde öğretmen, diğerinde öğrenci. Öğrenci katılınca öğretmen ekranı **yenilemeden** güncelleniyor; öğretmen "Başlat"a basınca öğrencide soru anında açılıyor.
- Yeniden bağlanmayı denemek: site açıkken Visual Studio'da durdur (Shift+F5) → rozet sarı "yeniden bağlanıyor…" olur → tekrar başlat (F5) → yeşil "● Canlı" olur.

## Gösterilecek ilerleme

**API entegrasyonunun çalıştığı bir akış:** öğrenci katılır → öğretmen ekranı anında güncellenir → Başlat → öğrenci ekranında soru açılır → öğrenci cevaplar → öğretmenin sayacı artar → herkes cevaplayınca doğru cevap görünür.

## Kontrol kriterleri

- [x] API anahtarı depoda değil → Gerçek zamanlı bağlantıda ayrı anahtar yok, giriş çereziyle doğrulanıyor. Dış servis anahtarı (Hafta 10 yapay zekâ) sadece **ortam değişkeninde**, `appsettings.json`'da ve GitHub'da yok.
- [x] Hatalar yönetiliyor → yeniden bağlanma, yedek mod (polling), bildirim gönderilemezse işlem bozulmuyor (try/catch), sunucu tarafı kurallar, 429
- [x] Entegrasyon doğru → entegrasyon testi + iki tarayıcıyla elle deneme

---

## Sözlü sınav soruları — cevaplar

### 1) Gerçek zamanlılığı nasıl sağladın?

> "ASP.NET Core ile hazır gelen **SignalR** kütüphanesini kullandım. Tarayıcı sayfa açılınca sunucuya bir **WebSocket** bağlantısı açıyor ve bağlantı açık kalıyor. Böylece sunucu, tarayıcı sormadan ona mesaj gönderebiliyor. Hafta 7'de her sayfa 3 saniyede bir 'yeni bir şey var mı?' diye soruyordu (polling); şimdi bir şey olduğu anda sunucu haber veriyor.
>
> Her oturumun ayrı bir **grubu** var (`oturum-5` gibi). Öğretmen 'Sonraki soru'ya basınca controller `SessionNotifier.StateChangedAsync` çağırıyor, o da sadece o gruba `StateChanged` olayını gönderiyor. Öğrencinin tarayıcısı bu olayı alınca sayfayı yeniliyor ve yeni soru geliyor."

📂 Göster: `Web/Hubs/QuizHub.cs` (`JoinSession`), `Web/Hubs/SessionNotifier.cs`, `SessionController.Next` içindeki `await _notifier.StateChangedAsync(id);`

### 2) Bağlantı koparsa ne yapıyorsun?

> "Üç kademe var:
> 1. **Otomatik yeniden bağlanma:** `withAutomaticReconnect([0, 2000, 5000, 10000, 20000])` — hemen, sonra 2, 5, 10, 20 saniye sonra tekrar deniyor. Bu sırada ekrandaki rozet sarı olup 'Bağlantı koptu, yeniden bağlanıyor…' yazıyor.
> 2. **Yeniden bağlanınca:** Gruba tekrar katılıyor (`JoinSession`) ve koptuğu sırada soru değişmiş olabilir diye durumu sunucudan bir kez soruyor (`checkStateOnce`). Değiştiyse sayfayı yeniliyor.
> 3. **Hiç bağlanamazsa:** (okul ağı WebSocket'i engelliyorsa ya da script yüklenemezse) Hafta 7'deki 3 saniyelik yoklamaya geçiyor, rozet 'Yedek mod' oluyor. Yani site yine çalışıyor, sadece biraz gecikmeli.
>
> Zaman aşımı da ayarlı: sunucu 15 saniyede bir 'buradayım' diyor, 30 saniye ses gelmezse bağlantı kopmuş sayılıyor.
>
> Bir de cevaplar veritabanına kaydedildiği için bağlantı kopsa bile veri kaybolmuyor; bildirim gitmese bile sayfa yenilenince güncel durum geliyor."

📂 Göster: `wwwroot/js/site.js` → `connectToSession` (onreconnecting, onreconnected, onclose), `setLiveStatus`

### 3) API anahtarını nasıl ve nerede sakladın?

> "Gerçek zamanlı bağlantı kendi sunucumda çalıştığı için ayrı bir anahtar gerekmiyor; kimlik doğrulama **giriş çereziyle** yapılıyor. Hub'ın üstünde `[Authorize]` var, giriş yapmamış biri bağlanamıyor. Gruba katılırken de 'bu kullanıcı bu oturumun öğretmeni ya da katılımcısı mı' diye kontrol ediyorum, değilse hata veriyor.
>
> Dış servisin (Hafta 10'daki yapay zekâ) anahtarını ise **ortam değişkeninde** (`QUIZARENA_AI_API_KEY`) tutuyorum. Kodda, `appsettings.json`'da ve GitHub'da anahtar yok. Anahtarı koda yazarsam GitHub'a yüklenince herkes görür ve benim adıma kullanabilir; bu sık yapılan bir hata."

📂 Göster: `QuizHub.cs` → `[Authorize]` ve `CanWatchAsync`; `.gitignore`; `docs/guvenlik-notu.md`

### 4) API çağrısı başarısızsa ne oluyor?

> "Birkaç durum var:
> - **Bildirim gönderilemezse:** `SessionNotifier` içinde `try/catch` var. Hata loglanıyor ama öğrencinin cevabı zaten veritabanına kaydedildiği için işlem bozulmuyor.
> - **Gruba katılma reddedilirse** (yetkisiz kullanıcı): sunucu `HubException` fırlatıyor, tarayıcı yedek moda geçiyor; ama yedek adres de sahiplik kontrolü yaptığı için yine bir şey göremiyor.
> - **Cevap kuralı bozulursa** (süre doldu, ikinci cevap, geçersiz şık): servis `Result.Fail` dönüyor, öğrenciye anlaşılır bir mesaj gösteriliyor ('Süre doldu, cevabın kaydedilmedi').
> - **Çok hızlı istek gelirse:** hız sınırı 429 döndürüyor, 'Biraz yavaş!' sayfası çıkıyor.
> - **Aynı anda iki kez basılırsa:** veritabanındaki UNIQUE indeks ikinci kaydı engelliyor, `DbUpdateException` yakalanıp 'zaten cevapladın' deniyor."

📂 Göster: `SessionNotifier.SendAsync` (try/catch), `SessionService.SubmitAnswerAsync` (4 kural)

### 5) Yanıtı nasıl ayrıştırdın?

> "SignalR mesajları **JSON** olarak geliyor ve istemci kütüphanesi bunları JavaScript nesnesine çeviriyor. Örneğin `AnswerCountChanged` olayı `{ answered: 2, total: 5 }` şeklinde geliyor, ben de `data.answered` ile sayıyı alıp ekrana yazıyorum. Katılımcı listesi bir isim dizisi olarak geliyor; isimleri `textContent` ile yazıyorum ki bir öğrenci takma adına HTML kodu yazarsa çalışmasın (XSS önlemi).
>
> Yedek moddaki yoklama adresi de JSON dönüyor: `{ status, currentQuestionIndex, participants, answeredCount }`. `response.json()` ile nesneye çevirip durumu sayfadaki durumla karşılaştırıyorum; farklıysa sayfayı yeniliyorum."

📂 Göster: `Host.cshtml` alttaki script (`AnswerCountChanged: function (data) {...}`), `site.js` → `checkStateOnce`, `updateParticipantList`

---

## Teorik kavramlar (kısa)

| Kavram | Kısaca | Projede |
|---|---|---|
| **REST** | Kaynaklara adresle ulaşma, HTTP fiilleriyle işlem: GET okur, POST gönderir. Her istek bağımsızdır | `GET /Session/State/5` durumu JSON verir, `POST /Student/Answer/5` cevap gönderir |
| **WebSocket** | Tarayıcı ile sunucu arasında açık kalan, iki yönlü bağlantı | SignalR `/hubs/quiz` |
| **API kimlik doğrulama** | İsteği kimin yaptığını kanıtlama (çerez, token, API anahtarı) | Hub'da giriş çerezi + `[Authorize]`; dış API'de ortam değişkenindeki anahtar |
| **Rate limit** | Belirli sürede izin verilen en fazla istek sayısı; aşılırsa 429 | Cevap: 10 sn'de 10 istek |
| **Zaman aşımı (timeout)** | Cevap belli sürede gelmezse beklemeyi bırakmak | SignalR 30 sn; soru süresi sunucuda ölçülüyor |
| **Hata yönetimi** | Hatayı yakalayıp kullanıcıya anlaşılır mesaj vermek, sistemi çökertmemek | `Result.Fail`, try/catch, yedek mod |

## Sık yapılan hatalar ve benim önlemim

| Hata | Önlem |
|---|---|
| Anahtarı koda gömmek | Anahtar ortam değişkeninde; hub'da anahtar yerine çerez |
| Hataları yakalamamak | Bildirimde try/catch, servis kuralları `Result` ile, yedek mod |
| Zaman aşımını yönetmemek | Soru süresi sunucu saatiyle ölçülüyor; SignalR keep-alive / timeout ayarlı |

## Bu haftanın AI günlüğü

[rapor-ve-ai-gunlugu/hafta-09/](../rapor-ve-ai-gunlugu/hafta-09/)
