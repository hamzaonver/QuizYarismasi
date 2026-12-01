using QuizArena.Business.Scoring;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Unit;

public class LeaderboardBuilderTests
{
    [Fact]
    public void PuanaGoreSiralar()
    {
        var s = TestData.Session(1);
        var q = s.Quiz.Questions[0];
        var ali = TestData.Participant(s, 1, "Ali");
        var ayse = TestData.Participant(s, 2, "Ayşe");
        TestData.Answer(ali, q, 1, points: 600);
        TestData.Answer(ayse, q, 1, points: 900);

        var board = LeaderboardBuilder.Build(s, null);

        Assert.Equal("Ayşe", board[0].Nickname);
        Assert.Equal(1, board[0].Rank);
        Assert.Equal(2, board[1].Rank);
    }

    [Fact]
    public void EsitPuandaHizliOlanOnde()
    {
        var s = TestData.Session(1);
        var q = s.Quiz.Questions[0];
        var ali = TestData.Participant(s, 1, "Ali");
        var can = TestData.Participant(s, 2, "Can");
        TestData.Answer(ali, q, 1, points: 800, timeMs: 7000);
        TestData.Answer(can, q, 1, points: 800, timeMs: 3000);

        var board = LeaderboardBuilder.Build(s, null);

        Assert.Equal("Can", board[0].Nickname);
        Assert.Equal(2, board[1].Rank);
    }

    // Sınır durumu: puan ve süre tamamen eşitse aynı sıra, sonraki kişi bir sıra atlar (1, 1, 3)
    [Fact]
    public void TamEsitlikteAyniSira_SonrakiAtlar()
    {
        var s = TestData.Session(1);
        var q = s.Quiz.Questions[0];
        var a = TestData.Participant(s, 1, "A");
        var b = TestData.Participant(s, 2, "B");
        var c = TestData.Participant(s, 3, "C");
        TestData.Answer(a, q, 1, points: 800, timeMs: 4000);
        TestData.Answer(b, q, 1, points: 800, timeMs: 4000);
        TestData.Answer(c, q, 0, points: 0, timeMs: 4000);

        var board = LeaderboardBuilder.Build(s, null);

        Assert.Equal(new[] { 1, 1, 3 }, board.Select(r => r.Rank).ToArray());
    }

    // İş kuralı: açık sorunun puanı tabloda görünmemeli (doğru cevap anlaşılmasın)
    [Fact]
    public void AcikSorununPuaniGizlenir()
    {
        var s = TestData.Session(2);
        var ali = TestData.Participant(s, 1, "Ali");
        TestData.Answer(ali, s.Quiz.Questions[0], 1, points: 500);
        TestData.Answer(ali, s.Quiz.Questions[1], 1, points: 900);

        var board = LeaderboardBuilder.Build(s, hiddenQuestionId: s.Quiz.Questions[1].Id);

        Assert.Equal(500, board[0].Score);
        Assert.Equal(1, board[0].CorrectCount);
    }

    [Fact]
    public void KatilimciYoksa_BosListe()
    {
        var board = LeaderboardBuilder.Build(TestData.Session(1), null);
        Assert.Empty(board);
    }
}
