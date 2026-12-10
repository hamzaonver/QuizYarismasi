using QuizArena.Business.Dtos;
using QuizArena.Entities.Enums;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Integration;

// v1.2: Bilgi kartı, yazılı cevap, resim adresi ve takım modu (servis + gerçek veritabanı)
public class V12FeatureTests
{
    // Sorular: 1) Bilgi kartı  2) Yazılı cevap (Ankara / Ankara şehri)  3) Çoktan seçmeli (doğru: B)
    private static async Task<(int Teacher, int Ali, int Ayse, int SessionId, int QuizId)> OturumAsync(TestDatabase db, bool start = true, int teams = 0)
    {
        int teacher = await db.RegisterAsync("Test Ogretmen", UserRole.Teacher);
        int ali = await db.RegisterAsync("Ali Veli", UserRole.Student);
        int ayse = await db.RegisterAsync("Ayse Kaya", UserRole.Student);
        var quiz = await db.Services().Quiz.CreateAsync(teacher, new QuizInputDto { Title = "Çeşitlilik", DefaultTimeLimitSeconds = 20 });

        var info = new QuestionInputDto { Type = QuestionType.InfoCard, Text = "Başkent yönetim merkezidir.", TimeLimitSeconds = 10, Points = 1000 };
        var typed = new QuestionInputDto { Type = QuestionType.TypeAnswer, Text = "Türkiye'nin başkenti?", TimeLimitSeconds = 20, Points = 1000 };
        typed.Options.Add(new OptionInputDto { Text = "Ankara" });
        typed.Options.Add(new OptionInputDto { Text = "Ankara şehri" });
        var mc = new QuestionInputDto { Text = "2 + 2?", TimeLimitSeconds = 20, Points = 1000, ImagePath = "/img/ornek/sekiller.png" };
        mc.Options.Add(new OptionInputDto { Text = "3" });
        mc.Options.Add(new OptionInputDto { Text = "4", IsCorrect = true });
        foreach (var q in new[] { info, typed, mc })
        {
            var added = await db.Services().Quiz.AddQuestionAsync(quiz.Data, teacher, q);
            Assert.True(added.Success, string.Join(" ", added.Errors));
        }
        Assert.True((await db.Services().Quiz.SetPublishedAsync(quiz.Data, teacher, true)).Success);

        var created = await db.Services().Session.CreateAsync(quiz.Data, teacher);
        if (teams > 0)
            Assert.True((await db.Services().Session.SetTeamCountAsync(created.Data, teacher, teams)).Success);
        string code = (await db.Services().Session.GetHostViewAsync(created.Data, teacher)).Data!.JoinCode;
        await db.Services().Session.JoinAsync(new JoinSessionDto { JoinCode = code, Nickname = "Ali" }, ali);
        await db.Services().Session.JoinAsync(new JoinSessionDto { JoinCode = code, Nickname = "Ayşe" }, ayse);
        if (start)
            await db.Services().Session.StartAsync(created.Data, teacher);
        return (teacher, ali, ayse, created.Data, quiz.Data);
    }

    [Fact]
    public async Task BilgiKarti_CevapKabulEtmez_HemenKapali()
    {
        using var db = new TestDatabase();
        var (teacher, ali, _, sessionId, _) = await OturumAsync(db);

        var answer = await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 0);
        Assert.False(answer.Success);
        Assert.Contains("bilgi kartı", answer.Errors[0]);

