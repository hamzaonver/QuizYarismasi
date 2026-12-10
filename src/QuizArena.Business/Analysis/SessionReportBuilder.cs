using QuizArena.Business.Dtos;
using QuizArena.Business.Validation;
using QuizArena.Business.Scoring;
using QuizArena.Entities;
using QuizArena.Entities.Enums;

namespace QuizArena.Business.Analysis;

// Hafta 12: Oturum sonuç analizi. Veritabanına dokunmuyor; bitmiş bir oturumun cevaplarından
// sınıf geneli, soru bazında ve öğrenci bazında istatistik çıkarıyor (toplulaştırma).
//
// ÖNEMLİ KARARLAR (eksik veri nasıl sayılıyor?):
//  - Bir öğrenci soruyu boş bıraktıysa "boş" sayılıyor, doğru oranının paydasına DAHİL.
//    (Sadece cevap verenleri saysaydım, 30 kişiden 2'si cevaplayıp ikisi de bilse soru %100
//     "kolay" görünürdü. Bu yanıltıcı olurdu.)
//  - Öğretmen oturumu erken bitirdiyse hiç sorulmayan sorular hesaba katılmıyor ve bu raporda yazıyor.
//  - Cevap süresi ortalaması sadece cevap verenlerden hesaplanıyor (boş bırakanın süresi yok).
//  - v1.1: Anket sorularının doğru cevabı yok; başarıya, zorluğa ve öğrenci sonuçlarına katılmıyor,
//    raporda ayrı bir bölümde "sınıf ne düşünüyor" olarak gösteriliyor.
//  - v1.2: Bilgi kartları soru değil; hiçbir hesaba girmiyor. Yazılı cevapta "en çok seçilen yanlış şık"
//    yerine "en çok yazılan yanlış cevap" gösteriliyor. Takım tablosu ve rozetler de burada hesaplanıyor.
public static class SessionReportBuilder
{
    // Zorluk sınırları (doğru oranına göre)
    public const double EasyLimit = 70;   // %70 ve üstü doğru -> Kolay
    public const double MediumLimit = 40; // %40-70 -> Orta, altı -> Zor

