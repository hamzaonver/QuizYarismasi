using QuizArena.Business.Dtos;
using QuizArena.Entities;

namespace QuizArena.Business.Scoring;

// v1.2: Oturum sonu rozetleri.
// Amaç: kürsüye (ilk 3) çıkamayan öğrenci de bir şeyle ödüllendirilsin. Rozetler farklı becerileri
// ödüllendiriyor (hız, istikrar, gelişim, katılım), böylece sınıfın çoğu en az bir rozet alıyor.
// Rozetler PUAN VERMİYOR; veritabanında tutulmuyor, oturum sonunda cevaplardan hesaplanıyor.
public static class BadgeCalculator
{
    public static readonly BadgeDto PerfectScore = new() { Code = "tam-isabet", Icon = "🎯", Name = "Tam İsabet", Description = "Bütün soruları doğru bildi" };
    public static readonly BadgeDto FastFinger = new() { Code = "hizli-parmak", Icon = "⚡", Name = "Hızlı Parmak", Description = "Doğru cevaplarda en hızlı ortalama" };
    public static readonly BadgeDto StreakMaster = new() { Code = "seri-ustasi", Icon = "🔥", Name = "Seri Ustası", Description = "En uzun doğru serisi" };
    public static readonly BadgeDto NeverGaveUp = new() { Code = "hic-pes-etmedi", Icon = "💪", Name = "Hiç Pes Etmedi", Description = "Hiçbir soruyu boş bırakmadı" };
    public static readonly BadgeDto RisingStar = new() { Code = "yukselen-yildiz", Icon = "🌱", Name = "Yükselen Yıldız", Description = "İkinci yarıda ilk yarıdan daha başarılı" };
    public static readonly BadgeDto OpinionLeader = new() { Code = "fikir-sahibi", Icon = "🗳️", Name = "Fikir Sahibi", Description = "Bütün anketlere katıldı" };
    public static readonly BadgeDto TeamSpirit = new() { Code = "takim-ruhu", Icon = "🤝", Name = "Takım Ruhu", Description = "Birinci takımın üyesi" };

    public static readonly BadgeDto[] All = { PerfectScore, FastFinger, StreakMaster, NeverGaveUp, RisingStar, OpinionLeader, TeamSpirit };

    // scoredQuestions: sorulan puanlı sorular (sırasıyla), pollQuestions: sorulan anketler,
    // winningTeams: birinci olan takım numaraları (takım modu kapalıysa boş)
    public static Dictionary<int, List<BadgeDto>> Calculate(List<Participant> participants, List<Question> scoredQuestions,
                                                             List<Question> pollQuestions, ICollection<int> winningTeams)
    {
        var result = participants.ToDictionary(p => p.Id, _ => new List<BadgeDto>());
        if (participants.Count == 0)
            return result;

        var scoredIds = scoredQuestions.Select(q => q.Id).ToList();
        var pollIds = pollQuestions.Select(q => q.Id).ToHashSet();

        // Her öğrenci için gereken sayılar
        var stats = new Dictionary<int, (int Correct, double? AvgCorrectMs, int BestStreak, bool AnsweredAll, bool VotedAll, bool Rising)>();
        foreach (var p in participants)
        {
            var byQuestion = p.Answers.GroupBy(a => a.QuestionId).ToDictionary(g => g.Key, g => g.First());
            var correctFlags = scoredIds.Select(id => byQuestion.TryGetValue(id, out var a) && a.IsCorrect).ToList();
            var correctTimes = scoredIds.Where(id => byQuestion.TryGetValue(id, out var a) && a.IsCorrect)
                                        .Select(id => (double)byQuestion[id].ResponseTimeMs).ToList();

            bool answeredAll = scoredIds.Count + pollIds.Count > 0 &&
                               scoredIds.All(byQuestion.ContainsKey) && pollIds.All(byQuestion.ContainsKey);
            bool votedAll = pollIds.Count > 0 && pollIds.All(byQuestion.ContainsKey);

            // Yükselen yıldız: en az 4 puanlı soru, ikinci yarının başarı oranı ilk yarıdan yüksek
            bool rising = false;
            if (scoredIds.Count >= 4)
            {
                int half = scoredIds.Count / 2;
                double first = correctFlags.Take(half).Count(c => c) / (double)half;
                double second = correctFlags.Skip(half).Count(c => c) / (double)(scoredIds.Count - half);
                rising = second > first;
            }

            stats[p.Id] = (correctFlags.Count(c => c),
                           correctTimes.Count > 0 ? correctTimes.Average() : null,
                           StreakCalculator.Calculate(correctFlags).Best,
                           answeredAll, votedAll, rising);
        }

        // "En" rozetleri (hız, seri) sadece en az 2 öğrenci varsa anlamlı; eşitlikte hepsi alır
        double? fastest = stats.Values.Where(s => s.AvgCorrectMs != null).Select(s => s.AvgCorrectMs).Min();
        int longest = stats.Values.Select(s => s.BestStreak).DefaultIfEmpty(0).Max();

        foreach (var p in participants)
        {
            var s = stats[p.Id];
            var list = result[p.Id];
            if (scoredIds.Count >= 2 && s.Correct == scoredIds.Count)
                list.Add(PerfectScore);
            if (participants.Count >= 2 && fastest != null && s.AvgCorrectMs != null && Math.Abs(s.AvgCorrectMs.Value - fastest.Value) < 0.5)
                list.Add(FastFinger);
            if (participants.Count >= 2 && longest >= StreakCalculator.ShowFrom && s.BestStreak == longest)
                list.Add(StreakMaster);
            if (s.AnsweredAll)
                list.Add(NeverGaveUp);
            if (s.Rising)
                list.Add(RisingStar);
            if (s.VotedAll)
                list.Add(OpinionLeader);
            if (p.TeamNo != null && winningTeams.Contains(p.TeamNo.Value))
                list.Add(TeamSpirit);
        }
        return result;
    }
}
