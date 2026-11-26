# Demo Senaryosu — Hafta 9, 10 ve 11 (v0.11.0)

Her haftanın "Gösterilecek ilerleme" maddesi için kısa, adım adım gösterim. Hesaplar ve hazırlık [vize demo senaryosundakiyle](demo-senaryosu.md) aynı.

**Hazırlık (2 dk):** Visual Studio → F5 (ya da `scripts\demo-link.bat`). Tarayıcıda iki pencere yan yana: normal pencere **öğretmen** (`ogretmen@quizarena.test` / `Ogretmen123!`), gizli pencere **öğrenci** (`ogrenci1@quizarena.test` / `Ogrenci123!`). İkinci öğrenci için telefon ya da başka tarayıcı (`ogrenci2@quizarena.test`).

---

## Hafta 9 — Gerçek zamanlı iletişim (3 dk)

1. Öğretmen: **Quizlerim** → yayındaki quiz → **▶ Canlı oturum başlat**. Rozette yeşil **"● Canlı"** yazıyor → *"Sayfa sunucuya WebSocket ile bağlandı."*
2. Öğrenci: panelde kodu ve takma adı gir → bekleme salonu. **Öğretmen ekranına bak: isim sayfa yenilenmeden geldi.** → *"`ParticipantsChanged` olayı."*
3. Öğretmen: **Oturumu başlat** → öğrencinin ekranında soru **anında** açılıyor, geri sayım başlıyor. → *"`StateChanged` olayı."*
4. Öğrenci bir şıkka basar → öğretmen ekranında **"1/2 cevapladı"** sayacı artar. İkinci öğrenci de basınca soru kapanır: doğru şık ve "kaç kişi hangi şıkkı seçti" görünür.
5. **Yeniden bağlanma:** Visual Studio'da Shift+F5 → rozet sarı **"Bağlantı koptu, yeniden bağlanıyor…"** → F5 → yeşil **"● Canlı"**.
6. (İsteğe bağlı) Aynı şıkka iki kez basmayı dene → "Bu soruyu zaten cevapladın".

📂 Kod: `Web/Hubs/QuizHub.cs`, `Web/Hubs/SessionNotifier.cs`, `wwwroot/js/site.js` → `connectToSession`, `SessionService.SubmitAnswerAsync` · Notlar: [hafta-09.md](haftalar/hafta-09.md)

## Hafta 10 — Yapay zekâ ile soru üretimi (3 dk)

1. Öğretmen: **+ Yeni Quiz** → "Çarpım Tablosu" → kaydet → **🤖 AI ile soru üret**.
2. Anahtar tanımlı değilse mavi kutuda **"Demo modu"** yazıyor → *"Anahtar kodda değil, ortam değişkeninde. Yokken sahte istemci çalışıyor, bunu açıkça yazıyorum."*
3. Konu, 3. sınıf, Kolay, 5 soru → **Soruları üret** → **"Yapay zekâdan 7 soru geldi · 5 tanesi kontrollerden geçti"**. Sarı kutuda elenenler: *"birden fazla doğru şık işaretlenmiş"*, *"boş şık var"* → *"AI çıktısına körü körüne güvenmiyorum."*
4. İki sorunun işaretini kaldır → **Seçilenleri quize ekle** → "3 soru quize eklendi". Quiz sayfasında sorular görünür, istersen **Düzenle**.
5. İstemi göster: `AiPromptBuilder.cs` (kurallar + örnek JSON).

📂 Kod: `Business/Ai/`, `Business/Validation/AiOutputValidator.cs`, `Web/Controllers/AiController.cs` · Notlar: [hafta-10.md](haftalar/hafta-10.md)

## Hafta 11 — Puan ve lider tablosu (3 dk)

1. Yeni oturum aç, iki öğrenci katılsın, **Oturumu başlat**.
2. Öğrenci 1: **2x Puan** kartına bas → "2x Puan aktif" → **hemen** doğru şıkka bas. Puanı hâlâ **0** görünüyor → *"Soru açıkken puan gizli, yoksa doğru cevap anlaşılır."*
3. Öğrenci 2: biraz bekleyip doğru şıkka bas → soru kapanır → öğretmen ekranında **🏆 Lider tablosu** güncellenir (Öğrenci 1 ≈ 1950, Öğrenci 2 ≈ 850). Öğrenci 1'in ekranında **sıra ve puan sayfa yenilenmeden** değişir.
4. **Sonraki soru** → öğrencide puan dökümü: *"500 doğru cevap + 4xx hız bonusu · 2x kartıyla ikiye katlandı"*.
5. Öğrenci 2: **50:50** → iki yanlış şık silik ve üstü çizili. Sayfayı yenile → aynı şıklar elenmiş.
6. Öğrenci 1: **+10 sn** → geri sayım 30'dan başlıyor.
7. **Oturumu erken bitir** → öğretmen ekranında **kürsü**, öğrencide "1. oldun · Muhteşemsin, kürsüdesin!".

📂 Kod: `Business/Scoring/ScoreCalculator.cs`, `LeaderboardBuilder.cs`, `SessionService.UsePowerCardAsync`, `PowerCardUse.cs` · Notlar: [hafta-11.md](haftalar/hafta-11.md)

---

**Otomatik kanıt:** `scripts\entegrasyon-testi.bat` → "SONUÇ: TÜM KONTROLLER BAŞARILI (80 kontrol)" (Hafta 4–11 birlikte).
