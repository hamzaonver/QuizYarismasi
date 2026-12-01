# Hafta 15 — Final Entegrasyon ve Savunma Hazırlığı

**Amaç:** Tüm sistemi son sürümde bütünleştirmek, uçtan uca doğrulamak ve final savunmasına hazırlanmak.

**Sürüm:** `v1.0.0` (final) · Sürüm geçmişi: [CHANGELOG.md](../../CHANGELOG.md)

## Yapılan teknik çalışmalar

| PDF'teki görev | Ne yaptım | Nerede |
|---|---|---|
| Tüm modüllerin son entegrasyonu | 8 modül (kullanıcı, quiz, canlı oturum, gerçek zamanlı, AI soru, puan/güç kartı, rapor, test/dağıtım) tek sürümde. Ana sayfadaki son "Yakında" etiketi kaldırıldı, metinler final özelliklere göre güncellendi. Sürüm `1.0.0` | `QuizArena.Web.csproj`, `Views/Home/Index.cshtml` |
| Uçtan uca senaryo doğrulama | Entegrasyon testine **"13) Final"** bölümü: ziyaretçi, öğretmen ve öğrenci için bütün ana ekranlar açılıyor mu ve hepsinde v1.0.0 yazıyor mu; olmayan adres 404'e gidiyor mu. Toplam **99 kontrol**; birim + entegrasyon testi **94/94**; temiz kurulum testi | `scripts/entegrasyon-testi.ps1`, `scripts/birim-testleri.bat`, `scripts/temiz-kurulum-testi.bat` |
| Son sürüm etiketleme | `v1.0.0`: CHANGELOG'da final kaydı, README'de sürüm; GitHub'da **Release v1.0.0** (aşağıdaki adımlarla) | `CHANGELOG.md`, README |
| Savunma demosu ve sunum hazırlığı | Dakika dakika **savunma senaryosu** (ne yapılacak + ne söylenecek + bir şey ters giderse), **jüri soruları** ve kısa cevapları, **sunum** (11 slayt, [bağlantı](https://claude.ai/artifact/C39CieafuBnCDw23o913qW)) | [savunma/savunma-senaryosu.md](../savunma/savunma-senaryosu.md), [savunma/juri-sorulari.md](../savunma/juri-sorulari.md) |

## Final sürüm etiketi (GitHub Release)

Sürüm etiketi bir commit'e verilen kalıcı isimdir; jüri "final sürüm hangisi" diye sorduğunda bu gösterilir.

1. GitHub'da depoyu aç → sağdaki **Releases** → **Draft a new release** (ya da **Create a new release**).
2. **Choose a tag** kutusuna `v1.0.0` yaz → **Create new tag: v1.0.0 on publish**. Hedef dal: `main`.
3. Başlık: `QuizArena v1.0.0 — Final sürüm`. Açıklamaya CHANGELOG'daki `[1.0.0]` bölümünü yapıştır.
4. **Publish release**. GitHub kaynak kodu zip'ini kendisi ekler.

Komut satırından da yapılabilir: `git tag -a v1.0.0 -m "Final sürüm"` → `git push origin v1.0.0`.

## Proje özeti (sayılarla)

| | |
|---|---|
| Modül | 8 (PDF'teki modül listesinin hepsi) |
| Katman | 4 (Web, Business, Data, Entities) + test projesi |
| Veritabanı | 8 tablo, 3 migration, SQLite |
| Test | 65 birim + 29 entegrasyon (xUnit) · 99 kontrollük uçtan uca · temiz kurulum |
| Belgeler | README, teknik dokümantasyon, kullanım kılavuzu, dağıtım rehberi, mimari + ER, hata kaydı, 15 haftalık not, 15 haftalık rapor + AI günlüğü, savunma senaryosu, jüri soruları |
| Commit | Her hafta en az bir anlamlı commit, sürüm geçmişi CHANGELOG'da |

## Kontrol kriterleri

- [x] Tüm modüller entegre ve çalışıyor → entegrasyon testi 99/99, birim 94/94, "13) Final" bölümü bütün ekranları geziyor
- [x] Dokümantasyon tam → README + teknik belge + kılavuz + dağıtım + diyagramlar v1.0.0 ile güncel
- [x] Öğrenci sistemin tamamını açıklayabiliyor → aşağıdaki 5 cevap + [jüri soruları](../savunma/juri-sorulari.md); demo prova edildi

## Sık yapılan hatalar ve benim önlemim

| Hata | Önlem |
|---|---|
| Son gün büyük değişiklik yapmak | 15. haftada yeni özellik eklemedim; sadece metin, sürüm, test ve belge. Her değişiklikten sonra iki test de yeşil |
| Demoyu prova etmemek | Savunma senaryosunda "bir gün önce" prova listesi + "bir şey ters giderse" tablosu |
| AI katkısını açıklayamamak | 15 haftanın AI günlüğü; her hafta "AI ne önerdi, ben ne değiştirdim, nasıl doğruladım" yazıyor |

---

## Sözlü sınav soruları — cevaplar

### 1) Sistemin tamamını uçtan uca anlat.

> "Öğretmen kayıt olurken davet kodu giriyor, öğrenci serbestçe kayıt oluyor; parolalar BCrypt ile saklanıyor, giriş çerez tabanlı ve rol kontrollü.
>
> Öğretmen **quiz** oluşturuyor: soruları elle yazıyor ya da konuyu yazıp **yapay zekâdan öneri** alıyor. AI'dan gelen sorular 10 kuralla kontrol ediliyor, öğretmen seçmeden eklenmiyor. Quiz yayınlanınca **canlı oturum** açılıyor ve 6 haneli kod üretiliyor.
>
> Öğrenci kod + takma adla katılıyor. **SignalR** ile öğretmen ekranına anında düşüyor. Öğretmen soruyu başlatınca sunucu başlama zamanını kaydediyor ve herkese bildiriyor; öğrenci şıkka basıyor, sunucu 4 kuralı kontrol ediyor (oturum aktif mi, ikinci cevap mı, şık geçerli mi, süre doldu mu) ve **puanı sunucu saatine göre** hesaplıyor: doğruysa 500 taban + 500'e kadar hız bonusu, 2x kartı varsa iki katı. 50:50 kartı iki yanlış şıkkı eliyor. Herkes cevaplayınca soru kapanıyor, doğru şık o zaman gösteriliyor, **lider tablosu** güncelleniyor.
>
> Oturum bitince öğretmen **raporu** açıyor: sınıf başarısı, her sorunun doğru oranı ve zorluğu, en çok seçilen yanlış şık, öğrenci bazlı sonuç; CSV olarak indirebiliyor. Bütün bunlar 4 katmanlı mimaride: Web isteği alıyor, Business kuralı uyguluyor, Data veritabanına yazıyor. Testler ve belgelerle birlikte dağıtıma hazır."

📂 Göster: [savunma-senaryosu.md](../savunma/savunma-senaryosu.md) → canlı demo adımları

### 2) Mimari kararlarının artı/eksilerini değerlendir.

| Karar | Artısı | Eksisi |
|---|---|---|
| **Katmanlı mimari** | Kurallar arayüzden bağımsız, test edilebilir; değişiklik bir yerde | Küçük özellik için 3-4 dosya; öğrenci projesi için biraz fazla tören |
| **MVC (sunucuda HTML)** | Basit, SEO ve erişilebilirlik kolay, ayrı frontend yok | Çok etkileşimli ekranlarda JS ile elle uğraşmak gerekti (`site.js`) |
| **SQLite** | Kurulumsuz, tek dosya, taşınabilir | Çok yazmada kilitlenir, tek sunucuyla sınırlı |
| **SignalR + yoklama yedeği** | Anlık güncelleme; ağ engellerse bile çalışıyor | Sunucu bellekte bağlantı tutuyor; birden fazla sunucuda backplane gerekir |
| **Puanı sunucuda hesaplamak** | Hile yapılamaz, herkes aynı saate tabi | Ağ gecikmesi öğrencinin aleyhine birkaç ms |
| **`Result` deseni (istisna yerine)** | Hata türü belli (NotFound, Forbidden…), controller'da tek tip işleme | Her çağrıda `if (!result.Success)` yazmak gerekiyor |

> "Genel olarak sınıf ölçeği için doğru seçimler: basit kurulum ve güvenilirlik önceliğiydi. Eksilerin çoğu ölçek büyüyünce ortaya çıkıyor; onları 4. soruda anlattım."

### 3) Yapay zekâyı nerede, neden kullandın?

> "**Üründe:** soru önerisi. Neden: öğretmenin en çok vakit harcadığı iş soru hazırlamak. Nasıl: konu, seviye ve soru sayısıyla bir istem hazırlanıyor, Claude API'ye gidiyor, JSON dönüyor; 10 kuralla doğruluyorum, öğretmen onaylamadan eklenmiyor. Anahtar yoksa demo modu var, maliyet ve gizlilik için öğrenci verisi AI'a hiç gitmiyor.
>
> **Geliştirmede:** yardımcı olarak — mimari seçeneklerini karşılaştırmak, hata ayıklamak, test senaryosu çıkarmak, belge taslağı, bu hafta da jüri sorularına hazırlık. Her hafta AI günlüğüne istemi, çıktıyı, benim neyi değiştirdiğimi ve nasıl doğruladığımı yazdım. Teslim ettiğim kodu açıklayabiliyorum; testler de doğruluyor."

📂 Göster: `Business/Ai/` (istem), `Validation/AiOutputValidator.cs`, `docs/rapor-ve-ai-gunlugu/`

### 4) Projeni nasıl ölçeklendirirsin?

> "Şu an bir sınıf (30-40 kişi) için rahat. Okul geneli ya da yüzlerce eşzamanlı oturum için adım adım:
> 1. **Veritabanı:** SQLite → SQL Server ya da PostgreSQL (EF Core sayesinde sağlayıcı + bağlantı dizesi değişikliği; migration'lar yeniden üretilir).
> 2. **Birden fazla sunucu:** yük dengeleyici arkasında; SignalR için **Redis backplane** ya da Azure SignalR Service, giriş çerezleri için ortak Data Protection anahtarları.
> 3. **Önbellek:** lider tablosu her cevapta veritabanından hesaplanıyor; Redis'te tutulabilir.
> 4. **Hız sınırları ve izleme:** `/saglik` zaten var; log toplama ve metrikler eklenir.
> 5. **AI:** istekler kuyruğa alınır, aynı konu için önbellek.
>
> Mimari buna hazır: katmanlar ayrı olduğu için sadece Data katmanı ve Program.cs'teki kayıtlar değişir; iş kuralları aynı kalır."

### 5) Yeniden yapsan neyi farklı yapardın?

> "1) **Testleri ilk haftadan yazardım.** 13. haftada testler Türkçe 'İ' hatasını buldu; erken yazsam erken bulurdum. 2) **SignalR'ı baştan tasarlardım:** 7. haftada yoklamayla başlayıp 9. haftada SignalR ekledim, bazı kodu iki kez yazdım. 3) **Soru bankası ve etiketler** eklerdim: öğretmen soruları quizler arasında yeniden kullanabilsin. 4) **Görselli soru** ve takım modu. 5) Arayüzde erişilebilirliği 14. haftaya bırakmadan baştan düşünürdüm."

---

## Teorik kavramlar (kısa)

| Kavram | Kısaca | Projede |
|---|---|---|
| **Sistem entegrasyonu** | Ayrı geliştirilen modüllerin birlikte doğru çalışması | Entegrasyon testi 13 bölümde bütün modülleri sırayla birlikte deniyor |
| **Sürüm yönetimi** | Anlamlı sürüm numarası (MAJOR.MINOR.PATCH), değişiklik günlüğü, etiket | 0.3.0 → 0.14.0 haftalık, final 1.0.0; CHANGELOG; Git etiketi `v1.0.0` |
| **Teknik savunma** | Sistemi, kararlarını ve sınırlarını gerekçesiyle anlatmak | Savunma senaryosu, jüri soruları, bilinen kısıtlar (teknik belgede) |

## Araştırılan konular

- **Etkili teknik sunum:** Az yazı, çok gösterim; her slayt tek mesaj; önce problem, sonra çözüm, sonra kanıt (demo + test); süreyi provada ölçmek.
- **Demo senaryosu tasarımı:** Önceden hazırlanmış veri ve hesaplar, iki pencere (öğretmen/öğrenci), en etkileyici an (anlık güncelleme) başta, riskli adım (bağlantı kopması) isteğe bağlı ve sonda, her risk için B planı.

## Bu haftanın AI günlüğü

[rapor-ve-ai-gunlugu/hafta-15/](../rapor-ve-ai-gunlugu/hafta-15/)