        var host = (await db.Services().Session.GetHostViewAsync(sessionId, teacher)).Data!;
        Assert.True(host.CurrentQuestion!.IsInfoCard);
        Assert.True(host.IsQuestionClosed);
        var student = (await db.Services().Session.GetStudentViewAsync(sessionId, ali)).Data!;
        Assert.False(student.CanUsePowerCard);
        Assert.Empty(student.CurrentQuestion!.Options);
    }

    [Fact]
    public async Task YaziliCevap_DogruCevapOgrenciyeGitmez_EslesmeCalisir()
    {
        using var db = new TestDatabase();
        var (teacher, ali, ayse, sessionId, _) = await OturumAsync(db);
        await db.Services().Session.NextQuestionAsync(sessionId, teacher); // yazılı cevap

        var view = (await db.Services().Session.GetStudentViewAsync(sessionId, ali)).Data!;
        Assert.True(view.CurrentQuestion!.IsTypeAnswer);
        Assert.Empty(view.CurrentQuestion.Options); // kabul edilen cevaplar = doğru cevap, gönderilmiyor!

        var card = await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.FiftyFifty);
        Assert.False(card.Success);
        var byOption = await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 0);
        Assert.False(byOption.Success);

        Assert.True((await db.Services().Session.SubmitTextAnswerAsync(sessionId, ali, "  ANKARA ŞEHRİ! ")).Success);
        Assert.True((await db.Services().Session.SubmitTextAnswerAsync(sessionId, ayse, "İzmir")).Success);

        using var ctx = db.NewContext();
        var answers = ctx.ParticipantAnswers.OrderBy(a => a.Id).ToList();
        Assert.True(answers[0].IsCorrect);
        Assert.True(answers[0].PointsAwarded > 0);
        Assert.Equal("ANKARA ŞEHRİ!", answers[0].AnswerText);
        Assert.False(answers[1].IsCorrect);
        Assert.Null(answers[1].SelectedOptionId);

        var host = (await db.Services().Session.GetHostViewAsync(sessionId, teacher)).Data!;
        Assert.True(host.IsQuestionClosed);
        Assert.Equal(new[] { "Ankara", "Ankara şehri" }, host.AcceptedAnswers.ToArray());
        Assert.Contains(host.TopTypedAnswers, t => t.Text == "İzmir" && !t.IsCorrect);
    }

    [Fact]
    public async Task YaziliCevap_BosVeyaCokUzunReddedilir()
    {
        using var db = new TestDatabase();
        var (teacher, ali, _, sessionId, _) = await OturumAsync(db);
        await db.Services().Session.NextQuestionAsync(sessionId, teacher);

        Assert.False((await db.Services().Session.SubmitTextAnswerAsync(sessionId, ali, "   ")).Success);
        Assert.False((await db.Services().Session.SubmitTextAnswerAsync(sessionId, ali, new string('a', 101))).Success);
    }

    [Fact]
    public async Task Resim_AdresiKaydedilir_UydurmaAdresReddedilir()
    {
        using var db = new TestDatabase();
        var (teacher, _, _, _, quizId) = await OturumAsync(db, start: false);

        using (var ctx = db.NewContext())
            Assert.Equal("/img/ornek/sekiller.png", ctx.Questions.Single(q => q.OrderNo == 3).ImagePath);

        var copy = await db.Services().Quiz.DuplicateAsync(quizId, teacher);
        Assert.True(copy.Success);
        var bad = new QuestionInputDto { Text = "Kötü", TimeLimitSeconds = 20, Points = 1000, ImagePath = "/../../appsettings.json" };
        bad.Options.Add(new OptionInputDto { Text = "a", IsCorrect = true });
        bad.Options.Add(new OptionInputDto { Text = "b" });
        var result = await db.Services().Quiz.AddQuestionAsync(copy.Data, teacher, bad);
        Assert.False(result.Success);
        Assert.Contains("Geçersiz resim.", result.Errors);
    }

    [Fact]
    public async Task Takim_Dagitim_VeBasladiktanSonraDegismez()
    {
        using var db = new TestDatabase();
        var (teacher, ali, ayse, sessionId, _) = await OturumAsync(db, start: false, teams: 2);

        using (var ctx = db.NewContext())
        {
            var teams = ctx.Participants.OrderBy(p => p.Id).Select(p => p.TeamNo).ToArray();
            Assert.Equal(new int?[] { 1, 2 }, teams); // en az kişili takıma
        }

        var bad = await db.Services().Session.SetTeamCountAsync(sessionId, teacher, 5);
        Assert.False(bad.Success);

        await db.Services().Session.StartAsync(sessionId, teacher);
        var late = await db.Services().Session.SetTeamCountAsync(sessionId, teacher, 3);
        Assert.False(late.Success);

        var view = (await db.Services().Session.GetStudentViewAsync(sessionId, ayse)).Data!;
        Assert.Equal(2, view.MyTeamNo);
        Assert.Equal(2, view.Teams.Count);
    }
}
