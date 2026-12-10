using QuizArena.Business.Dtos;
using QuizArena.Entities.Enums;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Integration;

// v1.1: Doğru/Yanlış ve Anket sorularının servis + gerçek veritabanıyla birlikte çalışması
public class QuestionTypeTests
{
    // Sorular: 1) Doğru/Yanlış (doğru: "Doğru")  2) Anket  3) Çoktan seçmeli (doğru: B)
    private static async Task<(int Teacher, int Ali, int Ayse, int SessionId)> KarisikOturumAsync(TestDatabase db)
    {
        int teacher = await db.RegisterAsync("Test Ogretmen", UserRole.Teacher);
        int ali = await db.RegisterAsync("Ali Veli", UserRole.Student);
        int ayse = await db.RegisterAsync("Ayse Kaya", UserRole.Student);
        var quiz = await db.Services().Quiz.CreateAsync(teacher, new QuizInputDto { Title = "Karışık", DefaultTimeLimitSeconds = 20 });

        var tf = new QuestionInputDto { Type = QuestionType.TrueFalse, Text = "Su 100 derecede kaynar.", TimeLimitSeconds = 20, Points = 1000 };
        tf.Options.Add(new OptionInputDto { Text = "x", IsCorrect = true });
        tf.Options.Add(new OptionInputDto { Text = "y" });
        var poll = new QuestionInputDto { Type = QuestionType.Poll, Text = "En sevdiğin mevsim?", TimeLimitSeconds = 20, Points = 1000 };
        foreach (var m in new[] { "Yaz", "Kış", "İlkbahar" })
            poll.Options.Add(new OptionInputDto { Text = m, IsCorrect = m == "Kış" });
        var mc = new QuestionInputDto { Text = "2 + 2?", TimeLimitSeconds = 20, Points = 1000 };
        mc.Options.Add(new OptionInputDto { Text = "3" });
        mc.Options.Add(new OptionInputDto { Text = "4", IsCorrect = true });

        foreach (var q in new[] { tf, poll, mc })
        {
            var added = await db.Services().Quiz.AddQuestionAsync(quiz.Data, teacher, q);
            Assert.True(added.Success, string.Join(" ", added.Errors));
        }
        Assert.True((await db.Services().Quiz.SetPublishedAsync(quiz.Data, teacher, true)).Success);

        var created = await db.Services().Session.CreateAsync(quiz.Data, teacher);
        string code = (await db.Services().Session.GetHostViewAsync(created.Data, teacher)).Data!.JoinCode;
        await db.Services().Session.JoinAsync(new JoinSessionDto { JoinCode = code, Nickname = "Ali" }, ali);
        await db.Services().Session.JoinAsync(new JoinSessionDto { JoinCode = code, Nickname = "Ayşe" }, ayse);
        await db.Services().Session.StartAsync(created.Data, teacher);
        return (teacher, ali, ayse, created.Data);
    }

    [Fact]
    public async Task SoruTurleri_VeritabaninaDogruKaydedilir()
    {
        using var db = new TestDatabase();
        await KarisikOturumAsync(db);

        using var ctx = db.NewContext();
        var questions = ctx.Questions.OrderBy(q => q.OrderNo).ToList();
        Assert.Equal(new[] { QuestionType.TrueFalse, QuestionType.Poll, QuestionType.MultipleChoice }, questions.Select(q => q.Type).ToArray());

        var tfOptions = ctx.AnswerOptions.Where(o => o.QuestionId == questions[0].Id).OrderBy(o => o.OrderNo).ToList();
        Assert.Equal(new[] { "Doğru", "Yanlış" }, tfOptions.Select(o => o.Text).ToArray());
        Assert.True(tfOptions[0].IsCorrect);

        Assert.Equal(0, questions[1].Points);
        Assert.False(ctx.AnswerOptions.Any(o => o.QuestionId == questions[1].Id && o.IsCorrect));
    }

    [Fact]
    public async Task Anket_PuanVermez_KartKullanilmaz()
    {
        using var db = new TestDatabase();
        var (teacher, ali, ayse, sessionId) = await KarisikOturumAsync(db);
        var session = db.Services().Session;

        await session.SubmitAnswerAsync(sessionId, ali, 0);
        await session.SubmitAnswerAsync(sessionId, ayse, 0);
        await db.Services().Session.NextQuestionAsync(sessionId, teacher); // anket

        var view = (await db.Services().Session.GetStudentViewAsync(sessionId, ali)).Data!;
        Assert.True(view.CurrentQuestion!.IsPoll);
        Assert.False(view.CanUsePowerCard);

        var card = await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.DoublePoints);
        Assert.False(card.Success);
        Assert.Contains("Anket", card.Errors[0]);

        Assert.True((await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1)).Success);
        using var ctx = db.NewContext();
        var pollAnswer = ctx.ParticipantAnswers.OrderBy(a => a.Id).Last();
        Assert.Equal(0, pollAnswer.PointsAwarded);
        Assert.False(pollAnswer.IsCorrect);
    }

    [Fact]
    public async Task Seri_AnketiAtlar_OgrenciEkranindaGorunur()
    {
        using var db = new TestDatabase();
        var (teacher, ali, ayse, sessionId) = await KarisikOturumAsync(db);

        // 1) Ali doğru (0 = "Doğru"), Ayşe yanlış
        await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 0);
        await db.Services().Session.SubmitAnswerAsync(sessionId, ayse, 1);
        await db.Services().Session.NextQuestionAsync(sessionId, teacher);
        // 2) anket
        await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1);
        await db.Services().Session.SubmitAnswerAsync(sessionId, ayse, 1);
        await db.Services().Session.NextQuestionAsync(sessionId, teacher);

        var afterPoll = (await db.Services().Session.GetStudentViewAsync(sessionId, ali)).Data!;
        Assert.True(afterPoll.PreviousResult!.IsPoll);
        Assert.Equal("Kış", afterPoll.PreviousResult.MyChoiceText);
        Assert.Equal(1, afterPoll.MyStreak);

        // 3) ikisi de doğru, oturum biter
        await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1);
        await db.Services().Session.SubmitAnswerAsync(sessionId, ayse, 1);
        await db.Services().Session.NextQuestionAsync(sessionId, teacher);

        var aliEnd = (await db.Services().Session.GetStudentViewAsync(sessionId, ali)).Data!;
        var ayseEnd = (await db.Services().Session.GetStudentViewAsync(sessionId, ayse)).Data!;
        Assert.Equal(2, aliEnd.MyStreak);
        Assert.Equal(2, aliEnd.MyBestStreak);
        Assert.Equal(1, ayseEnd.MyStreak);
        Assert.Equal(2, aliEnd.AskedQuestionCount); // özet: anket hariç 2 puanlı soru
        Assert.Equal(2, aliEnd.MyCorrectCount);
    }
}