    public static SessionReportDto Build(QuizSession session)
    {
        var questions = session.Quiz.Questions.OrderBy(q => q.OrderNo).ToList();
        var participants = session.Participants.ToList();

        var report = new SessionReportDto
        {
            SessionId = session.Id,
            QuizTitle = session.Quiz.Title,
            JoinCode = session.JoinCode,
            StartedAt = session.StartedAt,
            EndedAt = session.EndedAt,
            ParticipantCount = participants.Count,
            QuestionCount = questions.Count
        };

        // Kaç soru gerçekten soruldu? (Erken bitirilen oturumda sonraki sorular sorulmadı)
        int asked = session.Status == SessionStatus.Finished || session.Status == SessionStatus.Active
            ? Math.Min(session.CurrentQuestionIndex + 1, questions.Count)
            : 0;
        // Eski/eksik veride indeks yanlış olabilir: cevabı olan en son soruya kadar say
        var answeredQuestionIds = participants.SelectMany(p => p.Answers).Select(a => a.QuestionId).ToHashSet();
        for (int i = questions.Count - 1; i >= asked; i--)
        {
            if (answeredQuestionIds.Contains(questions[i].Id)) { asked = i + 1; break; }
        }
        report.AskedQuestionCount = Math.Max(asked, 0);
        var allAsked = questions.Take(report.AskedQuestionCount).ToList();
        // v1.1: puanlı sorular ve anketler ayrı
        var askedQuestions = allAsked.Where(q => QuestionTypeRules.IsScored(q.Type)).ToList(); // v1.2: bilgi kartı da hariç
        var pollQuestions = allAsked.Where(q => q.Type == QuestionType.Poll).ToList();
        report.ScoredQuestionCount = askedQuestions.Count;

        if (report.AskedQuestionCount < questions.Count)
            report.DataNotes.Add($"Oturum erken bitirildiği için {questions.Count - report.AskedQuestionCount} soru sorulmadı; bu sorular hesaba katılmadı.");
        if (participants.Count == 0)
            report.DataNotes.Add("Oturuma kimse katılmadı, istatistik hesaplanamadı.");

        // ---------- Soru bazında ----------
        string letters = "ABCDEF";
        for (int i = 0; i < askedQuestions.Count; i++)
        {
            var q = askedQuestions[i];
            int no = allAsked.IndexOf(q) + 1; // v1.1: quizdeki sıra numarası (araya anket girse de değişmesin)
            var answers = participants.SelectMany(p => p.Answers).Where(a => a.QuestionId == q.Id).ToList();
            var options = q.Options.OrderBy(o => o.OrderNo).ToList();

            var row = new QuestionReportDto
            {
                No = no,
                Text = q.Text,
                Points = q.Points,
                CorrectCount = answers.Count(a => a.IsCorrect),
                WrongCount = answers.Count(a => !a.IsCorrect),
                BlankCount = Math.Max(0, participants.Count - answers.Count),
                CorrectOptionText = q.Type == QuestionType.TypeAnswer
                    ? string.Join(" / ", options.Select(o => o.Text)) // v1.2: kabul edilen bütün cevaplar
                    : options.FirstOrDefault(o => o.IsCorrect)?.Text ?? "",
                IsTypeAnswer = q.Type == QuestionType.TypeAnswer,
                AverageResponseSeconds = answers.Count > 0 ? Round(answers.Average(a => a.ResponseTimeMs) / 1000.0) : 0
            };
            row.CorrectPercent = Percent(row.CorrectCount, participants.Count);
            row.Difficulty = DifficultyLabel(row.CorrectPercent, participants.Count);

            for (int j = 0; j < options.Count; j++)
            {
                int count = answers.Count(a => a.SelectedOptionId == options[j].Id);
                row.Options.Add(new OptionStatDto
                {
                    Letter = j < letters.Length ? letters[j].ToString() : (j + 1).ToString(),
                    Text = options[j].Text,
                    Count = count,
                    Percent = Percent(count, participants.Count),
                    IsCorrect = options[j].IsCorrect
                });
            }

            // En çok seçilen yanlış şık: sınıfın neyi karıştırdığını gösterir
            var mistake = row.Options.Where(o => !o.IsCorrect && o.Count > 0).OrderByDescending(o => o.Count).FirstOrDefault();
            if (mistake != null && mistake.Count >= 2)
                row.CommonMistake = $"{mistake.Letter}) {mistake.Text} ({mistake.Count} kişi)";

            // v1.2: Yazılı cevapta en çok yazılan yanlış cevap (aynı cevabın farklı yazılışları birleşiyor)
            if (q.Type == QuestionType.TypeAnswer)
            {
                var wrongTyped = answers.Where(a => !a.IsCorrect && !string.IsNullOrWhiteSpace(a.AnswerText))
                    .GroupBy(a => QuestionTypeRules.NormalizeTyped(a.AnswerText))
                    .OrderByDescending(g => g.Count()).FirstOrDefault();
                if (wrongTyped != null && wrongTyped.Count() >= 2)
                    row.CommonMistake = $"\"{wrongTyped.First().AnswerText!.Trim()}\" ({wrongTyped.Count()} kişi)";
            }

            report.Questions.Add(row);
        }

        // ---------- v1.1: Anketler ----------
        foreach (var q in pollQuestions)
        {
            var answers = participants.SelectMany(p => p.Answers).Where(a => a.QuestionId == q.Id).ToList();
            var options = q.Options.OrderBy(o => o.OrderNo).ToList();
            var poll = new PollReportDto
            {
                No = allAsked.IndexOf(q) + 1,
                Text = q.Text,
                AnsweredCount = answers.Count,
                BlankCount = Math.Max(0, participants.Count - answers.Count)
            };
            for (int j = 0; j < options.Count; j++)
            {
                int count = answers.Count(a => a.SelectedOptionId == options[j].Id);
                poll.Options.Add(new OptionStatDto
                {
                    Letter = j < letters.Length ? letters[j].ToString() : (j + 1).ToString(),
                    Text = options[j].Text,
                    Count = count,
                    Percent = Percent(count, answers.Count) // ankette yüzde, oy verenlere göre
                });
            }
            var top = poll.Options.OrderByDescending(o => o.Count).ToList();
            if (top.Count > 0 && top[0].Count > 0 && (top.Count == 1 || top[0].Count > top[1].Count))
                poll.TopChoice = top[0].Text;
            report.Polls.Add(poll);
        }

        // En zor soru: doğru oranı en düşük; eşitse ortalama süresi uzun olan (daha çok düşündüren)
        if (report.Questions.Count > 0 && participants.Count > 0)
        {
            report.HardestQuestionNo = report.Questions
                .OrderBy(q => q.CorrectPercent).ThenByDescending(q => q.AverageResponseSeconds).First().No;
            report.EasiestQuestionNo = report.Questions
                .OrderByDescending(q => q.CorrectPercent).ThenBy(q => q.AverageResponseSeconds).First().No;
        }

        // ---------- Öğrenci bazında ----------
        var askedIds = askedQuestions.Select(q => q.Id).ToHashSet();
        var board = LeaderboardBuilder.Build(session, null); // sıralama Hafta 11'deki kuralla aynı

        // v1.2: Takımlar ve rozetler
        report.Teams = TeamRules.Build(session, board);
        var winningTeams = report.Teams.Where(t => t.Rank == 1 && t.MemberCount > 0).Select(t => t.TeamNo).ToList();
        var badges = BadgeCalculator.Calculate(participants, askedQuestions, pollQuestions, winningTeams);

        foreach (var entry in board)
        {
            var p = participants.First(x => x.Id == entry.ParticipantId);
            var answers = p.Answers.Where(a => askedIds.Contains(a.QuestionId)).ToList();
            var student = new StudentReportDto
            {
                Rank = entry.Rank,
                Nickname = p.Nickname,
                Score = answers.Sum(a => a.PointsAwarded),
                CorrectCount = answers.Count(a => a.IsCorrect),
                WrongCount = answers.Count(a => !a.IsCorrect),
                BlankCount = Math.Max(0, askedQuestions.Count - answers.Count),
                AverageResponseSeconds = answers.Count > 0 ? Round(answers.Average(a => a.ResponseTimeMs) / 1000.0) : 0,
                ParticipantId = p.Id,
                TeamName = p.TeamNo != null ? TeamRules.Name(p.TeamNo.Value) : null,
                Badges = badges[p.Id]
            };
            student.SuccessPercent = Percent(student.CorrectCount, askedQuestions.Count);
            student.Level = LevelLabel(student.SuccessPercent);
            report.Students.Add(student);
        }

        // ---------- Sınıf geneli ----------
        if (participants.Count > 0 && askedQuestions.Count > 0)
        {
            int possible = participants.Count * askedQuestions.Count;
            int correct = report.Students.Sum(s => s.CorrectCount);
            int blank = report.Students.Sum(s => s.BlankCount);
            report.ClassSuccessPercent = Percent(correct, possible);
            report.AnswerRatePercent = Percent(possible - blank, possible);
            report.AverageScore = Round(report.Students.Average(s => s.Score));
            report.HighestScore = report.Students.Max(s => s.Score);
            var allAnswers = participants.SelectMany(p => p.Answers).Where(a => askedIds.Contains(a.QuestionId)).ToList();
            report.AverageResponseSeconds = allAnswers.Count > 0 ? Round(allAnswers.Average(a => a.ResponseTimeMs) / 1000.0) : 0;
        }

        // Başarı dağılımı (histogram): kaç öğrenci hangi aralıkta?
        report.SuccessHistogram = new List<int> { 0, 0, 0, 0, 0 };
        foreach (var s in report.Students)
        {
            int bucket = Math.Min((int)(s.SuccessPercent / 20), 4); // %100 son kutuya
            report.SuccessHistogram[bucket]++;
        }

        report.Summary = BuildSummary(report);
        return report;
    }

