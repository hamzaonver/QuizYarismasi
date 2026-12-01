using QuizArena.Entities;
using QuizArena.Entities.Enums;

namespace QuizArena.Tests.Helpers;

// Birim testleri için veritabanısız, elle kurulan örnek nesneler.
// Id'leri kendim veriyorum çünkü veritabanı yok.
public static class TestData
{
    // 'soruSayisi' kadar soru, her soruda 4 şık; doğru şık hep B (index 1)
    public static QuizSession Session(int soruSayisi = 3, int sureSn = 20)
    {
        var quiz = new Quiz { Id = 1, Title = "Test Quiz" };
        int optionId = 1;
        for (int i = 0; i < soruSayisi; i++)
        {
            var q = new Question { Id = i + 1, OrderNo = i + 1, Text = $"Soru {i + 1}", Points = 1000, TimeLimitSeconds = sureSn, Quiz = quiz };
            for (int j = 0; j < 4; j++)
                q.Options.Add(new AnswerOption { Id = optionId++, OrderNo = j + 1, Text = $"Şık {j}", IsCorrect = j == 1, Question = q });
            quiz.Questions.Add(q);
        }
        return new QuizSession { Id = 1, Quiz = quiz, JoinCode = "TEST01", Status = SessionStatus.Finished, CurrentQuestionIndex = soruSayisi - 1 };
    }

    public static Participant Participant(QuizSession session, int id, string nickname)
    {
        var p = new Participant { Id = id, Nickname = nickname, Session = session, JoinedAt = DateTime.UtcNow.AddSeconds(id) };
        session.Participants.Add(p);
        return p;
    }

    // Katılımcıya cevap ekler. optionIndex: 0 = A. Puanı da verilen değer.
    public static void Answer(Participant p, Question q, int optionIndex, int points = 0, int timeMs = 5000)
    {
        var option = q.Options.OrderBy(o => o.OrderNo).ToList()[optionIndex];
        p.Answers.Add(new ParticipantAnswer
        {
            QuestionId = q.Id, Question = q, SelectedOptionId = option.Id, SelectedOption = option,
            IsCorrect = option.IsCorrect, PointsAwarded = points, ResponseTimeMs = timeMs
        });
        p.TotalScore += points;
    }
}
