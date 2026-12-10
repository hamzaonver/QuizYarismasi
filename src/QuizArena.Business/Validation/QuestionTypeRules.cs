using QuizArena.Business.Dtos;
using QuizArena.Entities.Enums;

namespace QuizArena.Business.Validation;

// v1.1: Soru türlerinin kuralları (Kahoot'taki "True or false" ve "Poll" türlerinden esinlendim).
//
//  - Doğru / Yanlış: Şıklar her zaman "Doğru" ve "Yanlış". Öğretmen sadece hangisinin doğru
//    olduğunu seçer. Formdan başka metin gelse bile burada düzeltiyorum.
//  - Anket: Doğru cevap yok, puan yok. Sınıfın fikrini sormak ya da yarışmaya mola vermek için.
//    Formdan "doğru" işaretli şık ya da puan gelse bile sıfırlıyorum.
public static class QuestionTypeRules
{
    public const string TrueText = "Doğru";
    public const string FalseText = "Yanlış";

    public static readonly QuestionType[] AllTypes =
    {
        QuestionType.MultipleChoice, QuestionType.TrueFalse, QuestionType.Poll
    };

    public static bool IsValid(QuestionType type)
    {
        return AllTypes.Contains(type);
    }

    // Puanlı mı? (Anket puansız; raporda başarıya da katılmaz)
    public static bool IsScored(QuestionType type)
    {
        return type != QuestionType.Poll;
    }

    public static string Name(QuestionType type)
    {
        return type switch
        {
            QuestionType.TrueFalse => "Doğru / Yanlış",
            QuestionType.Poll => "Anket",
            _ => "Çoktan seçmeli"
        };
    }

    public static string Icon(QuestionType type)
    {
        return type switch
        {
            QuestionType.TrueFalse => "⚖️",
            QuestionType.Poll => "📊",
            _ => "🔤"
        };
    }

    public static string Description(QuestionType type)
    {
        return type switch
        {
            QuestionType.TrueFalse => "Bir cümle yaz, öğrenci doğru mu yanlış mı karar versin. Hızlı tekrar için ideal.",
            QuestionType.Poll => "Doğru cevap ve puan yok. Sınıfın fikrini sor ya da yarışmaya mola ver.",
            _ => "2-6 şık, tek doğru cevap."
        };
    }

    // Kayıttan önce formdan gelen veriyi soru türüne göre düzeltir (yerinde değiştirir).
    // Doğrulamadan (QuizValidator) ÖNCE çağrılır.
    public static void Prepare(QuestionInputDto input)
    {
        if (input.Type == QuestionType.TrueFalse)
        {
            // Hangi kutu işaretliyse o doğru: 0 -> "Doğru", 1 -> "Yanlış". Hiçbiri değilse doğrulama hata verir.
            bool trueIsCorrect = input.Options.Count > 0 && input.Options[0].IsCorrect;
            bool falseIsCorrect = input.Options.Count > 1 && input.Options[1].IsCorrect;
            input.Options = new List<OptionInputDto>
            {
                new OptionInputDto { Text = TrueText, IsCorrect = trueIsCorrect },
                new OptionInputDto { Text = FalseText, IsCorrect = falseIsCorrect }
            };
        }
        else if (input.Type == QuestionType.Poll)
        {
            foreach (var option in input.Options)
                option.IsCorrect = false;
            input.Points = 0;
        }
    }
}
