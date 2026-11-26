using QuizArena.Entities.Enums;

namespace QuizArena.Entities;

// Hafta 11: Bir katılımcının hangi soruda hangi güç kartını kullandığı.
// Katılımcı ile Soru arasında ikinci bir ara tablo gibi düşünülebilir.
public class PowerCardUse : BaseEntity
{
    public int ParticipantId { get; set; }      // FK -> Participants
    public Participant Participant { get; set; } = null!;
    public int QuestionId { get; set; }         // FK -> Questions (kart hangi soruda kullanıldı)
    public Question Question { get; set; } = null!;
    public PowerCardType CardType { get; set; }
    public DateTime UsedAt { get; set; } = DateTime.UtcNow;
}
