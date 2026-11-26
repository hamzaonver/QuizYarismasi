# Yapay Zekâ Kullanım Günlüğü — Hafta 10

> Şablon 8 · Yazdırılabilir sürüm: `Hafta-10-AI-Kullanim-Gunlugu.docx`

**Öğrenci:** Hamza Önver · **Numara:** 251161043 · **Proje:** P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena)

| No | Tarih | Araç | Amaç/Görev | İstem (özet) | Öğrencinin Değişikliği/Doğrulaması | Açıklar mı? (E/H) |
|---|---|---|---|---|---|---|
| 1 | 26.11.2026 | Claude | İstem tasarımı | Konu, sınıf, zorluk ve sayıdan çocuklara uygun, tek doğru şıklı soru isteyen bir istem tasarla; çıktı JSON olsun. | İstemi kendim okuyup kuralları doğrulama koduyla aynı yaptım (4 şık, tek correctIndex, hepsi/hiçbiri yok). Sistem istemi: 'Sen ilkokul ve ortaokul öğretmenlerine sınıf içi quiz hazırlayan dikkatli bir soru yazarısın... Sadece istenen JSON'u döndürürsün.' | E |
| 2 | 26.11.2026 | Claude | API dokümantasyonu | Messages API'ye istek nasıl atılır, başlıklar ve cevap biçimi nedir? | x-api-key ve anthropic-version başlıklarını, content[].text alanını kendi yazdığım sahte sunucuyla denedim; anahtarın başlıkta gittiğini gördüm. | E |
| 3 | 26.11.2026 | Claude | Kod üretimi | AnthropicAiClient ve DemoAiClient yaz; anahtar ortam değişkeninden gelsin, kodda olmasın. | appsettings ve GitHub'da anahtar olmadığını kontrol ettim; anahtar yokken sayfada 'Demo modu' yazdığını gördüm. | E |
| 4 | 26.11.2026 | Claude | Çıktı doğrulama | AI çıktısını ayrıştır ve doğrula; hatalı soruyu nedeniyle ele. | correctIndex: [0,2], boş şık, aynı şık, 'Hepsi', geçersiz numara içeren çıktılarla denedim; hepsi doğru nedenle elendi. | E |
| 5 | 26.11.2026 | Claude | Hata yönetimi | 401, 429, 5xx, zaman aşımı ve anlamsız cevap için anlaşılır mesajlar. | Sahte sunucuyla 401/429/yavaş/anlamsız cevap döndürdüm; dört durumda da Türkçe mesaj çıktı, zaman aşımı 4 sn ayarında 4 sn'de kesildi. | E |
| 6 | 26.11.2026 | Claude | Test / dokümantasyon | Entegrasyon testine Hafta 10 bölümünü ekle; istemi ve 5 sözlü soruyu belgele. | Test 61/61 geçti; işaretsiz soruların da eklendiği hatayı testte yakalayıp düzelttim. | E |

Gerçek kişisel veri yapay zekâya verilmedi; tüm test verileri sentetiktir (KVKK).

## Bileşenin kullandığı istem (prompt)

Projedeki yapay zekâ bileşeni (otomatik soru üretimi) modele aşağıdaki istemi gönderiyor. Kaynak: `src/QuizArena.Business/Ai/AiPromptBuilder.cs`

**Sistem istemi:**

> Sen ilkokul ve ortaokul öğretmenlerine sınıf içi quiz hazırlayan dikkatli bir soru yazarısın. Bilgilerin doğru olmasına özen gösterirsin. Sadece istenen JSON'u döndürürsün, açıklama yazmazsın.

**Kullanıcı istemi** (örnek değerlerle) ve çıktının nasıl doğrulandığı: [docs/haftalar/hafta-10.md → İstem tasarımı](../../haftalar/hafta-10.md)

**Örnek çıktı (demo modu):** 7 soru geldi → 5'i kontrollerden geçti; "6. soru elendi: birden fazla doğru şık işaretlenmiş", "10 + 5 kaçtır? elendi: boş şık var". Öğretmen 3'ünü seçip ekledi.
