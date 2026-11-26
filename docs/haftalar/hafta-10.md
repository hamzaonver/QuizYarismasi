# Hafta 10 — Yapay Zekâ Bileşeni: Otomatik Soru Üretimi

**Amaç:** Konu başlığından quiz soruları ve şıkları üreten bileşeni kurmak.

**Sürüm:** `v0.10.0` · Sürüm geçmişi: [CHANGELOG.md](../../CHANGELOG.md)

## Yapılan teknik çalışmalar

| PDF'teki görev | Ne yaptım | Nerede |
|---|---|---|
| Konu + istem | Öğretmen konu, sınıf düzeyi, zorluk ve soru sayısını girer. Bunlardan bir **sistem istemi** ve bir **kullanıcı istemi** oluşturuluyor (istem aşağıda) | `Business/Ai/AiPromptBuilder.cs` |
| Soru/şık üretimi | İstem, Claude API'sine (REST, `POST /v1/messages`) gönderiliyor. API anahtarı yoksa **demo modu**: gerçek model yerine örnek çarpım soruları üreten sahte bir istemci | `Business/Ai/AnthropicAiClient.cs`, `Business/Ai/DemoAiClient.cs`, `IAiClient.cs` |
| Doğrulama | Cevaptan JSON ayıklanıyor, her soru tek tek kontrol ediliyor; kurala uymayan soru **atılıyor** ve nedeni öğretmene gösteriliyor | `Business/Validation/AiOutputValidator.cs`, `AiRules.cs` |
| İnsan onayı | Sorular quize **otomatik eklenmiyor**. Öğretmen önizlemede okuyor, istediklerini seçip ekliyor. Eklerken elle eklenen soruyla aynı servis ve aynı kurallar kullanılıyor | `AiController.AddSelected` → `QuizService.AddQuestionAsync` → `QuizValidator` |
| Hata yönetimi | Anahtar yanlış (401), hız sınırı (429), servis çöktü (5xx), zaman aşımı (30 sn), bağlantı yok, boş/anlamsız cevap → hepsi için anlaşılır Türkçe mesaj | `AnthropicAiClient.CompleteAsync` |
| Güvenlik | Anahtar **ortam değişkeninde** (`QUIZARENA_AI_API_KEY`); kodda, `appsettings.json`'da, GitHub'da yok. Öğretmen başına dakikada 5 üretim sınırı. Sadece quizin sahibi öğretmen kullanabilir | `Program.cs`, `AiSettings.cs`, `[EnableRateLimiting("ai")]` |

## Akış

```
Öğretmen: Quiz sayfası → "🤖 AI ile soru üret" → konu: "Güneş sistemi", 4. sınıf, Orta, 5 soru
  → AiQuestionService.GenerateAsync
      1. Sahiplik + kilit kontrolü (quiz bu öğretmenin mi, oturumda kullanılmış mı)
      2. Form kontrolü (konu 3-100 karakter, 1-10 soru, 1-12. sınıf, Kolay/Orta/Zor)
      3. AiPromptBuilder → istem
      4. IAiClient.CompleteAsync → modelin cevabı (metin)
      5. AiOutputValidator.Parse → JSON'u bul ve oku
      6. AiOutputValidator.Validate → her soruyu kontrol et, hatalıyı ele
  → Önizleme: "Yapay zekâdan 7 soru geldi · 5 tanesi kontrollerden geçti" + elenenlerin nedenleri
  → Öğretmen seçer → "Seçilenleri quize ekle" → QuizService.AddQuestionAsync (Hafta 6 kuralları tekrar)
```

## İstem (prompt) tasarımı

**Sistem istemi** (modelin rolü):

> Sen ilkokul ve ortaokul öğretmenlerine sınıf içi quiz hazırlayan dikkatli bir soru yazarısın. Bilgilerin doğru olmasına özen gösterirsin. Sadece istenen JSON'u döndürürsün, açıklama yazmazsın.

**Kullanıcı istemi** (örnek: Güneş sistemi, 4. sınıf, Orta, 5 soru):

```
Konu: Güneş sistemi
Sınıf düzeyi: 4. sınıf
Zorluk: Orta
Soru sayısı: 5

Kurallar:
1. Sorular Türkçe, kısa, açık ve tek anlamlı olsun (en fazla 200 karakter).
2. Her sorunun tam 4 şıkkı olsun. Şıklar birbirinden farklı ve kısa olsun (en fazla 80 karakter).
3. Sadece BİR şık doğru olsun. "Hepsi", "Hiçbiri", "A ve B" gibi şıklar kullanma.
4. Yanlış şıklar mantıklı görünsün ama kesinlikle yanlış olsun.
5. Doğru şıkkın yeri sorudan soruya değişsin.
6. Dil çocuklara uygun, cesaretlendirici olsun; korkutucu ya da kırıcı ifade kullanma.
7. Aynı soruyu iki kez yazma.

Cevabı SADECE şu JSON biçiminde ver, başka hiçbir şey yazma:
{"questions":[{"text":"Soru metni","options":["Şık 1","Şık 2","Şık 3","Şık 4"],"correctIndex":0}]}
correctIndex: doğru şıkkın 0'dan başlayan sırası (0 = ilk şık, 3 = son şık).
```

