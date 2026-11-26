using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using QuizArena.Business.Services;

namespace QuizArena.Web.Hubs;

// Hafta 9: Gerçek zamanlı bağlantı noktası (SignalR hub'ı).
// Tarayıcı /hubs/quiz adresine WebSocket ile bağlanır. WebSocket açılamazsa SignalR
// kendiliğinden başka bir yönteme (Server-Sent Events / long polling) geçer.
//
// [Authorize]: Giriş yapmamış biri bağlanamaz. Kimlik doğrulama için ayrı bir anahtar yok,
// siteye girişte oluşan oturum çerezi (cookie) bağlantıyla birlikte gönderiliyor.
[Authorize]
public class QuizHub : Hub
{
    private readonly SessionService _sessionService;

    public QuizHub(SessionService sessionService)
    {
        _sessionService = sessionService;
    }

    // Sayfa açılınca tarayıcı bunu çağırır: "Ben bu oturumun haberlerini almak istiyorum."
    // Her oturumun ayrı bir grubu var, böylece bir oturumun olayı başka oturuma gitmez.
    public async Task JoinSession(int sessionId)
    {
        int userId = int.Parse(Context.User!.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // Sahiplik kontrolü: sadece oturumu açan öğretmen ve katılan öğrenciler gruba girebilir
        bool allowed = await _sessionService.CanWatchAsync(sessionId, userId);
        if (!allowed)
            throw new HubException("Bu oturumu izleme yetkiniz yok.");

        await Groups.AddToGroupAsync(Context.ConnectionId, SessionNotifier.GroupName(sessionId));
    }
}
