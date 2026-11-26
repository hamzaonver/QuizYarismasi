# Yapay Zekâ Kullanım Günlüğü — Hafta 11

> Şablon 8 · Yazdırılabilir sürüm: `Hafta-11-AI-Kullanim-Gunlugu.docx`

**Öğrenci:** Hamza Önver · **Numara:** 251161043 · **Proje:** P60 — Sınıf İçi Oyunlaştırılmış Quiz Yarışması (QuizArena)

| No | Tarih | Araç | Amaç/Görev | İstem (özet) | Öğrencinin Değişikliği/Doğrulaması | Açıklar mı? (E/H) |
|---|---|---|---|---|---|---|
| 1 | 26.11.2026 | Claude | Veri modeli | Güç kartlarını nasıl saklarım? Her kart bir kez, bir soruda tek kart kuralı veritabanında da garanti olsun. | PowerCardUses tablosunu ve iki UNIQUE indeksi migration'da kontrol ettim; aynı kartı hızlıca iki kez göndermeyi denedim, ikincisi reddedildi. | E |
| 2 | 26.11.2026 | Claude | Puan formülü | Süre bonuslu puan formülü öner; çocukları teşvik etsin, yavaş ama doğru bilen de puan alsın. | 'Yarısı garanti, yarısı hız' formülünü seçtim; 1000 puan/20 sn/5. saniye için elle 875 hesapladım, testte Ayse 3 sn'de 923 aldı (500 + 423). | E |
| 3 | 26.11.2026 | Claude | İş kuralları | Güç kartları için hile açıklarını bul ve kurallarını yaz. | Cevaptan sonra 2x, uydurma kart türü (7), 2 şıklıda 50:50, elenen şıkkı seçme ve sayfa yenileyince 50:50'nin değişmesini tek tek denedim; hepsi engelli. | E |
| 4 | 26.11.2026 | Claude | Refaktör | SessionService çok büyüdü; puan, tablo ve kart kurallarını ayrı sınıflara ayır. | ScoreCalculator, LeaderboardBuilder ve PowerCardRules'u okudum; her birinin tek işi var, SessionService onları çağırıyor. | E |
| 5 | 26.11.2026 | Claude | Test / dokümantasyon | Entegrasyon testine Hafta 11 bölümünü ekle; hafta-11.md ve rapor/günlük hazırla. | Test 80/80 geçti; metinleri kendi yaptıklarımla karşılaştırıp sözlü cevapları kendi cümlelerimle çalıştım. | E |

Gerçek kişisel veri yapay zekâya verilmedi; tüm test verileri sentetiktir (KVKK).