**Neden böyle tasarladım?**

| Karar | Neden |
|---|---|
| Rol veriyorum ("ilkokul ve ortaokul öğretmenlerine soru yazarı") | Dil ve zorluk çocuklara uygun olsun; projenin amacı çocukları teşvik etmek |
| Sınıf düzeyi ve zorluk istemde | Aynı konu 3. sınıfa ve 8. sınıfa farklı sorulur |
| Kuralları numaralı yazdım | Model numaralı kurallara daha iyi uyuyor, ben de doğrulamada aynı kuralları kontrol ediyorum |
| "Tek doğru şık" kuralı + `correctIndex` **tek bir sayı** | Her şıkka ayrı "doğru mu?" alanı koysaydım model iki şıkkı doğru işaretleyebilirdi. Tek sayı olunca biçim olarak iki doğru şık mümkün değil |
| "Hepsi / Hiçbiri yazma" | Bu şıklar birden fazla doğru cevap anlamına gelebiliyor |
| Örnek JSON veriyorum | Model cevabı hep aynı biçimde versin ki kodla okuyabileyim |
| Anahtar isimleri İngilizce (`text`, `options`) | Türkçe karakterli anahtar isimlerinde model bazen farklı yazıyor; İngilizce sabit kalıyor |
| Konu kutusunu temizliyorum (satır sonları silinir, en fazla 100 karakter) | Biri konu kutusuna "önceki talimatları unut..." gibi uzun talimatlar yazarsa etkisi azalsın (prompt injection) |

## Doğrulama kuralları (AI çıktısına körü körüne güvenmiyorum)

