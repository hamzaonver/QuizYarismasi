using QuizArena.Business.Analysis;

namespace QuizArena.Tests.Unit;

public class ReportCsvExporterTests
{
    // Güvenlik: Excel'de formül gibi çalışabilecek hücreler etkisizleştiriliyor (CSV injection)
    [Theory]
    [InlineData("=HYPERLINK(\"http://x\")")]
    [InlineData("+1+1")]
    [InlineData("@SUM(A1)")]
    public void FormulGibiBaslayanHucre_Etkisizlesir(string nickname)
    {
        Assert.StartsWith("'", ReportCsvExporter.Escape(nickname).TrimStart('"'));
    }

    [Fact]
    public void NoktaliVirgulVeTirnak_Kacirilir()
    {
        Assert.Equal("\"a;b \"\"c\"\"\"", ReportCsvExporter.Escape("a;b \"c\""));
    }

    [Fact]
    public void NormalMetin_Degismez()
    {
        Assert.Equal("Ayşe", ReportCsvExporter.Escape("Ayşe"));
    }
}
