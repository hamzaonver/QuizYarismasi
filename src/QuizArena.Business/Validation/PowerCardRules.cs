using QuizArena.Entities;
using QuizArena.Entities.Enums;

namespace QuizArena.Business.Validation;

// Hafta 11: Güç kartlarının adları, açıklamaları ve 50:50 hesabı
public static class PowerCardRules
{
    public static readonly PowerCardType[] AllCards =
    {
        PowerCardType.DoublePoints, PowerCardType.FiftyFifty, PowerCardType.ExtraTime
    };

    public static string Name(PowerCardType type)
    {
        return type switch
        {
            PowerCardType.DoublePoints => "2x Puan",
            PowerCardType.FiftyFifty => "50:50",
            PowerCardType.ExtraTime => "+10 sn",
            _ => "?"
        };
    }

    public static string Description(PowerCardType type)
    {
        return type switch
        {
            PowerCardType.DoublePoints => "Bu soruyu bilirsen puanın ikiye katlanır",
            PowerCardType.FiftyFifty => "İki yanlış şık elenir",
            PowerCardType.ExtraTime => "Bu soruda 10 saniye fazladan süre",
            _ => ""
        };
    }

    public static string ActiveText(PowerCardType type)
    {
        return type switch
        {
            PowerCardType.DoublePoints => "⚡ 2x Puan aktif: bilirsen puanın ikiye katlanacak!",
            PowerCardType.FiftyFifty => "✂️ 50:50 kullandın: iki yanlış şık elendi.",
            PowerCardType.ExtraTime => "⏳ +10 saniye eklendi.",
            _ => ""
        };
    }

    // 50:50: Hangi şıklar elenecek? Şıkların yarısı (4 şıkta 2, 3 şıkta 1, 6 şıkta 3) yanlışlar arasından.
    // Rastgele ama her seferinde AYNI şıklar seçilsin diye Random'a sabit bir tohum (seed) veriyorum:
    // öğrenci sayfayı yenileyince elenen şıklar değişmesin, yoksa yenileyerek doğruyu bulabilirdi.
    public static List<int> GetFiftyFiftyHiddenIndexes(List<AnswerOption> orderedOptions, int participantId, int questionId)
    {
        var wrongIndexes = new List<int>();
        for (int i = 0; i < orderedOptions.Count; i++)
        {
            if (!orderedOptions[i].IsCorrect)
                wrongIndexes.Add(i);
        }

        int removeCount = Math.Min(orderedOptions.Count / 2, wrongIndexes.Count);
        var random = new Random(participantId * 7919 + questionId);
        return wrongIndexes.OrderBy(_ => random.Next()).Take(removeCount).OrderBy(i => i).ToList();
    }
}
