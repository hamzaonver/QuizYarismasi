using QuizArena.Entities.Enums;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Integration;

// Hafta 11: Güç kartı iş kuralları (servis + veritabanı)
public class PowerCardTests
{
    [Fact]
    public async Task IkiKatKarti_PuaniIkiyeKatlar()
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync();

        Assert.True((await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.DoublePoints)).Success);
        await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1);

        using var ctx = db.NewContext();
        Assert.InRange(ctx.ParticipantAnswers.Single().PointsAwarded, 1900, 2000);
    }

    [Fact]
    public async Task AyniKart_IkinciKezKullanilamaz()
    {
        using var db = new TestDatabase();
        var (teacher, ali, _, sessionId) = await db.StartedSessionAsync(3);

        await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.ExtraTime);
        await db.Services().Session.NextQuestionAsync(sessionId, teacher);
        var again = await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.ExtraTime);

        Assert.False(again.Success);
        Assert.Contains("zaten kullandın", again.Errors[0]);
    }

    [Fact]
    public async Task AyniSorudaIkinciKart_Reddedilir()
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync();

        await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.FiftyFifty);
        var second = await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.DoublePoints);

        Assert.False(second.Success);
    }

    [Fact]
    public async Task CevaptanSonraKart_Reddedilir()
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync();

        await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1);
        var card = await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.DoublePoints);

        Assert.False(card.Success);
    }

    [Fact]
    public async Task UydurmaKartTuru_Reddedilir()
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync();

        var card = await db.Services().Session.UsePowerCardAsync(sessionId, ali, (PowerCardType)7);

        Assert.False(card.Success);
    }

    // +10 sn kartı: süre (20 sn) + 2 sn payı geçtiği halde cevap kabul edilmeli
    [Fact]
    public async Task EkSureKarti_GecCevabiKabulEttirir()
    {
        using var db = new TestDatabase();
        var (_, ali, ayse, sessionId) = await db.StartedSessionAsync();
        await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.ExtraTime);
        db.MoveQuestionStart(sessionId, 25);

        Assert.True((await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1)).Success);
        Assert.False((await db.Services().Session.SubmitAnswerAsync(sessionId, ayse, 1)).Success);
    }

    // Veritabanı seviyesinde de kural var: servis atlansa bile UNIQUE indeks ikinci kaydı engeller
    [Fact]
    public async Task VeritabaniUniqueIndeksi_AyniKartiEngeller()
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync(2);
        await db.Services().Session.UsePowerCardAsync(sessionId, ali, PowerCardType.DoublePoints);

        using var ctx = db.NewContext();
        var first = ctx.PowerCardUses.Single();
        var question2 = ctx.Questions.OrderBy(q => q.Id).Skip(1).First();
        ctx.PowerCardUses.Add(new Entities.PowerCardUse { ParticipantId = first.ParticipantId, QuestionId = question2.Id, CardType = PowerCardType.DoublePoints });

        await Assert.ThrowsAsync<Microsoft.EntityFrameworkCore.DbUpdateException>(() => ctx.SaveChangesAsync());
    }
}
