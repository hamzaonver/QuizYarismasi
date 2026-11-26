using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuizArena.Business.Common;
using QuizArena.Business.Services;
using QuizArena.Web.Models;

namespace QuizArena.Web.Controllers;

// Hafta 10: Yapay zekâ ile otomatik soru üretimi. Sadece öğretmenler kullanabilir.
[Authorize(Roles = "Teacher")]
public class AiController : Controller
{
    private readonly AiQuestionService _aiService;
    private readonly QuizService _quizService;

    public AiController(AiQuestionService aiService, QuizService quizService)
    {
        _aiService = aiService;
        _quizService = quizService;
    }

    private int TeacherId
    {
        get { return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value); }
    }

    // Konu formu
    [HttpGet]
    public async Task<IActionResult> Generate(int quizId)
    {
        var quiz = await _quizService.GetDetailAsync(quizId, TeacherId);
        if (!quiz.Success)
            return quiz.ErrorType == ErrorType.NotFound ? NotFound() : Forbid();
        if (quiz.Data!.IsLocked)
        {
            TempData["Error"] = "Bu quiz bir oturumda kullanıldığı için yeni soru eklenemez. Quizi kopyalayıp kopyasına ekleyebilirsiniz.";
            return RedirectToAction("Details", "Quiz", new { id = quizId });
        }

        var model = new AiGenerateViewModel
        {
            QuizId = quizId,
            QuizTitle = quiz.Data.Title,
            TimeLimitSeconds = quiz.Data.DefaultTimeLimitSeconds,
            IsDemoMode = _aiService.IsDemoMode,
            Topic = quiz.Data.Title // konu kutusu quizin adıyla dolu gelsin
        };
        return View(model);
    }

    // Yapay zekâya gönder, sonucu önizle (henüz quize eklenmiyor)
    // Hız sınırı: her öğretmen dakikada en fazla 5 kez üretebilir (API ücretli ve sınırlı)
    [HttpPost]
    [EnableRateLimiting("ai")]
    public async Task<IActionResult> Generate(AiGenerateViewModel model)
    {
        model.IsDemoMode = _aiService.IsDemoMode;
        var quiz = await _quizService.GetDetailAsync(model.QuizId, TeacherId);
        if (!quiz.Success)
            return quiz.ErrorType == ErrorType.NotFound ? NotFound() : Forbid();
        model.QuizTitle = quiz.Data!.Title;
        model.TimeLimitSeconds = quiz.Data.DefaultTimeLimitSeconds;

        if (!ModelState.IsValid)
            return View(model);

        var result = await _aiService.GenerateAsync(model.QuizId, TeacherId, model.ToDto());
        if (!result.Success)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error);
            return View(model);
        }

        // Önceki önizleme alanları formdan gelmiş olabilir, temizleyip yenisini gösteriyorum
        ModelState.Clear();
        model.Generated = true;
        model.Warnings = result.Data!.Warnings;
        model.ReceivedCount = result.Data.ReceivedCount;
        model.Questions = result.Data.Questions.Select(q => new AiQuestionSelectViewModel
        {
            Text = q.Text,
            Options = q.Options,
            CorrectIndex = q.CorrectIndex
        }).ToList();
        return View(model);
    }

    // Öğretmenin seçtiği soruları quize ekle
    [HttpPost]
    public async Task<IActionResult> AddSelected(AiAddQuestionsViewModel model)
    {
        var selected = model.Questions.Where(q => q.Selected).ToList();
        if (selected.Count == 0)
        {
            TempData["Error"] = "Hiç soru seçmediniz, quize bir şey eklenmedi.";
            return RedirectToAction("Generate", new { quizId = model.QuizId });
        }

        int added = 0;
        var errors = new List<string>();
        foreach (var question in selected)
        {
            // Elle eklenen soruyla aynı servis ve aynı kurallar (QuizValidator) kullanılıyor
            var input = AiQuestionService.ToQuestionInput(question.ToDto(), model.TimeLimitSeconds);
            var result = await _quizService.AddQuestionAsync(model.QuizId, TeacherId, input);
            if (result.Success)
                added++;
            else if (result.ErrorType == ErrorType.NotFound)
                return NotFound();
            else if (result.ErrorType == ErrorType.Forbidden)
                return Forbid();
            else
                errors.Add($"\"{question.Text}\": {string.Join(" ", result.Errors)}");
        }

        if (added > 0)
            TempData["Success"] = $"{added} soru quize eklendi. Yayınlamadan önce gözden geçirmeyi unutmayın.";
        if (errors.Count > 0)
            TempData["Error"] = "Eklenemeyen sorular: " + string.Join(" | ", errors);

        return RedirectToAction("Details", "Quiz", new { id = model.QuizId });
    }
}
