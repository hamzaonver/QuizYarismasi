namespace QuizArena.Business.Dtos;

// Hafta 12: Oturum sonuç analizi ve raporu için veri taşıyıcılar

public class SessionReportDto
{
    public int SessionId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public string JoinCode { get; set; } = string.Empty;
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    public int ParticipantCount { get; set; }
    public int QuestionCount { get; set; }      // quizdeki soru sayısı
    public int AskedQuestionCount { get; set; } // oturumda gerçekten sorulan (erken bitirilirse az olur)
    public int ScoredQuestionCount { get; set; } // v1.1: sorulanlardan puanlı olanlar (anketler hariç)

    // Sınıf geneli
    public double AverageScore { get; set; }
    public int HighestScore { get; set; }
    public double ClassSuccessPercent { get; set; }  // tüm (öğrenci x soru) içinde doğru oranı
    public double AnswerRatePercent { get; set; }    // boş bırakılmayan cevap oranı
    public double AverageResponseSeconds { get; set; }

    public int? HardestQuestionNo { get; set; }
    public int? EasiestQuestionNo { get; set; }

    public List<QuestionReportDto> Questions { get; set; } = new();
    public List<StudentReportDto> Students { get; set; } = new();
    public List<int> SuccessHistogram { get; set; } = new(); // 0-20, 20-40, 40-60, 60-80, 80-100 aralığındaki öğrenci sayısı

    // v1.1: Anket soruları ayrı gösteriliyor (doğru cevapları yok, başarıya katılmıyor)
    public List<PollReportDto> Polls { get; set; } = new();
    // v1.2: Takım tablosu (takım modu açıksa)
    public List<TeamEntryDto> Teams { get; set; } = new();

    public List<string> Summary { get; set; } = new();  // kısa yorum cümleleri
    public List<string> DataNotes { get; set; } = new(); // eksik veri uyarıları
}

public class QuestionReportDto
{
    public int No { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Points { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int BlankCount { get; set; }          // katılımcı var ama cevap yok
    public double CorrectPercent { get; set; }   // katılımcı sayısına göre (boşlar dahil)
    public double AverageResponseSeconds { get; set; } // sadece cevap verenler
    public string Difficulty { get; set; } = string.Empty; // Kolay / Orta / Zor
    public string CorrectOptionText { get; set; } = string.Empty;
    public List<OptionStatDto> Options { get; set; } = new();
    public string? CommonMistake { get; set; }   // en çok seçilen yanlış şık (kavram yanılgısı ipucu); v1.2: en çok yazılan yanlış cevap
    public bool IsTypeAnswer { get; set; }       // v1.2
}

// v1.1: Anket sorusunun sonucu (hangi şıkkı kaç kişi seçti)
public class PollReportDto
{
    public int No { get; set; }          // quizdeki sırası
    public string Text { get; set; } = string.Empty;
    public int AnsweredCount { get; set; }
    public int BlankCount { get; set; }
    public List<OptionStatDto> Options { get; set; } = new();
    public string? TopChoice { get; set; } // en çok seçilen şık (eşitlik varsa null)
}

public class OptionStatDto
{
    public string Letter { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Percent { get; set; }
    public bool IsCorrect { get; set; }
}

public class StudentReportDto
{
    public int Rank { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public int Score { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int BlankCount { get; set; }
    public double SuccessPercent { get; set; }
    public double AverageResponseSeconds { get; set; }
    public string Level { get; set; } = string.Empty; // Çok iyi / İyi / Gelişiyor / Desteklenmeli
    public int ParticipantId { get; set; }            // v1.2 (rozetleri eşleştirmek için)
    public string? TeamName { get; set; }             // v1.2
    public List<BadgeDto> Badges { get; set; } = new(); // v1.2
}
