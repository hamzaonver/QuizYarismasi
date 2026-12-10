using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuizArena.Business.Common;
using QuizArena.Business.Scoring;
using QuizArena.Business.Services;
using QuizArena.Entities.Enums;
using QuizArena.Web.Hubs;
using QuizArena.Web.Models;

namespace QuizArena.Web.Controllers;

// Öğrenci paneli ve canlı oturuma katılım (Hafta 7). Sadece öğrenciler girebilir.
[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly SessionService _sessionService;
    private readonly SessionNotifier _notifier; // Hafta 9

    public StudentController(SessionService sessionService, SessionNotifier notifier)
    {
        _sessionService = sessionService;
        _notifier = notifier;
    }

    private int StudentId
    {
        get { return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value); }
    }

    public async Task<IActionResult> Index()
    {
        var model = new StudentPanelViewModel
        {
            MySessions = await _sessionService.GetStudentSessionsAsync(StudentId)
        };

        // Takma ad kutusu öğrencinin adıyla dolu gelsin
        string name = User.Identity!.Name ?? "";
        model.Join.Nickname = name.Length > 20 ? name.Substring(0, 20) : name;

        return View(model);
    }

    // Katılım kodu formu buraya gönderilir
    [HttpPost]
    public async Task<IActionResult> Join(StudentPanelViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.MySessions = await _sessionService.GetStudentSessionsAsync(StudentId);
            return View("Index", model);
        }

        var result = await _sessionService.JoinAsync(model.Join.ToDto(), StudentId);
        if (!result.Success)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error);
            model.MySessions = await _sessionService.GetStudentSessionsAsync(StudentId);
            return View("Index", model);
        }

        // Hafta 9: Öğretmenin ekranındaki katılımcı listesi anında güncellensin
        var names = await _sessionService.GetParticipantNamesAsync(result.Data);
        await _notifier.ParticipantsChangedAsync(result.Data, names);

        return RedirectToAction("Play", new { id = result.Data });
    }

    // Öğrencinin oturum ekranı (bekleme salonu / mevcut soru / bitti)
    public async Task<IActionResult> Play(int id)
    {
        var result = await _sessionService.GetStudentViewAsync(id, StudentId);
        if (!result.Success)
        {
            if (result.ErrorType == ErrorType.NotFound)
                return NotFound();
            return Forbid();
        }

        return View(result.Data);
    }

    // Hafta 9: Öğrenci bir şıkka bastı. optionIndex: 0 = A, 1 = B ...
    // Normal bir form gönderimi; JavaScript kapalı olsa bile çalışır.
    [HttpPost]
    [EnableRateLimiting("cevap")]
    public async Task<IActionResult> Answer(int id, int optionIndex)
    {
        var result = await _sessionService.SubmitAnswerAsync(id, StudentId, optionIndex);
        if (!result.Success)
        {
            if (result.ErrorType == ErrorType.NotFound)
                return NotFound();
            if (result.ErrorType == ErrorType.Forbidden)
                return Forbid();

            TempData["Error"] = string.Join(" ", result.Errors);
            return RedirectToAction("Play", new { id });
        }

        // Öğretmen ekranında "12 / 20 kişi cevapladı" sayısı anında artsın
        await _notifier.AnswerCountChangedAsync(id, result.Data!.AnsweredCount, result.Data.ParticipantCount);

        // Hafta 11: Herkes cevapladıysa soru kapandı, lider tablosu herkesin ekranında güncellensin
        if (result.Data.QuestionClosed)
            await _notifier.LeaderboardChangedAsync(id, result.Data.Leaderboard);

        TempData["Success"] = "Cevabın kaydedildi!";
        return RedirectToAction("Play", new { id });
    }

    // v1.2: Yazılı cevap sorusu. answerText: öğrencinin yazdığı cevap
    [HttpPost]
    [EnableRateLimiting("cevap")]
    public async Task<IActionResult> AnswerText(int id, string? answerText)
    {
        var result = await _sessionService.SubmitTextAnswerAsync(id, StudentId, answerText);
        if (!result.Success)
        {
            if (result.ErrorType == ErrorType.NotFound)
                return NotFound();
            if (result.ErrorType == ErrorType.Forbidden)
                return Forbid();

            TempData["Error"] = string.Join(" ", result.Errors);
            return RedirectToAction("Play", new { id });
        }

        await _notifier.AnswerCountChangedAsync(id, result.Data!.AnsweredCount, result.Data.ParticipantCount);
        if (result.Data.QuestionClosed)
            await _notifier.LeaderboardChangedAsync(id, result.Data.Leaderboard);

        TempData["Success"] = "Cevabın kaydedildi!";
        return RedirectToAction("Play", new { id });
    }

    // v1.2: Takma ad önerisi (katılım formundaki 🎲 butonu). JSON: { nickname }
    [HttpGet]
    public IActionResult SuggestNickname()
    {
        return Json(new { nickname = NicknameGenerator.Suggest(Random.Shared) });
    }

    // Hafta 11: Güç kartı kullan (2x Puan / 50:50 / +10 sn)
    [HttpPost]
    [EnableRateLimiting("cevap")]
    public async Task<IActionResult> UsePowerCard(int id, PowerCardType cardType)
    {
        var result = await _sessionService.UsePowerCardAsync(id, StudentId, cardType);
        if (!result.Success)
        {
            if (result.ErrorType == ErrorType.NotFound)
                return NotFound();
            if (result.ErrorType == ErrorType.Forbidden)
                return Forbid();
            TempData["Error"] = string.Join(" ", result.Errors);
        }
        return RedirectToAction("Play", new { id });
    }

    // Hafta 11: Lider tablosu (JSON). Süre bitince öğrenci ekranı buradan günceller.
    [HttpGet]
    public async Task<IActionResult> Leaderboard(int id)
    {
        var result = await _sessionService.GetStudentViewAsync(id, StudentId);
        if (!result.Success)
            return NotFound();

        var s = result.Data!;
        return Json(new
        {
            myRank = s.MyRank,
            myScore = s.MyTotalScore,
            top = s.TopPlayers.Select(r => new { rank = r.Rank, nickname = r.Nickname, score = r.Score, streak = r.Streak, team = r.TeamNo != null ? TeamRules.Icon(r.TeamNo.Value) : null }), // v1.1: 🔥 seri, v1.2: takım
            teams = s.Teams.Select(t => new { rank = t.Rank, teamNo = t.TeamNo, name = t.Name, icon = t.Icon, score = t.AverageScore, members = t.MemberCount }) // v1.2
        });
    }

    // Sayfa 3 saniyede bir bunu çağırıp oturum durumu değişti mi bakıyor.
    // Hafta 9: Artık asıl yol WebSocket; bu adres bağlantı koparsa yedek olarak kullanılıyor.
    [HttpGet]
    public async Task<IActionResult> PlayState(int id)
    {
        var result = await _sessionService.GetStudentViewAsync(id, StudentId);
        if (!result.Success)
            return NotFound();

        var s = result.Data!;
        return Json(new
        {
            status = s.Status.ToString(),
            currentQuestionIndex = s.CurrentQuestionIndex,
            participantCount = s.ParticipantCount
        });
    }
}
