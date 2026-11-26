using System.ComponentModel.DataAnnotations;
using QuizArena.Business.Dtos;

namespace QuizArena.Web.Models;

// Hafta 10: "AI ile soru üret" sayfası
public class AiGenerateViewModel
{
    public int QuizId { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public int TimeLimitSeconds { get; set; } = 20; // eklenecek soruların süresi (quizin varsayılanı)
    public bool IsDemoMode { get; set; }

    [Display(Name = "Konu")]
    [Required(ErrorMessage = "Konu yazmalısınız.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Konu 3-100 karakter olmalıdır.")]
    public string Topic { get; set; } = string.Empty;

    [Display(Name = "Sınıf düzeyi")]
    [Range(1, 12, ErrorMessage = "Sınıf düzeyi 1-12 arasında olmalıdır.")]
    public int GradeLevel { get; set; } = 4;

    [Display(Name = "Zorluk")]
    public string Difficulty { get; set; } = "Orta";

    [Display(Name = "Soru sayısı")]
    [Range(1, 10, ErrorMessage = "Bir seferde 1-10 soru üretilebilir.")]
    public int Count { get; set; } = 5;

    // Üretimden sonra dolu gelir (önizleme)
    public List<AiQuestionSelectViewModel> Questions { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public int ReceivedCount { get; set; }
    public bool Generated { get; set; }

    public AiGenerateInputDto ToDto()
    {
        return new AiGenerateInputDto { Topic = Topic, GradeLevel = GradeLevel, Difficulty = Difficulty, Count = Count };
    }
}

// Önizlemedeki bir soru: öğretmen eklemek istediklerini işaretler
public class AiQuestionSelectViewModel
{
    public bool Selected { get; set; } // işaretsiz kutu formda hiç gönderilmez, o yüzden varsayılan false
    public string Text { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public int CorrectIndex { get; set; }

    public GeneratedQuestionDto ToDto()
    {
        return new GeneratedQuestionDto { Text = Text ?? "", Options = Options.Select(o => o ?? "").ToList(), CorrectIndex = CorrectIndex };
    }
}

// "Seçilenleri quize ekle" formu
public class AiAddQuestionsViewModel
{
    public int QuizId { get; set; }
    public int TimeLimitSeconds { get; set; } = 20;
    public List<AiQuestionSelectViewModel> Questions { get; set; } = new();
}