    public static string DifficultyLabel(double correctPercent, int participantCount)
    {
        if (participantCount == 0) return "Veri yok";
        if (correctPercent >= EasyLimit) return "Kolay";
        if (correctPercent >= MediumLimit) return "Orta";
        return "Zor";
    }

    // Çocukları etiketlemek yerine "nereye destek lazım" diye düşünerek olumlu adlar seçtim
    public static string LevelLabel(double successPercent)
    {
        if (successPercent >= 80) return "Çok iyi";
        if (successPercent >= 60) return "İyi";
        if (successPercent >= 40) return "Gelişiyor";
        return "Desteklenmeli";
    }

    // Kısa yorum: sayıları cümleye çeviriyor (öğretmen tek bakışta anlasın)
    private static List<string> BuildSummary(SessionReportDto r)
    {
        var lines = new List<string>();
        if (r.ParticipantCount == 0 || r.Questions.Count == 0)
            return lines;

        lines.Add($"{r.ParticipantCount} öğrenci {r.ScoredQuestionCount} soruyu cevapladı; sınıfın genel başarısı %{r.ClassSuccessPercent:0}.");

        var hardest = r.Questions.First(q => q.No == r.HardestQuestionNo);
        if (hardest.Difficulty == "Kolay")
            lines.Add($"Bütün sorular kolay geçti. Görece en zor soru {hardest.No}. soru (doğru oranı %{hardest.CorrectPercent:0}).");
        else
            lines.Add($"En zor soru {hardest.No}. soru (doğru oranı %{hardest.CorrectPercent:0}). Bu konunun derste tekrar edilmesi faydalı olabilir.");
        if (hardest.CommonMistake != null)
            lines.Add($"{hardest.No}. soruda en çok seçilen yanlış cevap: {hardest.CommonMistake}. Öğrenciler bu şıkla karıştırıyor olabilir.");

        var easiest = r.Questions.First(q => q.No == r.EasiestQuestionNo);
        if (easiest.No != hardest.No)
            lines.Add($"En kolay soru {easiest.No}. soru (doğru oranı %{easiest.CorrectPercent:0}).");

        int support = r.Students.Count(s => s.Level == "Desteklenmeli");
        if (support > 0)
            lines.Add($"{support} öğrencinin başarısı %40'ın altında; bu öğrencilere ek destek verilebilir.");
        else
            lines.Add("Bütün öğrenciler %40'ın üzerinde başarı gösterdi. 👏");

        if (r.AnswerRatePercent < 90)
            lines.Add($"Cevapların %{100 - r.AnswerRatePercent:0}'i boş kaldı; soru süreleri kısa gelmiş olabilir.");

        // v1.1: anket sonuçlarını da bir cümleyle söyle
        foreach (var poll in r.Polls.Where(p => p.TopChoice != null))
            lines.Add($"Ankette ({poll.No}. soru) sınıfın çoğu \"{poll.TopChoice}\" dedi.");

        return lines;
    }

    private static double Percent(int part, int whole)
    {
        return whole == 0 ? 0 : Round(part * 100.0 / whole);
    }

    private static double Round(double value)
    {
        return Math.Round(value, 1);
    }
}
