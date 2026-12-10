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
    public int? TeamNo { get; set; } // v1.2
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
    // v1.1: Soru türü (ekranda rozet olarak gösteriliyor). Doğru cevap bilgisi hâlâ YOK.
    public QuestionType Type { get; set; }
    public bool IsPoll => Type == QuestionType.Poll;
    public bool IsInfoCard => Type == QuestionType.InfoCard;     // v1.2
    public bool IsTypeAnswer => Type == QuestionType.TypeAnswer; // v1.2 (Options BOŞ gelir: kabul edilen cevaplar doğru cevaptır)
    public string? ImagePath { get; set; }                       // v1.2 soru resmi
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
    // Hafta 11: Soru kapanana kadar kalan süre (ek süre kartı kullanan varsa onu da bekler)
    public int CloseInSeconds { get; set; }
    public List<LeaderboardEntryDto> Leaderboard { get; set; } = new();
    // v1.2: Yazılı cevap sorusu kapanınca: kabul edilen cevaplar ve en çok yazılanlar
    public List<string> AcceptedAnswers { get; set; } = new();
    public List<TypedAnswerStatDto> TopTypedAnswers { get; set; } = new();
    // v1.2: Takım modu ve rozetler
    public int TeamCount { get; set; }
    public List<TeamEntryDto> Teams { get; set; } = new();
    public List<BadgeWinnerDto> BadgeWinners { get; set; } = new(); // oturum bitince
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

    // Hafta 11: Lider tablosu ve güç kartları
    public int MyRank { get; set; }
    public List<LeaderboardEntryDto> TopPlayers { get; set; } = new(); // ilk 5
    public List<PowerCardStateDto> PowerCards { get; set; } = new();
    public bool CanUsePowerCard { get; set; }                 // bu soruda kart kullanılabilir mi
    public string? ActiveCardText { get; set; }               // ör. "2x aktif"
    public List<int> HiddenOptionIndexes { get; set; } = new(); // 50:50 ile elenen şıklar

    // Hafta 12: Oturum bitince öğrencinin kendi özeti
    public int MyCorrectCount { get; set; }
    public int AskedQuestionCount { get; set; } // v1.1: sadece puanlı sorular (anketler hariç)

    // v1.1: Cevap serisi (üst üste doğru). Sadece gösterim, ek puan yok.
    public int MyStreak { get; set; }
    public int MyBestStreak { get; set; }

    // v1.2: Yazılı cevap sorusunda yazdığı cevap (gönderdiyse)
    public string? MyTypedAnswer { get; set; }
    // v1.2: Takım modu
    public int? MyTeamNo { get; set; }
    public List<TeamEntryDto> Teams { get; set; } = new();
    // v1.2: Oturum sonunda kazandığı rozetler
    public List<BadgeDto> MyBadges { get; set; } = new();
}

// Hafta 11: Lider tablosundaki bir satır
public class LeaderboardEntryDto
{
    public int Rank { get; set; }
    public int ParticipantId { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public int Score { get; set; }
    public int CorrectCount { get; set; }
    public long CorrectTimeMs { get; set; } // eşitlikte hızlı olan önde
    public DateTime JoinedAt { get; set; }
    public int Streak { get; set; } // v1.1: üst üste doğru sayısı (🔥), sıralamayı etkilemez
    public int? TeamNo { get; set; } // v1.2
}

// v1.2: Takım tablosundaki bir satır
public class TeamEntryDto
{
    public int Rank { get; set; }
    public int TeamNo { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public int MemberCount { get; set; }
    public int AverageScore { get; set; } // takım puanı = üyelerin ortalaması
    public int TotalScore { get; set; }
    public List<string> Members { get; set; } = new();
}

// v1.2: Rozet
public class BadgeDto
{
    public string Code { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

// v1.2: Bir rozeti kimler kazandı (öğretmen ekranı)
public class BadgeWinnerDto
{
    public BadgeDto Badge { get; set; } = new();
    public List<string> Nicknames { get; set; } = new();
}

// v1.2: Yazılı cevapta kim ne yazdı (kapanınca öğretmene)
public class TypedAnswerStatDto
{
    public string Text { get; set; } = string.Empty;
    public int Count { get; set; }
    public bool IsCorrect { get; set; }
}

// Hafta 11: Öğrencinin ekranındaki bir güç kartı
public class PowerCardStateDto
{
    public PowerCardType Type { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Used { get; set; }
}

// Hafta 9: Öğrenciye gösterilen "önceki soru" sonucu
public class AnswerFeedbackDto
{
    public int QuestionNo { get; set; }
    public bool Answered { get; set; }
    public bool IsCorrect { get; set; }
    public int Points { get; set; }
    public string CorrectOptionText { get; set; } = string.Empty;
    // Hafta 11: puanın parçaları (taban + hız bonusu, 2x)
    public int SpeedBonus { get; set; }
    public bool Doubled { get; set; }
    // v1.1: Anket sorusuydu (doğru/yanlış yok, puan yok)
    public bool IsPoll { get; set; }
    public string? MyChoiceText { get; set; } // ankette ne seçtiği; v1.2: yazılı cevapta ne yazdığı
    public bool IsTypeAnswer { get; set; }    // v1.2
}

// Hafta 9: Cevap kaydedilince öğretmen ekranına "kaç kişi cevapladı" bilgisini yollamak için
public class AnswerSubmitResultDto
{
    public int AnsweredCount { get; set; }
    public int ParticipantCount { get; set; }
    // Hafta 11: Bu cevapla herkes cevapladıysa soru kapanır; lider tablosu herkese gönderilir
    public bool QuestionClosed { get; set; }
    public List<LeaderboardEntryDto> Leaderboard { get; set; } = new();
}

// ===== Formdan gelen =====

public class JoinSessionDto
{
    public string JoinCode { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
}
