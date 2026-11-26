using QuizArena.Entities.Enums;

namespace QuizArena.Business.Dtos;

// ===== Listeler =====

public class SessionListDto
{
    public int Id { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public string JoinCode { get; set; } = string.Empty;
    public SessionStatus Status { get; set; }
    public int ParticipantCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? MyNickname { get; set; } // öğrenci listesinde kendi takma adı
}

public class ParticipantDto
{
    public int Id { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
    public int TotalScore { get; set; }
}

// Ekranda gösterilen soru.
// DİKKAT: Burada doğru cevap (IsCorrect) bilerek YOK, öğrenciye doğru cevap gitmesin.
public class LiveQuestionDto
{
    public int OrderNo { get; set; }
    public string Text { get; set; } = string.Empty;
    public int TimeLimitSeconds { get; set; }
    public int Points { get; set; }
    public List<string> Options { get; set; } = new();
    // Hafta 9: Sorunun bitmesine kaç saniye kaldı (sunucunun saatine göre hesaplanıyor)
    public int RemainingSeconds { get; set; }
}

// ===== Öğretmen ekranı =====

public class SessionHostDto
{
    public int Id { get; set; }
    public int QuizId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public string JoinCode { get; set; } = string.Empty;
    public SessionStatus Status { get; set; }
    public int CurrentQuestionIndex { get; set; }
    public int QuestionCount { get; set; }
    public List<ParticipantDto> Participants { get; set; } = new();
    public LiveQuestionDto? CurrentQuestion { get; set; }
    // Hafta 9: Mevcut soruya kaç kişi cevap verdi
    public int AnsweredCount { get; set; }
    // Süre bittiyse ya da herkes cevapladıysa soru "kapanır", ancak o zaman doğru cevap gösterilir
    public bool IsQuestionClosed { get; set; }
    public int? CorrectOptionIndex { get; set; }          // soru kapanmadan null
    public List<int> OptionCounts { get; set; } = new();  // her şıkkı kaç kişi seçti (kapanınca)
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
}

// ===== Öğrenci ekranı =====

public class StudentSessionDto
{
    public int SessionId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public SessionStatus Status { get; set; }
    public int CurrentQuestionIndex { get; set; }
    public int QuestionCount { get; set; }
    public string MyNickname { get; set; } = string.Empty;
    public int ParticipantCount { get; set; }
    public LiveQuestionDto? CurrentQuestion { get; set; }
    // Hafta 9: Öğrenci mevcut soruya cevap verdiyse seçtiği şıkkın sırası (0 = A). Vermediyse null.
    public int? MyAnswerIndex { get; set; }
    // Bir önceki sorunun sonucu (soru kapandıktan sonra göstermek güvenli)
    public AnswerFeedbackDto? PreviousResult { get; set; }
    public int MyTotalScore { get; set; }
}

// Hafta 9: Öğrenciye gösterilen "önceki soru" sonucu
public class AnswerFeedbackDto
{
    public int QuestionNo { get; set; }
    public bool Answered { get; set; }
    public bool IsCorrect { get; set; }
    public int Points { get; set; }
    public string CorrectOptionText { get; set; } = string.Empty;
}

// Hafta 9: Cevap kaydedilince öğretmen ekranına "kaç kişi cevapladı" bilgisini yollamak için
public class AnswerSubmitResultDto
{
    public int AnsweredCount { get; set; }
    public int ParticipantCount { get; set; }
}

// ===== Formdan gelen =====

public class JoinSessionDto
{
    public string JoinCode { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
}
