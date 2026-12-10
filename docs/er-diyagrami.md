# ER Diyagramı — QuizArena

> Hafta 3 teslimi; Hafta 9 (`QuestionStartedAt`), Hafta 11 (`PowerCardUses`), v1.1 (`Questions.Type`) ve v1.2 (`ImagePath`, `AnswerText`, `TeamCount`, `TeamNo`) ile güncellendi. Görsel hâli: [`er-diyagrami.png`](er-diyagrami.png). GitHub bu sayfadaki Mermaid kodunu otomatik çizer.

```mermaid
erDiagram
    USERS ||--o{ QUIZZES : "hazırlar (öğretmen)"
    USERS ||--o{ QUIZ_SESSIONS : "yönetir (öğretmen)"
    USERS |o--o{ PARTICIPANTS : "katılır (öğrenci)"
    QUIZZES ||--|{ QUESTIONS : "içerir"
    QUESTIONS ||--|{ ANSWER_OPTIONS : "şıkları"
    QUIZZES ||--o{ QUIZ_SESSIONS : "oynatılır"
    QUIZ_SESSIONS ||--o{ PARTICIPANTS : "katılımcıları"
    PARTICIPANTS ||--o{ PARTICIPANT_ANSWERS : "verir"
    QUESTIONS ||--o{ PARTICIPANT_ANSWERS : "cevaplanır"
    ANSWER_OPTIONS |o--o{ PARTICIPANT_ANSWERS : "seçilir"
    PARTICIPANTS ||--o{ POWER_CARD_USES : "kullanır"
    QUESTIONS ||--o{ POWER_CARD_USES : "hangi soruda"

    USERS {
        int Id PK
        string FullName
        string Email UK
        string PasswordHash "BCrypt"
        int Role "1=Öğretmen 2=Öğrenci"
        int FailedLoginCount
        datetime LockoutEndUtc
        datetime LastLoginAt
        datetime CreatedAt
    }
    QUIZZES {
        int Id PK
        int TeacherId FK
        string Title
        string Description
        int DefaultTimeLimitSeconds
        bool IsPublished
        datetime CreatedAt
        datetime UpdatedAt
    }
    QUESTIONS {
        int Id PK
        int QuizId FK
        string Text
        int OrderNo
        int TimeLimitSeconds
        int Points
        int Type "0 coktan secmeli, 1 dogru-yanlis, 2 anket, 3 bilgi karti, 4 yazili cevap"
        string ImagePath "v1.2 soru resmi"
        datetime CreatedAt
    }
    ANSWER_OPTIONS {
        int Id PK
        int QuestionId FK
        string Text
        int OrderNo
        bool IsCorrect
        datetime CreatedAt
    }
    QUIZ_SESSIONS {
        int Id PK
        int QuizId FK
        int HostId FK
        string JoinCode UK
        int Status "0=Bekliyor 1=Aktif 2=Bitti"
        int CurrentQuestionIndex
        int TeamCount "v1.2 0 = takım yok"
        datetime QuestionStartedAt "Hafta 9: soru süresi"
        datetime StartedAt
        datetime EndedAt
        datetime CreatedAt
    }
    PARTICIPANTS {
        int Id PK
        int SessionId FK
        int UserId FK "boş olabilir (misafir)"
        string Nickname "oturumda benzersiz"
        int TotalScore
        int TeamNo "v1.2 takım (boş olabilir)"
        datetime JoinedAt
        datetime CreatedAt
    }
    PARTICIPANT_ANSWERS {
        int Id PK
        int ParticipantId FK
        int QuestionId FK
        int SelectedOptionId FK "boş = süre doldu"
        string AnswerText "v1.2 yazılı cevap"
        bool IsCorrect
        int ResponseTimeMs
        int PointsAwarded
        datetime AnsweredAt
        datetime CreatedAt
    }
    POWER_CARD_USES {
        int Id PK
        int ParticipantId FK
        int QuestionId FK
        int CardType "1=2x 2=50:50 3=+10sn"
        datetime UsedAt
        datetime CreatedAt
    }
```

## Varlıklar (Entity)

| Varlık | Tablo | Açıklama |
|---|---|---|
| Kullanıcı | `Users` | Öğretmen ve öğrenci aynı tabloda; farkı `Role` sütunu |
| Quiz | `Quizzes` | Öğretmenin hazırladığı soru seti |
| Soru | `Questions` | Quizin soruları, sıra (`OrderNo`), süre, puan ve tür (`Type`, v1.1) |
| Şık | `AnswerOptions` | Sorunun şıkları; doğru olan `IsCorrect = 1` |
| Oturum | `QuizSessions` | Quizin sınıfta canlı oynatılması (katılım kodu ile) |
| Katılımcı | `Participants` | Oturuma katılan kişi (takma ad, toplam puan) |
| Cevap | `ParticipantAnswers` | Katılımcının bir soruya verdiği cevap |
| Güç kartı (Hafta 11) | `PowerCardUses` | Katılımcının hangi soruda hangi kartı kullandığı; UNIQUE `(ParticipantId, CardType)` ve `(ParticipantId, QuestionId)` |

