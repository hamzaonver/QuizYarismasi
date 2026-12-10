using QuizArena.Business.Analysis;
using QuizArena.Business.Scoring;
using QuizArena.Entities.Enums;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Unit;

// v1.1: Cevap serisi (üst üste doğru). Ek puan vermez, sadece gösterilir.
public class StreakCalculatorTests
{
    [Theory]
    [InlineData("", 0, 0)]
    [InlineData("D", 1, 1)]
    [InlineData("DDD", 3, 3)]
    [InlineData("DDY", 0, 2)]      // yanlış seriyi sıfırlar ama en uzun seri kalır
    [InlineData("DYDD", 2, 2)]
    [InlineData("DDDYDD", 2, 3)]
    [InlineData("YYY", 0, 0)]
    public void SeriHesabi(string sonuclar, int beklenenGuncel, int beklenenEnUzun)
    {
        var (current, best) = StreakCalculator.Calculate(sonuclar.Select(c => c == 'D'));
        Assert.Equal(beklenenGuncel, current);
        Assert.Equal(beklenenEnUzun, best);
    }

    [Fact]
    public void AnketSeriyiBozmaz_LiderTablosunda()
    {
        // 3 soru: 1) doğru, 2) anket, 3) doğru -> seri 2
        var s = TestData.Session(3);
        var poll = s.Quiz.Questions[1];
        poll.Type = QuestionType.Poll;
        foreach (var o in poll.Options) o.IsCorrect = false;

        var ali = TestData.Participant(s, 1, "Ali");
        TestData.Answer(ali, s.Quiz.Questions[0], 1, points: 900);
        TestData.Answer(ali, poll, 3);
        TestData.Answer(ali, s.Quiz.Questions[2], 1, points: 900);

        var row = LeaderboardBuilder.Build(s, null).Single();
        Assert.Equal(2, row.Streak);
        Assert.Equal(1800, row.Score); // seri ek puan vermiyor
    }

    [Fact]
    public void BosBirakilanSoruSeriyiBozar()
    {
        var s = TestData.Session(3);
        var ali = TestData.Participant(s, 1, "Ali");
        TestData.Answer(ali, s.Quiz.Questions[0], 1);
        // 2. soru boş
        TestData.Answer(ali, s.Quiz.Questions[2], 1);

        Assert.Equal(1, LeaderboardBuilder.Build(s, null).Single().Streak);
    }

    [Fact]
    public void AcikSoruSeriyeSayilmaz()
    {
        // Açık soru gizliyse (henüz kapanmadı) seri ona göre artmamalı, doğru cevap belli olmasın
        var s = TestData.Session(2);
        s.Status = SessionStatus.Active;
        s.CurrentQuestionIndex = 1;
        var ali = TestData.Participant(s, 1, "Ali");
        TestData.Answer(ali, s.Quiz.Questions[0], 1);
        TestData.Answer(ali, s.Quiz.Questions[1], 1);

        Assert.Equal(1, LeaderboardBuilder.Build(s, s.Quiz.Questions[1].Id).Single().Streak);
        Assert.Equal(2, LeaderboardBuilder.Build(s, null).Single().Streak);
    }

    [Fact]
    public void Rapor_AnketBasariyaKatilmaz_AyriGosterilir()
    {
        // 2 öğrenci, 3 soru (2. soru anket). Ali 2/2, Ayşe 1/2 -> sınıf başarısı %75
        var s = TestData.Session(3);
        var poll = s.Quiz.Questions[1];
        poll.Type = QuestionType.Poll;
        foreach (var o in poll.Options) o.IsCorrect = false;
        var ali = TestData.Participant(s, 1, "Ali");
        var ayse = TestData.Participant(s, 2, "Ayşe");
        TestData.Answer(ali, s.Quiz.Questions[0], 1);
        TestData.Answer(ali, poll, 2);
        TestData.Answer(ali, s.Quiz.Questions[2], 1);
        TestData.Answer(ayse, s.Quiz.Questions[0], 0);
        TestData.Answer(ayse, poll, 2);
        TestData.Answer(ayse, s.Quiz.Questions[2], 1);

        var report = SessionReportBuilder.Build(s);

        Assert.Equal(3, report.AskedQuestionCount);
        Assert.Equal(2, report.ScoredQuestionCount);
        Assert.Equal(75, report.ClassSuccessPercent);
        Assert.Equal(new[] { 1, 3 }, report.Questions.Select(q => q.No).ToArray()); // numaralar quizdeki sırayla
        var pollRow = Assert.Single(report.Polls);
        Assert.Equal(2, pollRow.No);
        Assert.Equal("Şık 2", pollRow.TopChoice);
        Assert.Equal(100, pollRow.Options[2].Percent);
        Assert.Equal(0, report.Students.Single(x => x.Nickname == "Ali").BlankCount); // anket boş sayılmıyor
    }
}
