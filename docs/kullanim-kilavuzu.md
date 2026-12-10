# Kullanım Kılavuzu — QuizArena

Öğretmen ve öğrenci için adım adım kullanım. Kurulum için [README](../README.md).

## Öğretmen

### 1. Hesap
**Kayıt ol** → rol: *Öğretmen* → okulun verdiği **davet kodunu** gir. (Demo: `ogretmen@quizarena.test` / `Ogretmen123!`)

### 2. Quiz hazırla
1. **Yeni Quiz** → başlık, açıklama, varsayılan süre (5–300 sn) → Kaydet.
2. Soru ekle: **+ Soru ekle** → soru metni, süre, puan, 2–6 şık, **bir** doğru şık.
   - Ya da **🤖 AI ile soru üret** → konu, sınıf, zorluk, soru sayısı → **Soruları üret** → önizlemeyi oku, istemediklerinin işaretini kaldır → **Seçilenleri quize ekle**.
   - **v1.1 — Soru türleri:** formun üstünden türü seç ya da quiz sayfasındaki kısayolları kullan:
     - **⚖️ Doğru / Yanlış**: Bir cümle yaz; cümle doğruysa "Doğru"yu, yanlışsa "Yanlış"ı işaretle. Şıklar hazır gelir.
     - **📊 Anket**: Doğru cevap ve puan yok. Sınıfın fikrini sor ("En sevdiğin hayvan?") ya da yarışmaya mola ver. Sonuç raporda ayrı bölümde, başarıya katılmaz.
     - **✍️ Yazılı cevap (v1.2)**: Öğrenci cevabı yazar. Kutulara kabul edilen cevapları yaz ("Ankara", "Ankara şehri"). Büyük/küçük harf, baştaki/sondaki boşluk ve noktalama önemli değil.
     - **📖 Bilgi kartı (v1.2)**: Soru değil; sorular arasında kısa bir bilgi ya da ipucu ekranı. Cevap ve puan yok.
   - **🖼️ Resim (v1.2)**: Her soruya PNG, JPG, GIF ya da WEBP resim ekleyebilirsin (en fazla 2 MB). Okuma bilmeyen küçükler için çok işe yarar.

   ![Soru türü seçimi](ekran-goruntuleri/11-soru-turu-dogru-yanlis.png)
3. Soruların sırasını ↑ ↓ ile değiştir, gerekirse düzenle.
4. **Yayınla**. (Yayında olmayan quizle oturum açılmaz.)

![Quiz detayı](ekran-goruntuleri/02-quiz-detay.png)

### 3. Canlı oturum
1. Quiz sayfasında **▶ Canlı oturum başlat** → ekranda 6 haneli **katılım kodu** çıkar. Ekranı projeksiyona yansıt.
2. Öğrenciler katıldıkça isimleri ekranda belirir.
3. **Oturumu başlat** → herkesin ekranında ilk soru açılır, geri sayım başlar.
4. "3/20 cevapladı" sayacını izle. Süre bitince ya da herkes cevaplayınca soru **kapanır**: doğru şık ve hangi şıkkı kaç kişinin seçtiği görünür, lider tablosu güncellenir.
5. **Sonraki soru →** … son soruda **Son soru · Oturumu bitir**. (İstersen **Oturumu erken bitir**.)
6. Kürsüde ilk 3 görünür → **📊 Sonuç raporunu aç**.

![Öğretmen canlı ekranı](ekran-goruntuleri/06-ogretmen-canli-ekran.png)

> Rozet **● Canlı** (yeşil) ise ekran anlık güncellenir. **Yeniden bağlanıyor** (sarı) çıkarsa bekle; **Yedek mod** çıkarsa site yine çalışır, sadece 3 sn gecikmeli.

### 3b. Takım modu (v1.2)
Bekleme salonunda **👥 Takım modu** satırından **2, 3 ya da 4 takım** seç (oturum başlamadan). Öğrenciler katılım sırasına göre 🔴 Kırmızı, 🔵 Mavi, 🟢 Yeşil, 🟠 Turuncu takımlara dengeli dağıtılır. Takım puanı üyelerin **ortalamasıdır**, kalabalık takım avantajlı olmaz. Oturum bitince öğretmen ekranında **🏅 Rozetler** listesi çıkar.

![Takım modu](ekran-goruntuleri/21-takim-modu-bekleme.png)

