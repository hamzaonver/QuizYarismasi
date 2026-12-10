using QuizArena.Entities.Enums;

namespace QuizArena.Entities;

// Bir quizin sınıfta canlı oynatılması (Hafta 7)
public class QuizSession : BaseEntity
{
    public int QuizId { get; set; }             // FK -> Quizzes
    public Quiz Quiz { get; set; } = null!;

    public int HostId { get; set; }             // FK -> Users (oturumu açan öğretmen)
    public User Host { get; set; } = null!;

    public string JoinCode { get; set; } = string.Empty;   // Öğrencilerin gireceği kod, örn: K7P2QX
    public SessionStatus Status { get; set; } = SessionStatus.Waiting;
    public int CurrentQuestionIndex { get; set; } = -1;    // -1 = daha başlamadı

    // v1.2: Takım modu. 0 = kapalı, 2-4 = takım sayısı (öğretmen bekleme salonunda seçer)
    public int TeamCount { get; set; }

    public DateTime? StartedAt { get; set; }
    // Hafta 9: Mevcut soru ne zaman ekrana geldi? Süre ve cevap hızı buna göre hesaplanıyor.
    // Saati öğrencinin tarayıcısından değil sunucudan alıyorum, öğrenci saatini değiştirip hile yapamasın.
    public DateTime? QuestionStartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    public List<Participant> Participants { get; set; } = new();
}
