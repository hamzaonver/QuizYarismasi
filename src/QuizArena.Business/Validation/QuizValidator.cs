using QuizArena.Business.Common;
using QuizArena.Business.Dtos;
using QuizArena.Entities.Enums;

namespace QuizArena.Business.Validation;

// Quiz ve soru kontrolleri. Hata yoksa boş liste döner.
// Formda da kontrol var ama o atlatılabilir, asıl kontrol burada yapılıyor.
public static class QuizValidator
{
    public static List<string> ValidateQuiz(QuizInputDto input)
    {
        var errors = new List<string>();
        string title = (input.Title ?? "").Trim();

        if (title.Length < QuizRules.TitleMinLength || title.Length > QuizRules.TitleMaxLength)
            errors.Add("Quiz başlığı 3-150 karakter olmalıdır.");

        if (input.Description != null && input.Description.Trim().Length > QuizRules.DescriptionMaxLength)
            errors.Add("Açıklama en fazla 500 karakter olabilir.");

        if (input.DefaultTimeLimitSeconds < QuizRules.MinTime || input.DefaultTimeLimitSeconds > QuizRules.MaxTime)
            errors.Add("Varsayılan süre 5-300 saniye arasında olmalıdır.");

        return errors;
    }

    public static List<string> ValidateQuestion(QuestionInputDto input)
    {
        var errors = new List<string>();
        string text = (input.Text ?? "").Trim();

        // v1.1: formdan uydurma bir tür numarası gelebilir
        if (!QuestionTypeRules.IsValid(input.Type))
        {
            errors.Add("Geçersiz soru türü.");
            return errors;
        }

        if (text.Length == 0)
            errors.Add("Soru metni boş olamaz.");
        else if (text.Length > QuizRules.QuestionTextMaxLength)
            errors.Add("Soru metni en fazla 500 karakter olabilir.");

        if (input.TimeLimitSeconds < QuizRules.MinTime || input.TimeLimitSeconds > QuizRules.MaxTime)
            errors.Add("Soru süresi 5-300 saniye arasında olmalıdır.");

        if (input.Points < QuizRules.MinPoints || input.Points > QuizRules.MaxPoints)
            errors.Add("Puan 0-5000 arasında olmalıdır.");

        // v1.2: Soru resmi sadece bizim yükleme klasörümüzden olabilir (formdan başka adres gelmesin)
        if (input.ImagePath != null && !ImageRules.IsValidStoredPath(input.ImagePath))
            errors.Add("Geçersiz resim.");

        // v1.2: Bilgi kartında şık ve puan yok; şık kurallarına bakmaya gerek yok
        if (input.Type == QuestionType.InfoCard)
        {
            if (input.Points != 0)
                errors.Add("Bilgi kartı puansızdır.");
            if (GetFilledOptions(input.Options).Count > 0)
                errors.Add("Bilgi kartında şık olmaz.");
            return errors;
        }

        // Boş bırakılan şık kutularını saymıyoruz
        var filled = GetFilledOptions(input.Options);

        foreach (var option in input.Options)
        {
            if (string.IsNullOrWhiteSpace(option.Text) && option.IsCorrect)
            {
                errors.Add("Boş bir şık doğru cevap olarak işaretlenemez.");
                break;
            }
        }

        if (input.Type == QuestionType.TypeAnswer)
        {
            // v1.2: Yazılı cevapta en az 1 kabul edilen cevap olmalı
            if (filled.Count == 0)
                errors.Add("En az bir kabul edilen cevap girilmelidir.");
            if (filled.Any(o => o.Text!.Length > QuestionTypeRules.TypedAnswerMaxLength))
                errors.Add("Kabul edilen cevap en fazla 100 karakter olabilir.");
        }
        else if (filled.Count < QuizRules.MinOptions)
            errors.Add("En az 2 şık girilmelidir.");
        if (filled.Count > QuizRules.MaxOptions)
            errors.Add("En fazla 6 şık girilebilir.");

        int correctCount = filled.Count(o => o.IsCorrect);
        if (input.Type == QuestionType.Poll)
        {
            // v1.1: Ankette doğru cevap olmaz (QuestionTypeRules.Prepare zaten sıfırlıyor, yine de kontrol)
            if (correctCount > 0)
                errors.Add("Anket sorusunda doğru cevap işaretlenmez.");
            if (input.Points != 0)
                errors.Add("Anket sorusu puansızdır.");
        }
        else if (input.Type == QuestionType.TypeAnswer)
        {
            // v1.2: kabul edilen cevapların hepsi doğrudur (Prepare işaretliyor)
            if (correctCount != filled.Count)
                errors.Add("Yazılı cevap sorusunda bütün kabul edilen cevaplar doğru sayılır.");
        }
        else
        {
            if (correctCount == 0)
                errors.Add(input.Type == QuestionType.TrueFalse
                    ? "Cümlenin doğru mu yanlış mı olduğunu seçmelisiniz."
                    : "Bir doğru cevap seçilmelidir.");
            if (correctCount > 1)
                errors.Add("Sadece bir şık doğru olabilir.");
        }

        // v1.1: Doğru/Yanlış sorusunda tam iki şık olur
        if (input.Type == QuestionType.TrueFalse && filled.Count != 2)
            errors.Add("Doğru/Yanlış sorusunda sadece 'Doğru' ve 'Yanlış' şıkları olur.");

        if (filled.Any(o => o.Text!.Length > QuizRules.OptionTextMaxLength))
            errors.Add("Şık metni en fazla 200 karakter olabilir.");

        // Aynı şık iki kere yazılmış mı? (büyük/küçük harf fark etmez)
        var texts = filled.Select(o => TextHelper.Normalize(o.Text)).ToList(); // Hafta 13: Türkçe harf düzeltmesi
        if (texts.Count != texts.Distinct().Count())
            errors.Add("Aynı şık birden fazla kez girilemez.");

        return errors;
    }

    // Boş şıkları atar, dolu olanların başındaki/sonundaki boşlukları siler
    public static List<OptionInputDto> GetFilledOptions(List<OptionInputDto> options)
    {
        var result = new List<OptionInputDto>();
        foreach (var option in options)
        {
            if (!string.IsNullOrWhiteSpace(option.Text))
            {
                result.Add(new OptionInputDto { Text = option.Text.Trim(), IsCorrect = option.IsCorrect });
            }
        }
        return result;
    }
}
