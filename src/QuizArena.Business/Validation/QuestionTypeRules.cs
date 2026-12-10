using QuizArena.Business.Common;
using QuizArena.Business.Dtos;
using QuizArena.Entities.Enums;

namespace QuizArena.Business.Validation;

// v1.1: Soru türlerinin kuralları (Kahoot'taki "True or false" ve "Poll" türlerinden esinlendim).
//
//  - Doğru / Yanlış: Şıklar her zaman "Doğru" ve "Yanlış". Öğretmen sadece hangisinin doğru
//    olduğunu seçer. Formdan başka metin gelse bile burada düzeltiyorum.
//  - Anket: Doğru cevap yok, puan yok. Sınıfın fikrini sormak ya da yarışmaya mola vermek için.
//    Formdan "doğru" işaretli şık ya da puan gelse bile sıfırlıyorum.
//  - v1.2 Bilgi kartı: Soru değil; sorular arasında kısa bir açıklama/ipucu ekranı. Şık ve puan yok.
//  - v1.2 Yazılı cevap: Öğrenci şık seçmez, cevabı yazar. Şık kutuları "kabul edilen cevaplar"
//    olarak kullanılıyor (ör. "Ankara", "Ankara şehri"); hepsi doğru sayılır.
public static class QuestionTypeRules
{
    public const string TrueText = "Doğru";
    public const string FalseText = "Yanlış";

    public static readonly QuestionType[] AllTypes =
    {
        QuestionType.MultipleChoice, QuestionType.TrueFalse, QuestionType.TypeAnswer, QuestionType.Poll, QuestionType.InfoCard
    };

    // v1.2: Yazılı cevabın en fazla uzunluğu
    public const int TypedAnswerMaxLength = 100;

    public static bool IsValid(QuestionType type)
    {
        return AllTypes.Contains(type);
    }

    // Puanlı mı? (Anket ve bilgi kartı puansız; raporda başarıya da katılmaz)
    public static bool IsScored(QuestionType type)
    {
        return type != QuestionType.Poll && type != QuestionType.InfoCard;
    }

    // v1.2: Öğrenci bu soruya cevap veriyor mu? (bilgi kartında cevap yok)
    public static bool NeedsAnswer(QuestionType type)
    {
        return type != QuestionType.InfoCard;
    }

    public static string Name(QuestionType type)
    {
        return type switch
        {
            QuestionType.TrueFalse => "Doğru / Yanlış",
            QuestionType.Poll => "Anket",
            QuestionType.InfoCard => "Bilgi kartı",
            QuestionType.TypeAnswer => "Yazılı cevap",
            _ => "Çoktan seçmeli"
        };
    }

    public static string Icon(QuestionType type)
    {
        return type switch
        {
            QuestionType.TrueFalse => "⚖️",
            QuestionType.Poll => "📊",
            QuestionType.InfoCard => "📖",
            QuestionType.TypeAnswer => "✍️",
            _ => "🔤"
        };
    }

    public static string Description(QuestionType type)
    {
        return type switch
        {
            QuestionType.TrueFalse => "Bir cümle yaz, öğrenci doğru mu yanlış mı karar versin. Hızlı tekrar için ideal.",
            QuestionType.Poll => "Doğru cevap ve puan yok. Sınıfın fikrini sor ya da yarışmaya mola ver.",
            QuestionType.InfoCard => "Soru değil: sorular arasında kısa bilgi ya da ipucu göster.",
            QuestionType.TypeAnswer => "Öğrenci cevabı yazar. Kabul edilen cevapları yaz (büyük/küçük harf fark etmez).",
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
        else if (input.Type == QuestionType.InfoCard)
        {
            // v1.2: bilgi kartında şık ve puan yok
            input.Options = new List<OptionInputDto>();
            input.Points = 0;
        }
        else if (input.Type == QuestionType.TypeAnswer)
        {
            // v1.2: yazılan her kabul edilen cevap doğrudur (boş kutular sayılmaz)
            foreach (var option in input.Options)
                option.IsCorrect = !string.IsNullOrWhiteSpace(option.Text);
        }
    }

    // v1.2: Yazılı cevabı karşılaştırmak için sadeleştirir:
    // Türkçe küçük harf, baştaki/sondaki boşluk ve noktalama silinir, aradaki çoklu boşluk teke iner.
    // "  ANKARA! " -> "ankara"
    public static string NormalizeTyped(string? text)
    {
        string s = TextHelper.Normalize(text);
        s = s.Trim('.', ',', '!', '?', ';', ':', '"', '\'', ' ');
        while (s.Contains("  "))
            s = s.Replace("  ", " ");
        return s;
    }

    // v1.2: Öğrencinin yazdığı cevap kabul edilen cevaplardan biriyle eşleşiyor mu?
    // Eşleşirse o cevabın sırasını (0'dan) döndürür, eşleşmezse -1.
    public static int MatchTypedAnswer(string? typed, IList<string> acceptedAnswers)
    {
        string mine = NormalizeTyped(typed);
        if (mine.Length == 0)
            return -1;
        for (int i = 0; i < acceptedAnswers.Count; i++)
        {
            if (NormalizeTyped(acceptedAnswers[i]) == mine)
                return i;
        }
        return -1;
    }
}
