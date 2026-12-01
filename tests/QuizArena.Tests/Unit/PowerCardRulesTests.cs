using QuizArena.Business.Validation;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Unit;

public class PowerCardRulesTests
{
    [Fact]
    public void FiftyFifty_DortSikta_IkiYanlisEler_DogruyuAsla()
    {
        var q = TestData.Session(1).Quiz.Questions[0];
        var options = q.Options.OrderBy(o => o.OrderNo).ToList();

        // Birçok katılımcı için dene: doğru şık (index 1) hiçbir zaman elenmemeli
        for (int participantId = 1; participantId <= 200; participantId++)
        {
            var hidden = PowerCardRules.GetFiftyFiftyHiddenIndexes(options, participantId, q.Id);
            Assert.Equal(2, hidden.Count);
            Assert.DoesNotContain(1, hidden);
        }
    }

    // İş kuralı: sayfa yenilenince aynı şıklar elenmeli (yoksa yenileyerek doğruyu bulabilirdi)
    [Fact]
    public void FiftyFifty_HerSeferindeAyniSonuc()
    {
        var q = TestData.Session(1).Quiz.Questions[0];
        var options = q.Options.OrderBy(o => o.OrderNo).ToList();

        var first = PowerCardRules.GetFiftyFiftyHiddenIndexes(options, 42, q.Id);
        var second = PowerCardRules.GetFiftyFiftyHiddenIndexes(options, 42, q.Id);

        Assert.Equal(first, second);
    }

    [Fact]
    public void FiftyFifty_UcSikta_BirSikEler()
    {
        var q = TestData.Session(1).Quiz.Questions[0];
        var options = q.Options.OrderBy(o => o.OrderNo).Take(3).ToList();
        Assert.Single(PowerCardRules.GetFiftyFiftyHiddenIndexes(options, 7, q.Id));
    }
}
