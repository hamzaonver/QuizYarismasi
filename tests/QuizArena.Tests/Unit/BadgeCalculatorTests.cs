using QuizArena.Business.Analysis;
using QuizArena.Business.Dtos;
using QuizArena.Business.Scoring;
using QuizArena.Entities;
using QuizArena.Entities.Enums;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Unit;

// v1.2: Rozetler (puan vermez; sadece ödül)
public class BadgeCalculatorTests
{
    private static List<string> Codes(Dictionary<int, List<BadgeDto>> r, int id) => r[id].Select(b => b.Code).ToList();

    [Fact]
    public void HepsiniBilen_TamIsabet_HicPesEtmedi()
    {
        var s = TestData.Session(3);
        var q = s.Quiz.Questions;
        var ali = TestData.Participant(s, 1, "Ali");
        var ayse = TestData.Participant(s, 2, "Ayşe");
        foreach (var x in q) TestData.Answer(ali, x, 1, timeMs: 3000);
        TestData.Answer(ayse, q[0], 1, timeMs: 2000);
        TestData.Answer(ayse, q[1], 0, timeMs: 2000);
        // Ayşe 3. soruyu boş bıraktı

        var r = BadgeCalculator.Calculate(s.Participants, q, new List<Question>(), new List<int>());

        Assert.Contains("tam-isabet", Codes(r, 1));
        Assert.Contains("hic-pes-etmedi", Codes(r, 1));
        Assert.Contains("seri-ustasi", Codes(r, 1));
        Assert.DoesNotContain("tam-isabet", Codes(r, 2));
        Assert.DoesNotContain("hic-pes-etmedi", Codes(r, 2));
        Assert.Contains("hizli-parmak", Codes(r, 2)); // doğru cevaplarda ortalama 2 sn < 3 sn
    }

    [Fact]
    public void TekOgrenci_EnRozetleriAlmaz()
    {
        // "En hızlı", "en uzun seri" gibi rozetler karşılaştırma ister; tek kişide anlamsız
        var s = TestData.Session(2);
        var ali = TestData.Participant(s, 1, "Ali");
        foreach (var x in s.Quiz.Questions) TestData.Answer(ali, x, 1);

        var codes = Codes(BadgeCalculator.Calculate(s.Participants, s.Quiz.Questions, new List<Question>(), new List<int>()), 1);
        Assert.DoesNotContain("hizli-parmak", codes);
        Assert.DoesNotContain("seri-ustasi", codes);
        Assert.Contains("tam-isabet", codes);
    }

    [Fact]
    public void YukselenYildiz_IkinciYaridaDahaBasarili()
    {
        var s = TestData.Session(4);
        var q = s.Quiz.Questions;
        var ali = TestData.Participant(s, 1, "Ali");
        TestData.Answer(ali, q[0], 0); TestData.Answer(ali, q[1], 0); // ilk yarı: 0/2
        TestData.Answer(ali, q[2], 1); TestData.Answer(ali, q[3], 0); // ikinci yarı: 1/2

        Assert.Contains("yukselen-yildiz", Codes(BadgeCalculator.Calculate(s.Participants, q, new List<Question>(), new List<int>()), 1));
    }

    [Fact]
    public void AnketVeTakimRozetleri()
    {
        var s = TestData.Session(3);
        var poll = s.Quiz.Questions[2];
        poll.Type = QuestionType.Poll;
        var scored = s.Quiz.Questions.Take(2).ToList();
        var ali = TestData.Participant(s, 1, "Ali"); ali.TeamNo = 1;
        var ayse = TestData.Participant(s, 2, "Ayşe"); ayse.TeamNo = 2;
        TestData.Answer(ali, poll, 0);

        var r = BadgeCalculator.Calculate(s.Participants, scored, new List<Question> { poll }, new List<int> { 1 });
        Assert.Contains("fikir-sahibi", Codes(r, 1));
        Assert.Contains("takim-ruhu", Codes(r, 1));
        Assert.DoesNotContain("fikir-sahibi", Codes(r, 2));
        Assert.DoesNotContain("takim-ruhu", Codes(r, 2));
    }

    [Fact]
    public void Rapor_RozetVeTakimlariIcerir_BilgiKartiHesabaGirmez()
    {
        var s = TestData.Session(3);
        var info = s.Quiz.Questions[0];
        info.Type = QuestionType.InfoCard;
        info.Options.Clear();
        s.TeamCount = 2;
        var ali = TestData.Participant(s, 1, "Ali"); ali.TeamNo = 1;
        var ayse = TestData.Participant(s, 2, "Ayşe"); ayse.TeamNo = 2;
        foreach (var p in new[] { ali, ayse })
        {
            TestData.Answer(p, s.Quiz.Questions[1], 1, points: 900);
            TestData.Answer(p, s.Quiz.Questions[2], p == ali ? 1 : 0, points: p == ali ? 900 : 0);
        }

        var report = SessionReportBuilder.Build(s);

        Assert.Equal(2, report.ScoredQuestionCount);
        Assert.Equal(75, report.ClassSuccessPercent); // 4 cevaptan 3 doğru; bilgi kartı yok sayıldı
        Assert.Equal(new[] { 2, 3 }, report.Questions.Select(q => q.No).ToArray());
        Assert.Equal(2, report.Teams.Count);
        Assert.Equal(1, report.Teams[0].TeamNo);
        Assert.Contains(report.Students.Single(x => x.Nickname == "Ali").Badges, b => b.Code == "takim-ruhu");
        Assert.Equal("Kırmızı Takım", report.Students.Single(x => x.Nickname == "Ali").TeamName);
    }

    [Fact]
    public void Seri_BilgiKartiniAtlar()
    {
        var s = TestData.Session(3);
        s.Quiz.Questions[1].Type = QuestionType.InfoCard;
        var ali = TestData.Participant(s, 1, "Ali");
        TestData.Answer(ali, s.Quiz.Questions[0], 1);
        TestData.Answer(ali, s.Quiz.Questions[2], 1);
        Assert.Equal(2, LeaderboardBuilder.Build(s, null).Single().Streak);
    }
}
