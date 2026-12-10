# Yapay Zekâ Kullanım Günlüğü — v1.1 (Kahoot'tan esinlenen etkinlikler)

**Öğrenci:** Hamza Önver · **Numara:** 251161043 · **Proje:** P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena)

| No | Tarih | Araç | Amaç/Görev | İstem (özet) | Öğrencinin Değişikliği/Doğrulaması | Açıklar mı? (E/H) |
|---|---|---|---|---|---|---|
| 1 | 09.12.2026 | Claude | Rakip analizi | Kahoot'ta hangi soru türleri ve oyun öğeleri var? Bizim projemizde hangileri eksik? | Kahoot'un kendi yardım sayfalarını açıp listeyi kontrol ettim; küçük değişiklikle eklenebilecek 3 tanesini seçtim, Puzzle ve yazılı cevabı gerekçesiyle sonraya bıraktım. | E |
| 2 | 09.12.2026 | Claude | Tasarım kararı | Cevap serisi ek puan vermeli mi? | Kahoot'un seri bonusunu öğretmen itirazlarından sonra kaldırdığını kaynaktan okudum; "çocukları teşvik" hedefimize göre seriyi puansız yaptım. | E |
| 3 | 09.12.2026 | Claude | Veri modeli + migration | Soru türünü veritabanında nasıl tutarım, eski sorular bozulmasın | `Type` sütununu varsayılan 0 ile ekleyen migration'ı ve CHECK kuralını inceledim; v1.0 şemasıyla kurulmuş, içinde soru olan bir veritabanında siteyi açtım: migration uygulandı, eski soru `Type = 0` (çoktan seçmeli) kaldı, örnek quiz eklendi. | E |
| 4 | 09.12.2026 | Claude | İş kuralları | Doğru/Yanlış ve Anket için hile açıkları (formu değiştirip başka şık / puan gönderme) | Tarayıcıdan sahte istekle denedim (uçtan uca testte de var): şıklar "Doğru/Yanlış"a, anket puanı 0'a çevriliyor; ankette kart reddediliyor. | E |
| 5 | 09.12.2026 | Claude | Test / dokümantasyon | Birim, entegrasyon ve uçtan uca testleri yaz; analiz belgesini hazırla | 118 xUnit testi ve 119 uçtan uca kontrol geçti. Ekran görüntülerini incelerken iki hata buldum: seri mesajı oturum bitince de "devam ediyor" diyordu, Türkçe harfler JS içinde HTML kodlu gidiyordu (`Json.Serialize` ile düzelttim). | E |

Gerçek kişisel veri yapay zekâya verilmedi; tüm test verileri sentetiktir (KVKK).
