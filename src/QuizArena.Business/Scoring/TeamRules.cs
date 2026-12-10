using QuizArena.Business.Dtos;
using QuizArena.Entities;

namespace QuizArena.Business.Scoring;

// v1.2: Takım modu (Kahoot'taki "Team mode"dan esinlendim).
//
// Kararlar:
//  - Takımları öğretmen değil sistem dağıtıyor: katılım sırasına göre sırayla (1, 2, 3, 1, 2, 3 ...).
//    Böylece takımlar dengeli oluyor ve "arkadaşımla aynı takım" kavgası çıkmıyor.
//  - Takım puanı TOPLAM değil ORTALAMA: 5 kişilik takım 3 kişilik takımı sırf kalabalık diye geçmesin.
//  - Bireysel lider tablosu aynen duruyor; takım tablosu ek olarak gösteriliyor.
public static class TeamRules
{
    public const int MinTeams = 2;
    public const int MaxTeams = 4;

    public static bool IsValidTeamCount(int count)
    {
        return count == 0 || (count >= MinTeams && count <= MaxTeams);
    }

    public static string Name(int teamNo)
    {
        return teamNo switch { 1 => "Kırmızı", 2 => "Mavi", 3 => "Yeşil", 4 => "Turuncu", _ => "?" } + " Takım";
    }

    public static string Icon(int teamNo)
    {
        return teamNo switch { 1 => "🔴", 2 => "🔵", 3 => "🟢", 4 => "🟠", _ => "⚪" };
    }

    // Yeni katılan öğrenci en az kişili takıma girer (eşitse numarası küçük olana)
    public static int PickTeamForNewcomer(IEnumerable<Participant> participants, int teamCount)
    {
        var counts = new int[teamCount + 1];
        foreach (var p in participants)
        {
            if (p.TeamNo != null && p.TeamNo >= 1 && p.TeamNo <= teamCount)
                counts[p.TeamNo.Value]++;
        }
        int best = 1;
        for (int t = 2; t <= teamCount; t++)
        {
            if (counts[t] < counts[best])
                best = t;
        }
        return best;
    }

    // Öğretmen takım sayısını değiştirince herkes katılım sırasına göre yeniden dağıtılır
    public static void Reassign(List<Participant> participants, int teamCount)
    {
        var ordered = participants.OrderBy(p => p.JoinedAt).ThenBy(p => p.Id).ToList();
        for (int i = 0; i < ordered.Count; i++)
            ordered[i].TeamNo = teamCount == 0 ? null : (i % teamCount) + 1;
    }

    // Takım tablosu. Puanlar bireysel lider tablosundan geliyor (açık sorunun puanı orada zaten gizli).
    public static List<TeamEntryDto> Build(QuizSession session, List<LeaderboardEntryDto> board)
    {
        var rows = new List<TeamEntryDto>();
        if (session.TeamCount == 0)
            return rows;

        for (int t = 1; t <= session.TeamCount; t++)
        {
            var memberIds = session.Participants.Where(p => p.TeamNo == t).Select(p => p.Id).ToHashSet();
            var members = board.Where(r => memberIds.Contains(r.ParticipantId)).ToList();
            rows.Add(new TeamEntryDto
            {
                TeamNo = t,
                Name = Name(t),
                Icon = Icon(t),
                MemberCount = members.Count,
                TotalScore = members.Sum(m => m.Score),
                AverageScore = members.Count == 0 ? 0 : (int)Math.Round(members.Average(m => m.Score)),
                Members = members.Select(m => m.Nickname).ToList()
            });
        }

        var ordered = rows.OrderByDescending(r => r.AverageScore).ThenByDescending(r => r.MemberCount).ToList();
        for (int i = 0; i < ordered.Count; i++)
        {
            bool same = i > 0 && ordered[i].AverageScore == ordered[i - 1].AverageScore;
            ordered[i].Rank = same ? ordered[i - 1].Rank : i + 1;
        }
        return ordered;
    }
}
