using QuizArena.Business.Ai;
using QuizArena.Business.Common;
using QuizArena.Business.Dtos;
using QuizArena.Business.Validation;
using QuizArena.Data.Repositories;

namespace QuizArena.Business.Services;

// Hafta 10: Yapay zekâ ile otomatik soru üretimi.
// Akış: konu + istem -> yapay zekâ -> JSON'u ayrıştır -> her soruyu doğrula -> öğretmene önizleme.
// Sorular quize hemen EKLENMİYOR; öğretmen önizlemede seçtiklerini ekliyor (insan onayı).
public class AiQuestionService
{
    private readonly IAiClient _ai;
    private readonly IQuizRepository _quizRepository;

    public AiQuestionService(IAiClient ai, IQuizRepository quizRepository)
    {
        _ai = ai;
        _quizRepository = quizRepository;
    }

    // Anahtar yoksa demo modunda çalışıyoruz (ekranda belirtmek için)
    public bool IsDemoMode => _ai.IsDemo;

    public async Task<Result<AiGenerateResultDto>> GenerateAsync(int quizId, int teacherId, AiGenerateInputDto input)
    {
        // Sahiplik ve kilit kontrolü (Hafta 6'daki kurallarla aynı)
        var quiz = await _quizRepository.GetWithQuestionsAsync(quizId);
        if (quiz == null)
            return Result<AiGenerateResultDto>.Fail("Quiz bulunamadı.", ErrorType.NotFound);
        if (quiz.TeacherId != teacherId)
            return Result<AiGenerateResultDto>.Fail("Bu quiz size ait değil.", ErrorType.Forbidden);
        if (await _quizRepository.IsUsedInSessionAsync(quizId))
            return Result<AiGenerateResultDto>.Fail(QuizRules.LockedMessage);

        // Formdan gelen bilgileri kontrol et
        var errors = ValidateInput(input);
        if (errors.Count > 0)
            return Result<AiGenerateResultDto>.Fail(errors);

        int room = QuizRules.MaxQuestions - quiz.Questions.Count;
        if (room <= 0)
            return Result<AiGenerateResultDto>.Fail("Bu quizde zaten 50 soru var, yeni soru eklenemez.");

        // 1) İstemi hazırla ve yapay zekâya gönder
        input.Topic = AiPromptBuilder.CleanTopic(input.Topic);
        var response = await _ai.CompleteAsync(AiPromptBuilder.SystemPrompt, AiPromptBuilder.BuildUserPrompt(input));
        if (!response.Success)
            return Result<AiGenerateResultDto>.Fail(response.Errors); // zaman aşımı, yanlış anahtar ...

        // 2) Cevabı ayrıştır
        var result = new AiGenerateResultDto { IsDemo = _ai.IsDemo };
        var parsed = AiOutputValidator.Parse(response.Data!, result.Warnings);
        if (parsed == null || parsed.Count == 0)
        {
            var fail = new List<string> { "Yapay zekâ kullanılabilir bir soru üretemedi. Konuyu biraz değiştirip tekrar deneyin." };
            fail.AddRange(result.Warnings);
            return Result<AiGenerateResultDto>.Fail(fail);
        }
        result.ReceivedCount = parsed.Count + result.Warnings.Count;

        // 3) Her soruyu doğrula. Quizde zaten olan sorular da tekrar sayılıyor.
        var usedTexts = new HashSet<string>(quiz.Questions.Select(q => q.Text.Trim().ToLowerInvariant()));
        int no = 0;
        foreach (var question in parsed)
        {
            no++;
            var questionErrors = AiOutputValidator.Validate(question, usedTexts);
            if (questionErrors.Count > 0)
            {
                result.Warnings.Add($"\"{Shorten(question.Text)}\" elendi: {string.Join(", ", questionErrors)}.");
                continue;
            }

            // İstenenden fazla gelirse fazlasını alma
            if (result.Questions.Count >= input.Count || result.Questions.Count >= room)
                break;

            usedTexts.Add(question.Text.ToLowerInvariant());
            result.Questions.Add(question);
        }

        if (result.Questions.Count == 0)
        {
            var fail = new List<string> { "Yapay zekânın ürettiği soruların hiçbiri kontrollerden geçemedi." };
            fail.AddRange(result.Warnings);
            return Result<AiGenerateResultDto>.Fail(fail);
        }

        return Result<AiGenerateResultDto>.Ok(result);
    }

    // Öğretmenin seçtiği soruyu quizin normal soru biçimine çevirir.
    // Ekleme işini QuizService.AddQuestionAsync yapıyor, yani elle eklenen soruyla AYNI
    // kurallardan bir kez daha geçiyor (önizleme sayfasındaki gizli alanlar değiştirilmiş olabilir).
    public static QuestionInputDto ToQuestionInput(GeneratedQuestionDto question, int timeLimitSeconds)
    {
        var input = new QuestionInputDto
        {
            Text = question.Text,
            TimeLimitSeconds = timeLimitSeconds,
            Points = 1000
        };
        for (int i = 0; i < question.Options.Count; i++)
        {
            input.Options.Add(new OptionInputDto { Text = question.Options[i], IsCorrect = i == question.CorrectIndex });
        }
        return input;
    }

    private List<string> ValidateInput(AiGenerateInputDto input)
    {
        var errors = new List<string>();
        string topic = AiPromptBuilder.CleanTopic(input.Topic);
        if (topic.Length < AiRules.TopicMinLength || topic.Length > AiRules.TopicMaxLength)
            errors.Add("Konu 3-100 karakter olmalıdır.");
        if (input.Count < AiRules.MinCount || input.Count > AiRules.MaxCount)
            errors.Add("Bir seferde 1-10 soru üretilebilir.");
        if (input.GradeLevel < AiRules.MinGrade || input.GradeLevel > AiRules.MaxGrade)
            errors.Add("Sınıf düzeyi 1-12 arasında olmalıdır.");
        if (!AiRules.Difficulties.Contains(input.Difficulty))
            errors.Add("Zorluk Kolay, Orta ya da Zor olmalıdır.");
        return errors;
    }

    private static string Shorten(string text)
    {
        return text.Length <= 40 ? text : text.Substring(0, 40) + "…";
    }
}
