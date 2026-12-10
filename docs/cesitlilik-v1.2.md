# v1.2 — Çeşitlilik: Rozetler, Bilgi Kartı, Takma Ad Önerici, Yazılı Cevap, Takım Modu, Resimli Soru

**Sürüm:** `v1.2.0` · Önceki adım: [Kahoot analizi (v1.1)](kahoot-analizi.md) · Sürüm geçmişi: [CHANGELOG.md](../CHANGELOG.md)

v1.1'de Kahoot'tan Doğru/Yanlış, Anket ve 🔥 seriyi almıştım. Bu sürümde amaç yine **çeşitlilik** ve **teşvik**: her öğrenci bir şey kazansın, dersin akışı değişsin, okuma bilmeyen küçükler de oynayabilsin.

## Ne eklendi?

| | Ne yapıyor | Neden | Büyüklük |
|---|---|---|---|
| 🏅 **Rozetler** | Oturum sonunda 7 rozet: 🎯 Tam İsabet, ⚡ Hızlı Parmak, 🔥 Seri Ustası, 💪 Hiç Pes Etmedi, 🌱 Yükselen Yıldız, 🗳️ Fikir Sahibi, 🤝 Takım Ruhu | Kürsüye çıkamayan öğrenci de ödül alsın. Rozetler farklı becerileri (hız, istikrar, gelişim, katılım) ödüllendiriyor | Küçük |
| 📖 **Bilgi kartı** | Soru değil; sorular arasında kısa bilgi ya da ipucu ekranı (Kahoot'taki "Slide") | Öğretmen yarışmayı küçük bir derse çevirebilsin | Küçük |
| 🎲 **Takma ad önerici** | Katılım formunda "🎲 Öner": *Cesur Yunus*, *Mavi Koala*… | Hızlı katılım, uygunsuz takma ad sorunu azalır | Küçük |
| ✍️ **Yazılı cevap** | Öğrenci şık seçmez, cevabı yazar. Öğretmen birden çok kabul edilen cevap girebilir (*Ankara*, *Ankara şehri*) | Şıklardan tahmin etme şansı kalkar, gerçekten hatırlamayı ölçer | Orta |
| 👥 **Takım modu** | Bekleme salonunda 2, 3 ya da 4 takım (🔴 🔵 🟢 🟠). Takım puanı = üyelerin **ortalaması** | İşbirliği; kalabalık takım avantajlı olmasın diye toplam değil ortalama | Orta |
| 🖼️ **Resimli soru** | Her soruya resim eklenebilir (PNG/JPG/GIF/WEBP, en fazla 2 MB) | Okuma bilmeyen küçükler ve "bu hangi hayvan?" tarzı sorular | Orta |

## Önemli kararlar

- **Rozetler puan vermiyor ve veritabanında tutulmuyor.** Oturum sonunda cevaplardan hesaplanıyor (`BadgeCalculator`). "En" rozetleri (en hızlı, en uzun seri) en az 2 öğrenci varsa veriliyor, eşitlikte hepsi alıyor. "Hiç Pes Etmedi" gibi rozetleri sınıfın çoğu alabiliyor; amaç da bu.
- **Yazılı cevapta doğru cevap öğrenciye asla gitmiyor.** Kabul edilen cevaplar veritabanında "şık" olarak duruyor ama öğrenciye giden veride şık listesi **boş**. Karşılaştırma sunucuda yapılıyor: Türkçe küçük harf, baştaki/sondaki boşluk ve noktalama önemsiz. `"  ANKARA! "` doğru sayılıyor (Hafta 13'teki Türkçe "İ" düzeltmesi burada işe yaradı). Yarım cevap (`"Ankar"`) kabul edilmiyor. Yazılı cevapta 50:50 kartı kullanılamıyor.
- **Bilgi kartı hiçbir hesaba girmiyor.** Puan, seri, rapor ve özet sadece puanlı soruları sayıyor.
- **Takımlar sistem tarafından dengeli dağıtılıyor.** Dağıtım katılım sırasına göre (1, 2, 1, 2…); sonradan gelen en az kişili takıma giriyor. Takım sayısı sadece oturum başlamadan değişebiliyor.
- **Resim güvenliği.**
  - Dosyanın türü adından değil **ilk baytlarından** (imza) bulunuyor; adı `.png` olan bir metin dosyası reddediliyor.
  - SVG kabul edilmiyor, çünkü içine JavaScript yazılabilir.
  - Dosya rastgele bir adla `wwwroot/uploads/sorular/` altına kaydediliyor. Formdan başka bir adres gönderilse (`/../../appsettings.json`) "Geçersiz resim" hatası çıkıyor.
  - Yüklenen resimler depoya girmiyor (`.gitignore`).

## Teknik olarak ne değişti?

| Katman | Değişiklik |
|---|---|
| Entities | `QuestionType` += `InfoCard (3)`, `TypeAnswer (4)`; `Question.ImagePath`; `ParticipantAnswer.AnswerText`; `QuizSession.TeamCount`; `Participant.TeamNo` |
| Data | Migration `V12_Cesitlilik`, CHECK kuralları: tür `IN (0..4)`, takım sayısı `0` ya da `2–4`, takım no `1–4`. Eski veriler aynen kalıyor |
| Business | `QuestionTypeRules` (yazılı cevap eşleştirme), `ImageRules`, `NicknameGenerator`, `TeamRules`, `BadgeCalculator`; `SessionService.SubmitTextAnswerAsync`, `SetTeamCountAsync`; rapor takım ve rozetleri içeriyor |
| Web | `POST /Student/AnswerText/{id}`, `GET /Student/SuggestNickname`, `POST /Session/SetTeams/{id}`; soru formunda resim yükleme (`multipart/form-data`); yeni ekran bölümleri |
| Örnek veri | "Karışık Etkinlikler 2: Şekiller ve Şehirler" (bilgi kartı, resimli soru, yazılı cevap) ve örnek resim `wwwroot/img/ornek/sekiller.png` |

## Test

| Test | Sonuç |
|---|---|
| Birim + entegrasyon (xUnit) | **161 test** (124 birim + 37 entegrasyon); v1.2 için +43 |
| Uçtan uca | Yeni **"15) v1.2"** bölümü 25 kontrol; toplam **144 kontrol**. Sahte PNG, uydurma resim adresi, sayfada doğru cevap olmaması, takım dağıtımı ve rozetler deneniyor |

## Ekran görüntüleri

| | |
|---|---|
| ![Yazılı cevap formu ve resim yükleme](ekran-goruntuleri/18-yazili-cevap-formu.png) | ![Takım modu - bekleme salonu](ekran-goruntuleri/21-takim-modu-bekleme.png) |
| ![Yazılı cevap - öğretmen](ekran-goruntuleri/24-yazili-cevap-ogretmen.png) | ![Rozetler - öğretmen](ekran-goruntuleri/26-rozetler-ogretmen.png) |
| <img src="ekran-goruntuleri/20-takma-ad-onerici-mobil.png" width="200"> <img src="ekran-goruntuleri/22-bilgi-karti-mobil.png" width="200"> | <img src="ekran-goruntuleri/23-resimli-soru-mobil.png" width="200"> <img src="ekran-goruntuleri/27-rozetler-mobil.png" width="200"> |

## Olası sorular — kısa cevaplar

**Yazılı cevapta doğru cevap nasıl gizli kalıyor?**
> "Kabul edilen cevaplar veritabanında şık olarak duruyor ama öğrenciye giden `LiveQuestionDto`'da şık listesi boş. Öğrenci metni gönderiyor, sunucu karşılaştırıyor. Entegrasyon testi sayfa kaynağında 'Ankara' olmadığını kontrol ediyor."

**Takım puanını neden ortalama yaptın?**
> "Toplam olsaydı 5 kişilik takım 3 kişilik takımı sırf kalabalık diye geçerdi. Ortalama, takım büyüklüğünden bağımsız."

**Resim yüklemede hangi güvenlik önlemlerini aldın?**
> "Dosyanın ilk baytlarına bakıyorum (PNG, JPG, GIF, WEBP imzası), adına güvenmiyorum. SVG'yi kabul etmiyorum çünkü içine script yazılabilir. 2 MB sınırı var. Dosyaya rastgele ad veriyorum ki `../` ile başka klasöre yazılamasın. Formdan gelen resim adresini de bir desenle kontrol ediyorum."

**Rozetler neden puan vermiyor?**
> "Serideki gibi: puan verirse güçlü öğrenci daha da öne geçer. Rozetlerin amacı sıralamayı değiştirmek değil, herkese bir başarı hissi vermek."