### 4. Sonuç raporu
**Oturumlarım** → biten oturumun yanında **📊 Rapor**:
- Özet kutucukları: sınıf başarısı, ortalama puan, cevaplanma, en zor soru
- **Kısa yorum**: hangi konu tekrar edilmeli, kimin desteğe ihtiyacı var
- Grafikler: soru başına doğru/yanlış/boş, başarı dağılımı
- Soru tablosu: soruya tıkla → şıkların dağılımı; "En çok seçilen yanlış" sınıfın neyi karıştırdığını gösterir
- **⬇ CSV** (Excel), **🖨 Yazdır / PDF**

![Sonuç raporu](ekran-goruntuleri/09-sonuc-raporu.png)

## Öğrenci

1. **Kayıt ol** (rol: Öğrenci) ya da giriş yap. (Demo: `ogrenci1@quizarena.test` / `Ogrenci123!`)
2. **Panelim** → öğretmenin tahtadaki **katılım kodunu** ve bir **takma ad** yaz → **Katıl**.
3. Bekleme salonunda öğretmenin başlatmasını bekle.
4. Soru gelince doğru şıkka **dokun** (bilgisayarda **1–4** ya da **A–D** tuşları da çalışır). Ne kadar hızlı, o kadar çok puan!
5. **Güç kartları** (her biri oturumda bir kez, cevaptan **önce**):
   - **2x Puan**: bilirsen puanın ikiye katlanır
   - **50:50**: iki yanlış şık silinir
   - **+10 sn**: o soruda 10 saniye fazladan süre
6. Sonraki soruda önceki sorunun sonucunu görürsün ("🎉 Bildin! +875 puan · 500 doğru cevap + 375 hız bonusu"). Yanlışsa üzülme, doğru cevap da yazar.
7. **🔥 Cevap serisi (v1.1):** Üst üste 2 ya da daha fazla soru bilirsen ekranında "🔥 3 soru üst üste doğru!" yazar, lider tablosunda adının yanında 🔥 görünür. Seri ek puan vermez, sadece gurur verir 😊. Anket soruları seriyi bozmaz.
8. **📊 Anket sorusu** gelirse doğru ya da yanlış yok: fikrini seç, puan değişmez, güç kartı kullanılmaz.
9. **✍️ Yazılı cevap** sorusunda cevabını kutuya yaz ve **Gönder**'e bas. **📖 Bilgi kartı** gelirse sadece oku.
10. Oturum bitince sıranı, kaç soruyu bildiğini, en uzun serini ve **🏅 rozetlerini** görürsün. Rozetler farklı şeyleri ödüllendirir: hız, hiç pes etmemek, gelişmek…
11. Takma ad bulamazsan katılım formundaki **🎲 Öner** butonuna bas.

<img src="ekran-goruntuleri/05-ogrenci-soru-mobil.png" width="260" alt="Öğrenci soru ekranı"> <img src="ekran-goruntuleri/07-guc-karti-mobil.png" width="260" alt="50:50 kartı">
<img src="ekran-goruntuleri/13-seri-mobil.png" width="260" alt="Doğru/Yanlış sorusu ve cevap serisi"> <img src="ekran-goruntuleri/14-anket-mobil.png" width="260" alt="Anket sorusu">
<img src="ekran-goruntuleri/23-resimli-soru-mobil.png" width="260" alt="Resimli soru"> <img src="ekran-goruntuleri/27-rozetler-mobil.png" width="260" alt="Rozetler">

## Puan nasıl hesaplanır?

Doğru cevap sorunun puanının **yarısını** garanti eder, diğer yarısı **hız bonusu**dur. 1000 puanlık 20 saniyelik soruyu 5. saniyede bilen 875 alır. Yanlış ya da boş: 0 (eksi puan yok). Anket soruları puansızdır. Cevap serisi (🔥) puanı değiştirmez.

## Sık sorulanlar

| Soru | Cevap |
|---|---|
| Kod kabul edilmiyor | Büyük/küçük harf fark etmez; oturum başladıysa ya da bittiyse katılınamaz |
| "Bu takma ad alındı" | Başka bir ad seç (aynı oturumda iki kişi aynı adı kullanamaz) |
| Sayfa donmuş gibi | Sağ üstteki rozete bak; sayfayı yenilemek her zaman güvenli, cevabın kaybolmaz |
| "Biraz yavaş!" sayfası | Çok hızlı tıklandı; birkaç saniye bekleyip tekrar dene |
| AI sayfasında "Demo modu" yazıyor | Yapay zekâ anahtarı tanımlı değil; örnek sorular üretilir (README → AI anahtarı) |
