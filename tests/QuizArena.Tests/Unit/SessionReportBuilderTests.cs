using QuizArena.Business.Analysis;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Unit;

// Hafta 12: Sonuç analizi hesapları
public class SessionReportBuilderTests
{
    [Fact]
    public void BosCevaplarPaydayaDahil()
    {
        // 4 öğrenci, 1 soru: 1 doğru, 1 yanlış, 2 boş -> doğru oranı %25 (sadece cevaplayanlar sayılsa %50 olurdu)
        var s = TestData.Session(1);
        var q = s.Quiz.Questions[0];
        var a = TestData.Participant(s, 1, "A");
        var b = TestData.Participant(s, 2, "B");
        TestData.Participant(s, 3, "C");
        TestData.Participant(s, 4, "D");
        TestData.Answer(a, q, 1, points: 900);
        TestData.Answer(b, q, 2);

        var report = SessionReportBuilder.Build(s);
        var row = report.Questions[0];

        Assert.Equal(25, row.CorrectPercent);
        Assert.Equal(2, row.BlankCount);
        Assert.Equal("Zor", row.Difficulty);
        Assert.Equal(50, report.AnswerRatePercent);
    }

    [Fact]
    public void EnZorVeEnKolaySoru()
    {
        var s = TestData.Session(3);
        var qs = s.Quiz.Questions;
        var a = TestData.Participant(s, 1, "A");
        var b = TestData.Participant(s, 2, "B");
        // Soru 1: ikisi de doğru, Soru 2: ikisi de yanlış, Soru 3: biri doğru
        TestData.Answer(a, qs[0], 1); TestData.Answer(b, qs[0], 1);
        TestData.Answer(a, qs[1], 0); TestData.Answer(b, qs[1], 3);
        TestData.Answer(a, qs[2], 1); TestData.Answer(b, qs[2], 2);

        var report = SessionReportBuilder.Build(s);

        Assert.Equal(2, report.HardestQuestionNo);
        Assert.Equal(1, report.EasiestQuestionNo);
        Assert.Equal(50, report.ClassSuccessPercent); // 6 cevaptan 3 doğru
    }

    [Fact]
    public void EnCokSecilenYanlisSik_Bulunur()
    {
        var s = TestData.Session(1);
        var q = s.Quiz.Questions[0];
        for (int i = 1; i <= 4; i++)
        {
            var p = TestData.Participant(s, i, "Ö" + i);
            TestData.Answer(p, q, i <= 3 ? 2 : 1); // 3 kişi C şıkkını seçti
        }

        var row = SessionReportBuilder.Build(s).Questions[0];

        Assert.NotNull(row.CommonMistake);
        Assert.StartsWith("C)", row.CommonMistake);
    }

    [Fact]
    public void ErkenBitirilenOturum_SorulmayanSorularSayilmaz()
    {
        var s = TestData.Session(5);
        s.CurrentQuestionIndex = 1; // sadece 2 soru soruldu
        var a = TestData.Participant(s, 1, "A");
        TestData.Answer(a, s.Quiz.Questions[0], 1);
        TestData.Answer(a, s.Quiz.Questions[1], 1);

        var report = SessionReportBuilder.Build(s);

        Assert.Equal(2, report.AskedQuestionCount);
        Assert.Equal(2, report.Questions.Count);
        Assert.Equal(100, report.Students[0].SuccessPercent); // 5 değil 2 soru üzerinden
        Assert.NotEmpty(report.DataNotes);
    }

    [Fact]
    public void KimseKatilmadiysa_Cokmez()
    {
        var report = SessionReportBuilder.Build(TestData.Session(2));

        Assert.Equal(0, report.ClassSuccessPercent);
        Assert.Null(report.HardestQuestionNo);
        Assert.Equal("Veri yok", report.Questions[0].Difficulty);
        Assert.Contains(report.DataNotes, n => n.Contains("kimse katılmadı"));
    }

    [Theory]
    [InlineData(70, "Kolay")]   // sınır değer Kolay'a dahil
    [InlineData(69.9, "Orta")]
    [InlineData(40, "Orta")]
    [InlineData(39.9, "Zor")]
    public void ZorlukSinirlari(double percent, string expected)
    {
        Assert.Equal(expected, SessionReportBuilder.DifficultyLabel(percent, 10));
    }

    [Fact]
    public void BasariDagilimi_YuzdeYuzSonKutuda()
    {
        var s = TestData.Session(1);
        var a = TestData.Participant(s, 1, "A");
        TestData.Answer(a, s.Quiz.Questions[0], 1);

        var report = SessionReportBuilder.Build(s);

        Assert.Equal(new List<int> { 0, 0, 0, 0, 1 }, report.SuccessHistogram);
    }
}