## İlişkiler

| İlişki | Tür | Nasıl kuruldu | Silme davranışı |
|---|---|---|---|
| Kullanıcı → Quiz | 1‑N | `Quizzes.TeacherId` FK | **Restrict**: quizi olan öğretmen silinemez |
| Quiz → Soru | 1‑N | `Questions.QuizId` FK | **Cascade**: quiz silinince soruları da silinir |
| Soru → Şık | 1‑N | `AnswerOptions.QuestionId` FK | **Cascade** |
| Quiz → Oturum | 1‑N | `QuizSessions.QuizId` FK | **Restrict**: oturum geçmişi olan quiz silinemez |
| Kullanıcı → Oturum (yönetici) | 1‑N | `QuizSessions.HostId` FK | **Restrict** |
| Oturum ↔ Kullanıcı | **N‑N** | Ara tablo `Participants` (`SessionId`, `UserId`) | Oturum silinirse Cascade, kullanıcı silinirse `UserId = NULL` |
| Katılımcı ↔ Soru | **N‑N** | Ara tablo `ParticipantAnswers` (`ParticipantId`, `QuestionId`) | Katılımcı → Cascade, Soru → Restrict |

**Neden ara tabloya ayrı varlık?** N‑N ilişkiyi sadece iki FK'li bir tabloyla da kurabilirdik; ama ara tabloda ek bilgi (takma ad, puan, cevap süresi) tutmamız gerektiği için `Participant` ve `ParticipantAnswer` birer varlık oldu.

## Anahtarlar ve indeksler

| Tablo | Birincil anahtar | Benzersiz (UNIQUE) | Diğer indeksler |
|---|---|---|---|
| Users | Id | `Email` | – |
| Quizzes | Id | – | `TeacherId` |
| Questions | Id | – | `(QuizId, OrderNo)` |
| AnswerOptions | Id | – | `(QuestionId, OrderNo)` |
| QuizSessions | Id | `JoinCode` | `QuizId`, `HostId` (FK) |
| Participants | Id | `(SessionId, Nickname)` | `UserId` |
| ParticipantAnswers | Id | `(ParticipantId, QuestionId)` | `QuestionId`, `SelectedOptionId` |

Her tabloda yapay (surrogate) birincil anahtar `Id` (otomatik artan tamsayı) kullanıldı: kısa, değişmez ve FK olarak kullanması kolay. E‑posta gibi doğal anahtarlar değişebileceği için PK yapılmadı, sadece UNIQUE indeks verildi.

## CHECK kısıtları

- `Users.Role IN (1, 2)`
- `Quizzes.DefaultTimeLimitSeconds BETWEEN 5 AND 300`
- `Questions.TimeLimitSeconds BETWEEN 5 AND 300`, `Questions.Points BETWEEN 0 AND 5000`, `Questions.Type IN (0, 1, 2, 3, 4)` (v1.1/v1.2), `QuizSessions.TeamCount = 0 OR BETWEEN 2 AND 4`, `Participants.TeamNo IS NULL OR BETWEEN 1 AND 4` (v1.2)

## Normalizasyon

- **1NF:** Her hücrede tek (atomik) değer var. Şıklar bir sütunda virgülle ("A,B,C,D") tutulmadı; her şık `AnswerOptions` tablosunda ayrı satır.
- **2NF:** Tüm tablolarda tek sütunlu PK (`Id`) olduğu için kısmi bağımlılık oluşmaz; her sütun anahtarın tamamına bağlı.
- **3NF:** Geçişli bağımlılık yok. Örneğin cevap tablosunda öğretmen adı ya da quiz başlığı tekrar yazılmıyor; bunlar FK zinciri üzerinden (`Cevap → Soru → Quiz → Öğretmen`) bulunuyor.
- **Bilinçli tek istisna:** `Participants.TotalScore` aslında `ParticipantAnswers.PointsAwarded` toplamından hesaplanabilir. Canlı lider tablosunda her saniye toplama sorgusu çalıştırmamak için bilinçli olarak saklanıyor (performans için kontrollü denormalizasyon). Hafta 11'de puan, cevapla birlikte aynı `SaveChanges` (tek işlem/transaction) içinde güncelleniyor.