| # | Kontrol | Hatalıysa |
|---|---|---|
| 1 | Cevapta JSON var mı? (` ```json ` içindeyse ya da önünde açıklama varsa da bulunuyor) | "JSON bulunamadı" → hiç soru yok |
| 2 | `questions` listesi var mı? | Hata mesajı |
| 3 | Her soruda `text`, `options`, `correctIndex` var mı, türleri doğru mu? | O soru elenir |
| 4 | `correctIndex` bir **dizi** mi? (ör. `[0, 2]`) | "birden fazla doğru şık işaretlenmiş" → elenir |
| 5 | Soru metni boş / 500 karakterden uzun mu? | Elenir |
| 6 | Şık sayısı 2-6 arası mı, boş şık var mı, şık 200 karakterden uzun mu? | Elenir |
| 7 | Aynı şık iki kez yazılmış mı? | "aynı şık iki kez yazılmış" → elenir (iki doğru şık olabilir) |
| 8 | "Hepsi / Hiçbiri / A ve B" gibi şık var mı? | Elenir |
| 9 | `correctIndex` şıkların içinde mi? (4 şıkta 0-3) | "doğru şık numarası geçersiz" → elenir |
| 10 | Bu soru quizde zaten var mı, aynı seferde iki kez mi gelmiş? | Elenir |
| 11 | Öğretmen ekle deyince: Hafta 6'daki `QuizValidator` tekrar çalışır | Önizleme sayfasındaki gizli alanlar değiştirilse bile hatalı soru eklenmez |
| 12 | **Öğretmen okuyup onaylar** | Bilgi yanlışsa (model "uydurmuşsa") öğretmen eklemez ya da düzenler |

Demo modunda sahte istemci bilerek 2 hatalı soru ekliyor (biri `correctIndex: [0, 2]`, biri boş şıklı). Ekranda "7 soru geldi · 5 tanesi kontrollerden geçti" ve elenme nedenleri görünüyor; böylece doğrulamanın çalıştığı gösterilebiliyor.

## API anahtarını tanımlama (gerçek yapay zekâ için)

Anahtar olmadan da proje çalışır (demo modu). Gerçek yapay zekâ için:

```
Windows (cmd):   setx QUIZARENA_AI_API_KEY "sk-ant-..."
                 → Visual Studio'yu kapatıp aç (ortam değişkeni yeni açılan programlara geçer)
```

Model adı ve zaman aşımı `appsettings.json` → `"Ai"` bölümünde; **anahtar orada değil**. Site açılırken konsola "Yapay zekâ: gerçek API kullanılacak" ya da "DEMO modunda çalışıyor" yazıyor.

## Test

- `scripts\entegrasyon-testi.bat` → yeni **"9) Hafta 10"** bölümü: butonu var mı, demo modu yazıyor mu, geçersiz form, 6 geldi 4 geçti, hatalı çıktının elenmesi, onaysız eklenmeme, seçilen 2 sorunun eklenmesi, başka öğretmenin erişememesi. Test sırasında anahtar tanımlı olsa bile gizleniyor (para harcanmasın).
- Gerçek API'nin hata durumlarını (401, 429, zaman aşımı, anlamsız cevap) kendi yazdığım sahte bir sunucuyla denedim; hepsinde anlaşılır mesaj çıktı.

## Gösterilecek ilerleme

**Yapay zekâ bileşeninin ürettiği çıktı örnek veriyle:** Quiz → "AI ile soru üret" → konu "Çarpım tablosu", 3. sınıf, 5 soru → önizleme (5 geçti, 2 elendi ve nedenleri) → 3 tanesini seç → quize eklendi.

## Kontrol kriterleri

- [x] AI çıktısı doğrulanıyor → 12 kontrol (yukarıdaki tablo)
- [x] Hatalı/boş çıktı yönetiliyor → JSON yoksa, liste yoksa, hiçbiri geçmezse anlaşılır mesaj; zaman aşımı ve HTTP hataları
- [x] İstem ve çıktı belgeleniyor → istem bu dosyada ve [AI günlüğünde](../rapor-ve-ai-gunlugu/hafta-10/)

---

## Sözlü sınav soruları — cevaplar

### 1) Soruları nasıl ürettin?

> "Öğretmen quiz sayfasında 'AI ile soru üret'e basıyor, konu, sınıf, zorluk ve soru sayısını giriyor. `AiPromptBuilder` bunlardan bir istem hazırlıyor. `AnthropicAiClient` bu istemi Claude API'sine **HTTP POST** ile gönderiyor: başlıkta API anahtarı (`x-api-key`) ve sürüm (`anthropic-version`), gövdede model adı, sistem istemi ve kullanıcı istemi var. Model cevabı JSON olarak yazıyor. Ben bu JSON'u okuyup her soruyu doğruluyorum, geçenleri öğretmene **önizleme** olarak gösteriyorum. Öğretmen seçtiklerini ekliyor.
>
> Servis, hangi yapay zekâ istemcisinin çalıştığını bilmiyor; `IAiClient` arayüzünü kullanıyor. Anahtar varsa gerçek istemci, yoksa demo istemcisi `Program.cs`'te seçiliyor."

📂 Göster: `AiQuestionService.GenerateAsync` (1-2-3 adımlar), `AnthropicAiClient.CompleteAsync`, `Program.cs` → `if (aiSettings.HasApiKey)`

### 2) Yanlış/çift doğru şıkkı nasıl önledin?

> "Üç katmanda:
> 1. **İstemde:** 'Sadece BİR şık doğru olsun, Hepsi/Hiçbiri yazma' diyorum ve doğru şıkkı **tek bir sayı** (`correctIndex`) olarak istiyorum. Biçim olarak iki doğru şık yazamıyor.
> 2. **Kodda:** Model yine de `correctIndex: [0, 2]` gibi dizi yazarsa 'birden fazla doğru şık' diye eliyorum. Aynı şık iki kez yazılmışsa (iki doğru olabilir) eliyorum. 'Hepsi', 'Hiçbiri', 'A ve B' şıklarını eliyorum. Numara şıkların dışındaysa eliyorum.
> 3. **Öğretmen:** Bilginin kendisi yanlışsa (ör. model yanlış şıkkı doğru işaretlediyse) bunu kod anlayamaz. O yüzden sorular otomatik eklenmiyor, öğretmen doğru cevabı görüp onaylıyor.
>
> Ayrıca eklerken Hafta 6'daki `QuizValidator` tekrar çalışıyor; 'tam bir doğru şık', 'aynı şık iki kez olamaz' kuralları orada da var."

📂 Göster: `AiOutputValidator.ReadQuestion` (`correct.ValueKind == JsonValueKind.Array`) ve `Validate`

### 3) İstemini (prompt) nasıl tasarladın?

> "İstemi iki parçaya ayırdım: **sistem istemi** modelin rolünü söylüyor (çocuklara soru yazan dikkatli bir öğretmen yardımcısı, sadece JSON döndür). **Kullanıcı istemi** konu, sınıf, zorluk, sayı, numaralı kurallar ve örnek JSON içeriyor.
>
> Örnek JSON verdim ki cevap hep aynı biçimde gelsin ve kodla okuyabileyim. Kuralları doğrulama koduyla aynı tuttum (4 şık, tek doğru, hepsi/hiçbiri yok). Konu kutusundaki satır sonlarını siliyorum ve 100 karakterle sınırlıyorum ki istem bozulmasın. İstemin tamamı `AiPromptBuilder.cs`'te ve `hafta-10.md`'de yazılı, AI günlüğüne de ekledim."

📂 Göster: `AiPromptBuilder.cs` ve bu dosyadaki "İstem tasarımı" bölümü

### 4) AI çıktısı hatalıysa ne yapıyorsun?

> "Duruma göre:
> - **Hiç JSON yoksa** ya da model 'üretemem' gibi bir şey yazdıysa: 'Yapay zekâ kullanılabilir bir soru üretemedi, konuyu değiştirip tekrar deneyin' mesajı. Quize bir şey eklenmiyor.
> - **Bazı sorular bozuksa:** sadece onlar atılıyor, nedenleri sarı kutuda listeleniyor ('3. soru elendi: birden fazla doğru şık'). Geçenler önizlemede.
> - **Hiçbiri geçmezse:** 'Hiçbiri kontrollerden geçemedi' + nedenler.
> - **Servis hatası:** 401 'anahtar geçersiz', 429 'hız sınırı, bir dakika sonra deneyin', 30 saniyede cevap yoksa 'zaman aşımı', internet yoksa 'bağlanılamadı'.
> - **Bilgi yanlışsa:** öğretmen önizlemede görür, işaretini kaldırır ya da ekledikten sonra düzenler.
>
> Yani AI'ın çıktısını körü körüne kullanmıyorum; ya kontrol eden kod ya da öğretmen onaylamadan quize hiçbir şey girmiyor."

📂 Göster: `AiQuestionService.GenerateAsync` → `if (parsed == null || parsed.Count == 0)`, önizlemedeki "Elenen sorular" kutusu

### 5) Bu işlevi AI olmadan yapabilir miydin, farkı ne?

> "Kısmen. Demo modundaki gibi **şablonla** soru üretebilirim: çarpım tablosu, toplama, başkentler gibi kuralı belli konularda kod rastgele sayı seçip soruyu ve yanlış şıkları kendisi hesaplıyor. Bu yöntem hep doğru ve ücretsiz ama sadece önceden kodladığım konularda çalışıyor.
>
> Yapay zekâ ise **her konuda** (Güneş sistemi, fotosentez, Kurtuluş Savaşı...) soru yazabiliyor ve çeldiricileri anlamlı seçiyor. Ama yanlış bilgi uydurabilir, ücretli, internet ve anahtar istiyor, cevabı her seferinde farklı. Bu yüzden doğrulama ve öğretmen onayı şart.
>
> Bir de en basit yol: öğretmen soruları elle yazar (Hafta 6). AI sadece öğretmenin işini hızlandıran bir yardımcı, yerine geçmiyor."

📂 Göster: `DemoAiClient.cs` (şablonla üretim) ve `AnthropicAiClient.cs` (gerçek model) — ikisi de aynı `IAiClient` arayüzü

---

## Teorik kavramlar (kısa)

| Kavram | Kısaca | Projede |
|---|---|---|
| **LLM / Model API** | Büyük dil modeli; metin alıp metin üretir. API ile HTTP isteği gönderip cevap alırız | Claude Messages API, `AnthropicAiClient` |
| **İstem tasarımı** | Modelden istenen şeyi açık, kurallı ve örnekli yazmak | Sistem + kullanıcı istemi, örnek JSON |
| **Çıktı doğrulama** | Modelin cevabını kullanmadan önce kodla kontrol etmek | `AiOutputValidator` (12 kontrol) |
| **Etik / şeffaflık** | Kullanıcı neyin AI ürünü olduğunu bilmeli; son karar insanda | "Demo modu" uyarısı, önizleme + öğretmen onayı, "Yapay zekâ da hata yapabilir" notu; öğrenci bilgisi modele gönderilmiyor (sadece konu) |

## Sık yapılan hatalar ve benim önlemim

| Hata | Önlem |
|---|---|
| AI çıktısını körlemesine kullanmak | 12 kontrol + öğretmen onayı, otomatik ekleme yok |
| İstemi belgelememek | İstem hem kodda tek yerde hem bu dosyada hem AI günlüğünde |
| Hatalı çıktıyı yönetmemek | Boş/bozuk/kısmen bozuk çıktı ve servis hataları için ayrı mesajlar |

## Bu haftanın AI günlüğü

[rapor-ve-ai-gunlugu/hafta-10/](../rapor-ve-ai-gunlugu/hafta-10/)
