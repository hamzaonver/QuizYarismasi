# Haftalık İlerleme Raporu — Hafta 10

> Şablon 9 · Yazdırılabilir sürüm: `Hafta-10-Ilerleme-Raporu.docx`

| Öğrenci | Numara | Proje | Tarih |
|---|---|---|---|
| Hamza Önver | 251161043 | P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena) | 26.11.2026 |

**Hafta No:** 10 · Yapay Zekâ Bileşeni: Otomatik Soru Üretimi

## Bu hafta tamamlanan işler

- Quiz sayfasına '🤖 AI ile soru üret' eklendi: konu, sınıf düzeyi, zorluk ve soru sayısı girilip Claude API'sine (REST) istem gönderiliyor.
- İstem tasarımı tek yerde (AiPromptBuilder): sistem istemi + numaralı kurallar + örnek JSON; konu metni temizleniyor (prompt injection'a karşı).
- Çıktı doğrulama (AiOutputValidator): JSON ayıklama, eksik alan, çift doğru şık, aynı şık, boş şık, 'hepsi/hiçbiri', geçersiz numara, tekrar eden soru.
- Öğretmen onayı: sorular önizlemede seçilip ekleniyor; eklerken Hafta 6 kuralları (QuizValidator) tekrar çalışıyor.
- Hata yönetimi: 401, 429, 5xx, 30 sn zaman aşımı, bağlantı yok, boş/anlamsız cevap için anlaşılır mesajlar.
- API anahtarı sadece QUIZARENA_AI_API_KEY ortam değişkeninde; yoksa demo modu (açıkça yazıyor). Dakikada 5 üretim sınırı.
- Entegrasyon testine Hafta 10 bölümü; istem ve çıktı hafta-10.md ve bu günlükte belgelendi.

## Karşılaşılan sorunlar

- Model bazen JSON'u ```json ... ``` içine koyuyor ya da önüne açıklama yazıyor.
- Model iki şıkkı doğru işaretleyebiliyor, aynı şıkkı iki kez yazabiliyor ya da 'Hepsi' gibi belirsiz şık koyabiliyor.
- Anahtar olmadan bileşen gösterilemiyordu; test sırasında gerçek API'yi çağırmak ücretli.
- Önizlemede işaretini kaldırdığım sorular da ekleniyordu.

## Uygulanan çözümler

- Cevaptaki ilk '{' ile son '}' arası alınıp JsonDocument ile ayrıştırılıyor.
- Doğru şık tek bir sayı (correctIndex) olarak isteniyor; dizi gelirse, aynı şık varsa ya da 'hepsi/hiçbiri' varsa soru eleniyor ve nedeni gösteriliyor.
- IAiClient arayüzü: anahtar yoksa DemoAiClient (şablonla çarpım soruları + bilerek 2 hatalı soru). Test anahtarı geçici olarak gizliyor.
- Checkbox modelinde varsayılan değer true idi; false yapıldı (işaretsiz kutu formda gönderilmiyor).

## Yapay zekâ kullanımı özeti (günlüğe atıf)

Yapay zekâ bu hafta bileşenin kendisi (soru üretimi). Ayrıca istem tasarımını tartışmak, API isteğini/yanıtını incelemek ve doğrulama kodunu yazmak için kullandım. İstemin tamamı aşağıda ve hafta-10.md'de (günlük 1-6). → [ai-kullanim-gunlugu.md](ai-kullanim-gunlugu.md)

## Sonraki hafta planı

Hafta 11: Puan (süre bonusu), canlı lider tablosu ve güç kartları.

## Ekler

- Commit: https://github.com/hamzaonver/quizyarismasi/commits/main ("Hafta 10: Yapay zekâ ile otomatik soru üretimi ...")
- İstem: src/QuizArena.Business/Ai/AiPromptBuilder.cs · docs/haftalar/hafta-10.md
- Örnek çıktı: demo modunda 7 soru geldi, 5'i geçti; 2'si (çift doğru şık, boş şık) gerekçesiyle elendi
