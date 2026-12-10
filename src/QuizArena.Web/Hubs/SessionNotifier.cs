using Microsoft.AspNetCore.SignalR;
using QuizArena.Business.Dtos;
using QuizArena.Business.Scoring;

namespace QuizArena.Web.Hubs;

// Hafta 9: Olay yayını. Controller bir işlemi bitirince (öğrenci katıldı, soru değişti,
// cevap geldi...) buradaki metotları çağırır, olay o oturumdaki herkese anında gider.
//
// Gönderilen olaylar:
//   StateChanged        -> oturum başladı / soru değişti / bitti (sayfa yenilenir)
//   ParticipantsChanged -> katılımcı listesi (öğretmen ekranı)
//   AnswerCountChanged  -> kaç kişi cevapladı
//   LeaderboardChanged  -> (Hafta 11) soru kapanınca güncel lider tablosu
public class SessionNotifier
{
    private readonly IHubContext<QuizHub> _hub;
    private readonly ILogger<SessionNotifier> _logger;

    public SessionNotifier(IHubContext<QuizHub> hub, ILogger<SessionNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public static string GroupName(int sessionId)
    {
        return "oturum-" + sessionId;
    }

    public Task StateChangedAsync(int sessionId)
    {
        return SendAsync(sessionId, "StateChanged", new { sessionId });
    }

    public Task ParticipantsChangedAsync(int sessionId, List<string> nicknames)
    {
        return SendAsync(sessionId, "ParticipantsChanged", nicknames);
    }

    public Task AnswerCountChangedAsync(int sessionId, int answered, int total)
    {
        return SendAsync(sessionId, "AnswerCountChanged", new { answered, total });
    }

    // Hafta 11: Sadece sıra, takma ad ve puan gönderiliyor (kimin hangi şıkkı seçtiği gitmiyor)
    public Task LeaderboardChangedAsync(int sessionId, List<LeaderboardEntryDto> board)
    {
        var rows = board.Select(r => new { rank = r.Rank, nickname = r.Nickname, score = r.Score, streak = r.Streak, team = r.TeamNo != null ? TeamRules.Icon(r.TeamNo.Value) : null }).ToList(); // v1.1, v1.2: takım
        return SendAsync(sessionId, "LeaderboardChanged", rows);
    }

    // Bildirim gönderilemezse (ör. bağlantı sorunu) asıl işlem bozulmasın diye hatayı yakalıyorum.
    // Cevap zaten veritabanına kaydedildi; tarayıcılar yeniden bağlanınca güncel durumu alır.
    private async Task SendAsync(int sessionId, string eventName, object data)
    {
        try
        {
            await _hub.Clients.Group(GroupName(sessionId)).SendAsync(eventName, data);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Canlı bildirim gönderilemedi: {Event} (oturum {SessionId})", eventName, sessionId);
        }
    }
}
