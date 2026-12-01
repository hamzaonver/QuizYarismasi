using QuizArena.Business.Dtos;
using QuizArena.Business.Validation;

namespace QuizArena.Tests.Unit;

// Hafta 6: Soru ekleme kuralları (elle ve AI ile eklenen sorular bu kurallardan geçiyor)
public class QuizValidatorTests
{
    private static QuestionInputDto Soru(string text = "Türkiye'nin başkenti?", int time = 20, int points = 1000, int correct = 0, params string[] options)
    {
        if (options.Length == 0) options = new[] { "Ankara", "İstanbul", "İzmir" };
        var dto = new QuestionInputDto { Text = text, TimeLimitSeconds = time, Points = points };
        for (int i = 0; i < options.Length; i++)
            dto.Options.Add(new OptionInputDto { Text = options[i], IsCorrect = i == correct });
        return dto;
    }

    [Fact]
    public void GecerliSoru_HataYok()
    {
        Assert.Empty(QuizValidator.ValidateQuestion(Soru()));
    }

    [Theory]
    [InlineData(4, true)]    // alt sınırın 1 altı
    [InlineData(5, false)]   // alt sınır
    [InlineData(300, false)] // üst sınır
    [InlineData(301, true)]  // üst sınırın 1 üstü
    public void SureSinirlari(int sure, bool hataBekleniyor)
    {
        var errors = QuizValidator.ValidateQuestion(Soru(time: sure));
        Assert.Equal(hataBekleniyor, errors.Any(e => e.Contains("süresi")));
    }

    [Fact]
    public void DogruSikYok_Hata()
    {
        Assert.Contains("Bir doğru cevap seçilmelidir.", QuizValidator.ValidateQuestion(Soru(correct: -1)));
    }

    [Fact]
    public void IkiDogruSik_Hata()
    {
        var dto = Soru();
        dto.Options[1].IsCorrect = true;
        Assert.Contains("Sadece bir şık doğru olabilir.", QuizValidator.ValidateQuestion(dto));
    }

    [Fact]
    public void TekSik_Hata()
    {
        Assert.Contains("En az 2 şık girilmelidir.", QuizValidator.ValidateQuestion(Soru(options: new[] { "Tek" })));
    }

    [Fact]
    public void BosSiklarSayilmaz()
    {
        // 6 kutudan 2'si dolu: geçerli
        var errors = QuizValidator.ValidateQuestion(Soru(options: new[] { "Evet", "Hayır", "", " ", "", "" }));
        Assert.Empty(errors);
    }

    // Hafta 13'te bulunan hata: karşılaştırma bilgisayarın diline bağlıydı (ToLower()).
    // İngilizce Windows'ta "IŞIK" ile "ışık" farklı sayılıyordu.
    [Fact]
    public void AyniSik_TurkceHarflerleDeYakalanir()
    {
        var errors = QuizValidator.ValidateQuestion(Soru(options: new[] { "IŞIK", "ışık", "Ses" }));
        Assert.Contains("Aynı şık birden fazla kez girilemez.", errors);
    }
}
