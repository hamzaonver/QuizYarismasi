using QuizArena.Business.Dtos;
using QuizArena.Business.Validation;
using QuizArena.Entities.Enums;

namespace QuizArena.Tests.Unit;

// v1.1: Soru türü kuralları (Doğru/Yanlış ve Anket)
public class QuestionTypeRulesTests
{
    private static QuestionInputDto Soru(QuestionType type, int correct, int points = 1000, params string[] options)
    {
        var dto = new QuestionInputDto { Type = type, Text = "Güneş bir yıldızdır.", TimeLimitSeconds = 20, Points = points };
        for (int i = 0; i < options.Length; i++)
            dto.Options.Add(new OptionInputDto { Text = options[i], IsCorrect = i == correct });
        return dto;
    }

    [Fact]
    public void DogruYanlis_SiklarHerZamanDogruVeYanlis()
    {
        // Formdan değiştirilmiş metin ve fazladan şık gelse bile düzeltilir
        var dto = Soru(QuestionType.TrueFalse, 1, 1000, "Hile", "Başka", "Fazla");
        QuestionTypeRules.Prepare(dto);

        Assert.Equal(2, dto.Options.Count);
        Assert.Equal("Doğru", dto.Options[0].Text);
        Assert.Equal("Yanlış", dto.Options[1].Text);
        Assert.True(dto.Options[1].IsCorrect);   // hangi kutu işaretliyse o doğru kalır
        Assert.False(dto.Options[0].IsCorrect);
        Assert.Empty(QuizValidator.ValidateQuestion(dto));
    }

    [Fact]
    public void DogruYanlis_CevapSecilmezse_Hata()
    {
        var dto = Soru(QuestionType.TrueFalse, -1, 1000, "Doğru", "Yanlış");
        QuestionTypeRules.Prepare(dto);
        Assert.Contains("Cümlenin doğru mu yanlış mı olduğunu seçmelisiniz.", QuizValidator.ValidateQuestion(dto));
    }

    [Fact]
    public void Anket_DogruCevapVePuanSifirlanir()
    {
        var dto = Soru(QuestionType.Poll, 1, 1000, "Kedi", "Köpek", "Kuş");
        QuestionTypeRules.Prepare(dto);

        Assert.False(dto.Options.Any(o => o.IsCorrect));
        Assert.Equal(0, dto.Points);
        Assert.Empty(QuizValidator.ValidateQuestion(dto));
    }

    [Fact]
    public void Anket_HazirlanmadanDogruIsaretliyse_ValidatorYakalar()
    {
        // Prepare çağrılmayı unutsa bile doğrulama ikinci güvenlik katmanı
        var dto = Soru(QuestionType.Poll, 0, 0, "Evet", "Hayır");
        Assert.Contains("Anket sorusunda doğru cevap işaretlenmez.", QuizValidator.ValidateQuestion(dto));
    }

    [Fact]
    public void Anket_EnAzIkiSik()
    {
        var dto = Soru(QuestionType.Poll, -1, 0, "Tek şık");
        QuestionTypeRules.Prepare(dto);
        Assert.Contains("En az 2 şık girilmelidir.", QuizValidator.ValidateQuestion(dto));
    }

    [Fact]
    public void UydurmaTur_Reddedilir()
    {
        var dto = Soru((QuestionType)7, 0, 1000, "A", "B");
        var errors = QuizValidator.ValidateQuestion(dto);
        Assert.Equal("Geçersiz soru türü.", Assert.Single(errors));
    }

    [Fact]
    public void CoktanSecmeli_EskisiGibiCalisir()
    {
        // Eski sorular (tür belirtilmemiş = çoktan seçmeli) etkilenmemeli
        var dto = Soru(QuestionType.MultipleChoice, 2, 1000, "A", "B", "C", "D");
        QuestionTypeRules.Prepare(dto);
        Assert.Equal(4, dto.Options.Count);
        Assert.Equal(1000, dto.Points);
        Assert.Empty(QuizValidator.ValidateQuestion(dto));
    }

    [Theory]
    [InlineData(QuestionType.MultipleChoice, true)]
    [InlineData(QuestionType.TrueFalse, true)]
    [InlineData(QuestionType.Poll, false)]
    public void SadeceAnketPuansiz(QuestionType type, bool puanli)
    {
        Assert.Equal(puanli, QuestionTypeRules.IsScored(type));
    }
}
