using QuizArena.Business.Dtos;
using QuizArena.Entities;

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
        var rows = new List<LeaderboardEntryDto>();
        foreach (var p in session.Participants)
        {
            var visibleAnswers = p.Answers.Where(a => a.QuestionId != hiddenQuestionId).ToList();
            rows.Add(new LeaderboardEntryDto
            {
                ParticipantId = p.Id,
                Nickname = p.Nickname,
                Score = visibleAnswers.Sum(a => a.PointsAwarded),
                CorrectCount = visibleAnswers.Count(a => a.IsCorrect),
                CorrectTimeMs = visibleAnswers.Where(a => a.IsCorrect).Sum(a => (long)a.ResponseTimeMs),
                JoinedAt = p.JoinedAt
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
}
