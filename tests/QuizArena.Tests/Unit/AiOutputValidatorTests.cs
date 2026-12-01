using QuizArena.Business.Dtos;
using QuizArena.Business.Validation;

namespace QuizArena.Tests.Unit;

// Hafta 10: Yapay zekâ çıktısının ayrıştırılması ve doğrulanması
public class AiOutputValidatorTests
{
    private const string Gecerli = "{\"questions\":[{\"text\":\"2 x 3 kaçtır?\",\"options\":[\"5\",\"6\",\"7\",\"8\"],\"correctIndex\":1}]}";

    [Fact]
    public void GecerliJson_Okunur()
    {
        var warnings = new List<string>();
        var list = AiOutputValidator.Parse(Gecerli, warnings);

        Assert.NotNull(list);
        var q = Assert.Single(list!);
        Assert.Equal("2 x 3 kaçtır?", q.Text);
        Assert.Equal(1, q.CorrectIndex);
        Assert.Empty(warnings);
    }

    [Fact]
    public void KodBlogunaSarilmisVeAciklamaliCevap_YineOkunur()
    {
        var warnings = new List<string>();
        var list = AiOutputValidator.Parse("İşte sorular:\n```json\n" + Gecerli + "\n```\nİyi dersler!", warnings);
        Assert.Single(list!);
    }

    [Fact]
    public void DogrudanDizi_DeKabulEdilir()
    {
        var list = AiOutputValidator.Parse("[{\"text\":\"Soru\",\"options\":[\"a\",\"b\"],\"correctIndex\":0}]", new List<string>());
        Assert.Single(list!);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Üzgünüm, bu konuda soru üretemem.")]
    [InlineData("{ bozuk json")]
    [InlineData("{\"sorular\":[]}")]
    public void JsonYokVeyaBozuk_NullDoner(string cevap)
    {
        var warnings = new List<string>();
        var list = AiOutputValidator.Parse(cevap, warnings);
        Assert.Null(list);
        Assert.NotEmpty(warnings);
    }

    [Fact]
    public void BirdenFazlaDogruSik_Elenir()
    {
        var warnings = new List<string>();
        var list = AiOutputValidator.Parse("{\"questions\":[{\"text\":\"Çift sayı?\",\"options\":[\"2\",\"3\",\"4\",\"5\"],\"correctIndex\":[0,2]}]}", warnings);

        Assert.Empty(list!);
        Assert.Contains("birden fazla doğru şık", warnings[0]);
    }

    [Fact]
    public void EksikAlan_Elenir()
    {
        var warnings = new List<string>();
        var list = AiOutputValidator.Parse("{\"questions\":[{\"text\":\"Soru\",\"options\":[\"a\",\"b\"]}]}", warnings);
        Assert.Empty(list!);
        Assert.Contains("doğru şık belirtilmemiş", warnings[0]);
    }

    private static GeneratedQuestionDto Soru(int correct, params string[] options)
    {
        return new GeneratedQuestionDto { Text = "Bir soru", Options = options.ToList(), CorrectIndex = correct };
    }

    [Fact]
    public void KurallaraUyanSoru_HataYok()
    {
        Assert.Empty(AiOutputValidator.Validate(Soru(0, "a", "b", "c", "d"), new HashSet<string>()));
    }

    [Theory]
    [InlineData(4)]   // 4 şıklı soruda 4. index yok
    [InlineData(-1)]
    public void DogruSikNumarasiDisarida_Hata(int correct)
    {
        var errors = AiOutputValidator.Validate(Soru(correct, "a", "b", "c", "d"), new HashSet<string>());
        Assert.Contains(errors, e => e.Contains("doğru şık numarası"));
    }

    [Fact]
    public void AyniSikIkiKez_Hata()
    {
        var errors = AiOutputValidator.Validate(Soru(0, "Ankara", "ankara", "İzmir", "Bursa"), new HashSet<string>());
        Assert.Contains(errors, e => e.Contains("aynı şık"));
    }

    // Hafta 13'te bulunan hata: büyük harfle "HEPSİ" yazılınca (Türkçe İ) yakalanmıyordu.
    // ToLowerInvariant "İ" harfini küçültmüyor ("hepsİ"), listedeki "hepsi" ile eşleşmiyordu.
    [Theory]
    [InlineData("Hepsi")]
    [InlineData("HEPSİ")]
    [InlineData("Hiçbiri.")]
    [InlineData("HİÇBİRİ")]
    [InlineData("A ve B")]
    public void BelirsizSik_Hata(string belirsiz)
    {
        var errors = AiOutputValidator.Validate(Soru(0, "Kedi", "Köpek", "Kuş", belirsiz), new HashSet<string>());
        Assert.Contains(errors, e => e.Contains("hepsi / hiçbiri"));
    }

    [Fact]
    public void AyniSikTurkceBuyukKucukHarf_Yakalanir()
    {
        // "IŞIK" ile "ışık" Türkçede aynı kelime
        var errors = AiOutputValidator.Validate(Soru(0, "IŞIK", "ışık", "Ses", "Isı"), new HashSet<string>());
        Assert.Contains(errors, e => e.Contains("aynı şık"));
    }

    [Fact]
    public void QuizdeZatenOlanSoru_Hata()
    {
        var used = new HashSet<string> { "bir soru" };
        var errors = AiOutputValidator.Validate(Soru(0, "a", "b"), used);
        Assert.Contains(errors, e => e.Contains("zaten var"));
    }

    [Fact]
    public void BosSikVeTekSik_Hata()
    {
        var errors = AiOutputValidator.Validate(Soru(0, ""), new HashSet<string>());
        Assert.Contains(errors, e => e.Contains("şık sayısı"));
        Assert.Contains(errors, e => e.Contains("boş şık"));
    }
}
