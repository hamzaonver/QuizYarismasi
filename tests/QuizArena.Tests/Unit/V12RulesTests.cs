using QuizArena.Business.Common;
using QuizArena.Business.Dtos;
using QuizArena.Business.Scoring;
using QuizArena.Business.Validation;
using QuizArena.Entities;
using QuizArena.Entities.Enums;

namespace QuizArena.Tests.Unit;

// v1.2: Yazılı cevap, bilgi kartı, resim, takma ad ve takım kuralları
public class V12RulesTests
{
    // ---------- Yazılı cevap ----------
    [Theory]
    [InlineData("  ANKARA! ", "ankara")]
    [InlineData("İSTANBUL", "istanbul")]   // Türkçe İ (Hafta 13 hatası burada da önemli)
    [InlineData("ankara   şehri.", "ankara şehri")]
    [InlineData("", "")]
    public void YaziliCevap_Sadelestirme(string yazilan, string beklenen)
    {
        Assert.Equal(beklenen, QuestionTypeRules.NormalizeTyped(yazilan));
    }

    [Theory]
    [InlineData("Ankara", 0)]
    [InlineData("ankara şehri", 1)]
    [InlineData("  ANKARA!", 0)]
    [InlineData("İzmir", -1)]
    [InlineData("   ", -1)]       // boş cevap hiçbir şeyle eşleşmez
    [InlineData("Ankar", -1)]     // yarım cevap kabul edilmez
    public void YaziliCevap_Eslestirme(string yazilan, int beklenen)
    {
        var kabul = new List<string> { "Ankara", "Ankara şehri" };
        Assert.Equal(beklenen, QuestionTypeRules.MatchTypedAnswer(yazilan, kabul));
    }

    [Fact]
    public void YaziliCevap_BosOlmayanCevaplarinHepsiDogruSayilir()
    {
        var dto = new QuestionInputDto { Type = QuestionType.TypeAnswer, Text = "Başkent?", TimeLimitSeconds = 20, Points = 1000 };
        dto.Options.Add(new OptionInputDto { Text = "Ankara" });
        dto.Options.Add(new OptionInputDto { Text = "" });
        dto.Options.Add(new OptionInputDto { Text = "Ankara şehri" });
        QuestionTypeRules.Prepare(dto);

        Assert.True(dto.Options[0].IsCorrect);
        Assert.False(dto.Options[1].IsCorrect); // boş kutu doğru işaretlenmez
        Assert.True(dto.Options[2].IsCorrect);
        Assert.Empty(QuizValidator.ValidateQuestion(dto)); // tek "cevap" bile olabilir (2 şık kuralı yok)
    }

    [Fact]
    public void YaziliCevap_KabulEdilenCevapYoksa_Hata()
    {
        var dto = new QuestionInputDto { Type = QuestionType.TypeAnswer, Text = "Başkent?", TimeLimitSeconds = 20, Points = 1000 };
        QuestionTypeRules.Prepare(dto);
        Assert.Contains("En az bir kabul edilen cevap girilmelidir.", QuizValidator.ValidateQuestion(dto));
    }

    // ---------- Bilgi kartı ----------
    [Fact]
    public void BilgiKarti_SikVePuanTemizlenir()
    {
        var dto = new QuestionInputDto { Type = QuestionType.InfoCard, Text = "Bilgi", TimeLimitSeconds = 10, Points = 1000 };
        dto.Options.Add(new OptionInputDto { Text = "Fazla", IsCorrect = true });
        QuestionTypeRules.Prepare(dto);

        Assert.Empty(dto.Options);
        Assert.Equal(0, dto.Points);
        Assert.Empty(QuizValidator.ValidateQuestion(dto));
        Assert.False(QuestionTypeRules.IsScored(QuestionType.InfoCard));
        Assert.False(QuestionTypeRules.NeedsAnswer(QuestionType.InfoCard));
    }

    [Fact]
    public void BilgiKarti_HazirlanmadanSikVarsa_ValidatorYakalar()
    {
        var dto = new QuestionInputDto { Type = QuestionType.InfoCard, Text = "Bilgi", TimeLimitSeconds = 10, Points = 0 };
        dto.Options.Add(new OptionInputDto { Text = "Fazla" });
        Assert.Contains("Bilgi kartında şık olmaz.", QuizValidator.ValidateQuestion(dto));
    }

