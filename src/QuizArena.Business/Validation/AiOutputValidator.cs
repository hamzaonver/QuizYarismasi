using QuizArena.Business.Common;
using System.Text.Json;
using QuizArena.Business.Dtos;

namespace QuizArena.Business.Validation;

// Hafta 10: Yapay zekâ çıktısını ayrıştırma ve doğrulama.
// AI çıktısına körü körüne güvenmiyorum: her soru buradaki kontrollerden geçmek zorunda.
// Geçemeyen soru atılıyor ve nedeni öğretmene gösteriliyor.
public static class AiOutputValidator
{
    // 1) AYRIŞTIRMA: Modelin yazdığı metinden JSON'u bulup sorulara çevirir.
    // Bozuk/eksik soruları atlar ve nedenini warnings listesine yazar.
    public static List<GeneratedQuestionDto>? Parse(string aiText, List<string> warnings)
    {
        string? json = ExtractJson(aiText);
        if (json == null)
        {
            warnings.Add("Yapay zekâ cevabında JSON bulunamadı.");
            return null;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            warnings.Add("Yapay zekâ cevabı geçerli bir JSON değil.");
            return null;
        }

        using (document)
        {
            // Beklenen: { "questions": [ ... ] }. Model direkt dizi döndürürse onu da kabul ediyorum.
            JsonElement list;
            if (document.RootElement.ValueKind == JsonValueKind.Array)
                list = document.RootElement;
            else if (document.RootElement.ValueKind == JsonValueKind.Object &&
                     document.RootElement.TryGetProperty("questions", out var q) && q.ValueKind == JsonValueKind.Array)
                list = q;
            else
            {
                warnings.Add("Yapay zekâ cevabında \"questions\" listesi yok.");
                return null;
            }

            var result = new List<GeneratedQuestionDto>();
            int no = 0;
            foreach (var item in list.EnumerateArray())
            {
                no++;
                string? error = ReadQuestion(item, out var question);
                if (error != null)
                    warnings.Add($"{no}. soru elendi: {error}");
                else
                    result.Add(question!);
            }
            return result;
        }
    }

    // Tek bir soruyu JSON'dan okur. Hata varsa mesajını döner.
    private static string? ReadQuestion(JsonElement item, out GeneratedQuestionDto? question)
    {
        question = null;
        if (item.ValueKind != JsonValueKind.Object)
            return "biçimi hatalı.";

        if (!item.TryGetProperty("text", out var text) || text.ValueKind != JsonValueKind.String)
            return "soru metni yok.";
        if (!item.TryGetProperty("options", out var options) || options.ValueKind != JsonValueKind.Array)
            return "şıklar yok.";
        if (!item.TryGetProperty("correctIndex", out var correct))
            return "doğru şık belirtilmemiş.";

        // Model birden fazla doğru şık işaretlemişse (ör. "correctIndex": [0, 2]) soruyu kabul etmiyorum
        if (correct.ValueKind == JsonValueKind.Array)
            return "birden fazla doğru şık işaretlenmiş.";
        if (correct.ValueKind != JsonValueKind.Number || !correct.TryGetInt32(out int correctIndex))
            return "doğru şık bilgisi sayı değil.";

        var optionTexts = new List<string>();
        foreach (var option in options.EnumerateArray())
        {
            if (option.ValueKind != JsonValueKind.String)
                return "şıklardan biri metin değil.";
            optionTexts.Add(option.GetString()!.Trim());
        }

        question = new GeneratedQuestionDto
        {
            Text = text.GetString()!.Trim(),
            Options = optionTexts,
            CorrectIndex = correctIndex
        };
        return null;
    }

    // Model bazen JSON'u ```json ... ``` içine koyar ya da önüne açıklama yazar.
    // İlk "{" veya "[" ile son "}" veya "]" arasını alıyorum.
    private static string? ExtractJson(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        int start = text.IndexOfAny(new[] { '{', '[' });
        int end = text.LastIndexOfAny(new[] { '}', ']' });
        if (start < 0 || end <= start)
            return null;
        return text.Substring(start, end - start + 1);
    }

    // 2) DOĞRULAMA: Okunan soru kurallara uyuyor mu? Hata yoksa boş liste döner.
    // usedTexts: quizde zaten olan ve bu seferde kabul edilen soru metinleri (tekrar olmasın)
    public static List<string> Validate(GeneratedQuestionDto question, HashSet<string> usedTexts)
    {
        var errors = new List<string>();

        if (question.Text.Length == 0)
            errors.Add("soru metni boş");
        else if (question.Text.Length > QuizRules.QuestionTextMaxLength)
            errors.Add("soru metni çok uzun");

        if (question.Options.Count < QuizRules.MinOptions || question.Options.Count > QuizRules.MaxOptions)
            errors.Add($"şık sayısı {question.Options.Count} (2-6 olmalı)");

        if (question.Options.Any(o => o.Length == 0))
            errors.Add("boş şık var");
        if (question.Options.Any(o => o.Length > QuizRules.OptionTextMaxLength))
            errors.Add("şık metni çok uzun");

        // Aynı şık iki kez yazılmışsa iki "doğru" şık olabilir
        var lower = question.Options.Select(TextHelper.Normalize).ToList(); // Hafta 13: Türkçe harf düzeltmesi
        if (lower.Count != lower.Distinct().Count())
            errors.Add("aynı şık iki kez yazılmış");

        // "Hepsi", "Hiçbiri" gibi şıklar birden fazla doğru cevap anlamına gelebilir
        if (lower.Any(o => AiRules.ForbiddenOptions.Contains(o.TrimEnd('.'))))
            errors.Add("\"hepsi / hiçbiri\" gibi belirsiz şık var");

        // Tam olarak bir doğru şık: doğru şıkkın sırası şık listesinin içinde olmalı
        if (question.CorrectIndex < 0 || question.CorrectIndex >= question.Options.Count)
            errors.Add("doğru şık numarası geçersiz");

        if (usedTexts.Contains(TextHelper.Normalize(question.Text)))
            errors.Add("bu soru zaten var");

        return errors;
    }
}
