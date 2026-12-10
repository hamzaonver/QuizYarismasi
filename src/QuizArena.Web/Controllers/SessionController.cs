using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizArena.Business.Common;
using System.Text;
using QuizArena.Business.Analysis;
using QuizArena.Business.Services;
using QuizArena.Web.Hubs;

namespace QuizArena.Web.Controllers;

// Canlı oturum - öğretmen tarafı (Hafta 7). Sadece öğretmenler girebilir.
[Authorize(Roles = "Teacher")]
public class SessionController : Controller
{
    private readonly SessionService _sessionService;
    private readonly SessionNotifier _notifier; // Hafta 9: öğrencilere anlık haber vermek için

    public SessionController(SessionService sessionService, SessionNotifier notifier)
    {
        _sessionService = sessionService;
        _notifier = notifier;
    }

    private int TeacherId
    {
        get { return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value); }
    }

    // Öğretmenin açtığı oturumların listesi
    public async Task<IActionResult> Index()
    {
        var sessions = await _sessionService.GetTeacherSessionsAsync(TeacherId);
        return View(sessions);
    }

    // Quiz sayfasındaki "Canlı oturum başlat" butonu buraya gelir
    [HttpPost]
    public async Task<IActionResult> Create(int quizId)
    {
        var result = await _sessionService.CreateAsync(quizId, TeacherId);
        if (!result.Success)
        {
            if (result.ErrorType == ErrorType.NotFound)
                return NotFound();
            if (result.ErrorType == ErrorType.Forbidden)
                return Forbid();

            TempData["Error"] = string.Join(" ", result.Errors);
            return RedirectToAction("Details", "Quiz", new { id = quizId });
        }

        return RedirectToAction("Host", new { id = result.Data });
    }

    // Öğretmenin oturum ekranı (katılım kodu, katılımcılar, mevcut soru)
    public async Task<IActionResult> Host(int id)
    {
        var result = await _sessionService.GetHostViewAsync(id, TeacherId);
        if (!result.Success)
            return ShowError(result);

        return View(result.Data);
    }

    // Sayfa 3 saniyede bir bunu çağırıp yeni katılımcı var mı, durum değişti mi bakıyor.
    // Hafta 9: Artık asıl yol WebSocket; bu adres sadece bağlantı koparsa yedek olarak kullanılıyor.
    [HttpGet]
    public async Task<IActionResult> State(int id)
    {
        var result = await _sessionService.GetHostViewAsync(id, TeacherId);
        if (!result.Success)
            return NotFound();

        var s = result.Data!;
        return Json(new
        {
            status = s.Status.ToString(),
            currentQuestionIndex = s.CurrentQuestionIndex,
            participants = s.Participants.Select(p => p.Nickname).ToList(),
            answeredCount = s.AnsweredCount // Hafta 9
        });
    }

    [HttpPost]
    public async Task<IActionResult> Start(int id)
    {
        var result = await _sessionService.StartAsync(id, TeacherId);
        if (!result.Success)
            return ShowError(result, id);

        await _notifier.StateChangedAsync(id); // Hafta 9: öğrencilerin ekranında ilk soru açılsın

        TempData["Success"] = "Oturum başladı!";
        return RedirectToAction("Host", new { id });
    }

    // v1.2: Takım modu (bekleme salonunda). teamCount: 0 = kapalı, 2-4 takım
    [HttpPost]
    public async Task<IActionResult> SetTeams(int id, int teamCount)
    {
        var result = await _sessionService.SetTeamCountAsync(id, TeacherId, teamCount);
        if (!result.Success)
            return ShowError(result, id);

        await _notifier.StateChangedAsync(id); // bekleyen öğrenciler takımlarını görsün
        TempData["Success"] = teamCount == 0 ? "Takım modu kapatıldı." : $"Öğrenciler {teamCount} takıma dağıtıldı.";
        return RedirectToAction("Host", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Next(int id)
    {
        var result = await _sessionService.NextQuestionAsync(id, TeacherId);
        if (!result.Success)
            return ShowError(result, id);

        await _notifier.StateChangedAsync(id); // Hafta 9

        return RedirectToAction("Host", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Finish(int id)
    {
        var result = await _sessionService.FinishAsync(id, TeacherId);
        if (!result.Success)
            return ShowError(result, id);

        await _notifier.StateChangedAsync(id); // Hafta 9

        TempData["Success"] = "Oturum bitirildi.";
        return RedirectToAction("Host", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _sessionService.CancelAsync(id, TeacherId);
        if (!result.Success)
            return ShowError(result, id);

        await _notifier.StateChangedAsync(id); // Hafta 9: bekleme salonundakiler haberdar olsun

        TempData["Success"] = "Oturum iptal edildi.";
        return RedirectToAction("Details", "Quiz", new { id = result.Data });
    }

    // Kayıt yoksa 404, başkasınınsa 403, diğer hatalarda mesajla oturum sayfasına dön
    // ==================== Hafta 12: Sonuç raporu ====================

    // Bitmiş oturumun analiz sayfası (grafikler + tablolar)
    [HttpGet]
    public async Task<IActionResult> Report(int id)
    {
        var result = await _sessionService.GetReportAsync(id, TeacherId);
        if (!result.Success)
            return ShowError(result, id);
        return View(result.Data);
    }

    // Dışa aktarma: öğrenci sonuçları (CSV, Excel'de açılır)
    [HttpGet]
    public async Task<IActionResult> ExportStudents(int id)
    {
        var result = await _sessionService.GetReportAsync(id, TeacherId);
        if (!result.Success)
            return ShowError(result, id);
        return CsvFile(ReportCsvExporter.StudentsCsv(result.Data!), $"oturum-{id}-ogrenciler.csv");
    }

    // Dışa aktarma: soru analizi (CSV)
    [HttpGet]
    public async Task<IActionResult> ExportQuestions(int id)
    {
        var result = await _sessionService.GetReportAsync(id, TeacherId);
        if (!result.Success)
            return ShowError(result, id);
        return CsvFile(ReportCsvExporter.QuestionsCsv(result.Data!), $"oturum-{id}-sorular.csv");
    }

    // UTF-8 BOM ekliyorum ki Excel Türkçe harfleri doğru göstersin
    private FileContentResult CsvFile(string csv, string fileName)
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    private IActionResult ShowError(Result result, int? sessionId = null)
    {
        if (result.ErrorType == ErrorType.NotFound)
            return NotFound();
        if (result.ErrorType == ErrorType.Forbidden)
            return Forbid();

        TempData["Error"] = string.Join(" ", result.Errors);
        if (sessionId != null)
            return RedirectToAction("Host", new { id = sessionId });
        return RedirectToAction("Index");
    }
}
