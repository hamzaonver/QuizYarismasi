using QuizArena.Business.Dtos;
using QuizArena.Business.Validation;
using QuizArena.Entities;
using QuizArena.Entities.Enums;

namespace QuizArena.Business.Scoring;

// Hafta 11: Lider tablosu. Katılımcıları puana göre sıralar.
//
// Sıralama kuralı:
//   1) Toplam puan (çok olan önde)
//   2) Eşitlikte: doğru cevaplardaki toplam süre (hızlı olan önde)
//   3) Hâlâ eşitse aynı sırayı paylaşırlar (ör. iki kişi 2. olur, sonraki 4. olur)
//
// hiddenQuestionId: Henüz kapanmamış sorunun puanlarını tabloya katmıyorum. Yoksa biri cevap verince
// puanı artar, herkes "o doğru yaptı" diye anlar ve doğru cevap ortaya çıkar.
public static class LeaderboardBuilder
{
    public static List<LeaderboardEntryDto> Build(QuizSession session, int? hiddenQuestionId)
    {
        // v1.1: Seri için sorulmuş (ve kapanmış) puanlı sorular, sırasıyla
        var streakQuestions = GetStreakQuestionIds(session, hiddenQuestionId);

        var rows = new List<LeaderboardEntryDto>();
        foreach (var p in session.Participants)
        {
            var visibleAnswers = p.Answers.Where(a => a.QuestionId != hiddenQuestionId).ToList();
            var correctIds = visibleAnswers.Where(a => a.IsCorrect).Select(a => a.QuestionId).ToHashSet();
            rows.Add(new LeaderboardEntryDto
            {
                ParticipantId = p.Id,
                Nickname = p.Nickname,
                Score = visibleAnswers.Sum(a => a.PointsAwarded),
                CorrectCount = visibleAnswers.Count(a => a.IsCorrect),
                CorrectTimeMs = visibleAnswers.Where(a => a.IsCorrect).Sum(a => (long)a.ResponseTimeMs),
                JoinedAt = p.JoinedAt,
                Streak = StreakCalculator.Calculate(streakQuestions.Select(id => correctIds.Contains(id))).Current,
                TeamNo = p.TeamNo // v1.2
            });
        }

        var ordered = rows
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.CorrectTimeMs)
            .ThenBy(r => r.JoinedAt)
            .ToList();

        // Sıra numarası: puan ve süre tamamen aynıysa aynı sıra
        for (int i = 0; i < ordered.Count; i++)
        {
            bool sameAsPrevious = i > 0 &&
                                  ordered[i].Score == ordered[i - 1].Score &&
                                  ordered[i].CorrectTimeMs == ordered[i - 1].CorrectTimeMs;
            ordered[i].Rank = sameAsPrevious ? ordered[i - 1].Rank : i + 1;
        }
        return ordered;
    }

    // v1.1: Seriye sayılacak sorular: şu ana kadar sorulmuş, kapanmış (gizli değil) ve puanlı olanlar.
    // Anket soruları (v1.2: ve bilgi kartları) seriyi ne artırır ne bozar.
    public static List<int> GetStreakQuestionIds(QuizSession session, int? hiddenQuestionId)
    {
        if (session.Status == SessionStatus.Waiting || session.Quiz == null)
            return new List<int>();

        return session.Quiz.Questions
            .OrderBy(q => q.OrderNo)
            .Take(session.CurrentQuestionIndex + 1)
            .Where(q => q.Id != hiddenQuestionId && QuestionTypeRules.IsScored(q.Type))
            .Select(q => q.Id)
            .ToList();
    }
}