    // ---------- Resim ----------
    [Fact]
    public void Resim_IlkBaytlardanTurBulunur()
    {
        Assert.Equal(".png", ImageRules.DetectExtension(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));
        Assert.Equal(".jpg", ImageRules.DetectExtension(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));
        Assert.Equal(".gif", ImageRules.DetectExtension(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 }));
        Assert.Equal(".webp", ImageRules.DetectExtension(new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 }));
        // Adı .png olsa bile içi metinse resim sayılmaz; SVG de kabul edilmez (içine script yazılabilir)
        Assert.Null(ImageRules.DetectExtension(System.Text.Encoding.ASCII.GetBytes("<script>al")));
        Assert.Null(ImageRules.DetectExtension(System.Text.Encoding.ASCII.GetBytes("<svg xmlns=")));
    }

    [Fact]
    public void Resim_BoyutSiniri()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        Assert.Null(ImageRules.Validate(ImageRules.MaxBytes, png));
        Assert.Equal("Resim en fazla 2 MB olabilir.", ImageRules.Validate(ImageRules.MaxBytes + 1, png));
        Assert.Equal("Resim dosyası boş.", ImageRules.Validate(0, png));
    }

    [Theory]
    [InlineData("/uploads/sorular/0123456789abcdef0123456789abcdef.png", true)]
    [InlineData("/img/ornek/sekiller.png", true)]
    [InlineData("/uploads/sorular/../../appsettings.json", false)]
    [InlineData("https://kotu-site.com/a.png", false)]
    [InlineData("/uploads/sorular/abc.png", false)]
    [InlineData("/uploads/sorular/0123456789abcdef0123456789abcdef.svg", false)]
    public void Resim_SadeceBizimUrettigimizAdresler(string path, bool gecerli)
    {
        Assert.Equal(gecerli, ImageRules.IsValidStoredPath(path));
    }

    [Fact]
    public void Resim_YeniAdTahminEdilemezVeGecerli()
    {
        string a = ImageRules.NewStoredPath(".png");
        string b = ImageRules.NewStoredPath(".png");
        Assert.True(a != b);
        Assert.True(ImageRules.IsValidStoredPath(a));
    }

    // ---------- Takma ad ----------
    [Fact]
    public void TakmaAd_ButunKombinasyonlarKuralaUygun()
    {
        foreach (var adj in NicknameGenerator.Adjectives)
            foreach (var animal in NicknameGenerator.Animals)
            {
                string name = adj + " " + animal;
                Assert.InRange(name.Length, SessionRules.NicknameMinLength, SessionRules.NicknameMaxLength);
            }
        Assert.Contains(" ", NicknameGenerator.Suggest(new Random(1)));
    }

    // ---------- Takım ----------
    private static Participant P(int id, int? team = null) =>
        new Participant { Id = id, Nickname = "K" + id, TeamNo = team, JoinedAt = DateTime.UtcNow.AddSeconds(id) };

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    public void Takim_SayisiKurali(int sayi, bool gecerli)
    {
        Assert.Equal(gecerli, TeamRules.IsValidTeamCount(sayi));
    }

    [Fact]
    public void Takim_YeniGelenEnAzKisiliTakima()
    {
        var list = new List<Participant> { P(1, 1), P(2, 2), P(3, 1) };
        Assert.Equal(2, TeamRules.PickTeamForNewcomer(list, 2));
        Assert.Equal(3, TeamRules.PickTeamForNewcomer(list, 3));
    }

    [Fact]
    public void Takim_YenidenDagitimKatilimSirasiyla()
    {
        var list = new List<Participant> { P(3), P(1), P(2), P(4), P(5) };
        TeamRules.Reassign(list, 2);
        Assert.Equal(new int?[] { 1, 2, 1, 2, 1 }, list.OrderBy(p => p.Id).Select(p => p.TeamNo).ToArray());
        TeamRules.Reassign(list, 0);
        Assert.False(list.Any(p => p.TeamNo != null)); // takım modu kapanınca herkesin takımı silinir
    }

    [Fact]
    public void Takim_PuaniOrtalama_KalabalikTakimAvantajliDegil()
    {
        // Kırmızı: 3 kişi (100+100+100), Mavi: 1 kişi (250). Toplamda Kırmızı önde ama ortalamada Mavi birinci.
        var s = new QuizSession { TeamCount = 2 };
        var ps = new[] { P(1, 1), P(2, 1), P(3, 1), P(4, 2) };
        s.Participants.AddRange(ps);
        var board = new List<LeaderboardEntryDto>
        {
            new() { ParticipantId = 1, Nickname = "K1", Score = 100 }, new() { ParticipantId = 2, Nickname = "K2", Score = 100 },
            new() { ParticipantId = 3, Nickname = "K3", Score = 100 }, new() { ParticipantId = 4, Nickname = "K4", Score = 250 }
        };
        var teams = TeamRules.Build(s, board);
        Assert.Equal(2, teams[0].TeamNo);
        Assert.Equal(250, teams[0].AverageScore);
        Assert.Equal(300, teams[1].TotalScore);
        Assert.Equal(2, teams[1].Rank);
    }
}
