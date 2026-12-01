using QuizArena.Business.Common;
using QuizArena.Entities.Enums;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Integration;

// Entegrasyon testleri: servis + repository + gerçek SQLite (bellekte) birlikte çalışıyor.
// Birim testlerinden farkı: veritabanı kuralları (UNIQUE, CHECK, ilişkiler) da deneniyor.
public class SessionFlowTests
{
    [Fact]
    public async Task TamAkis_KatilBaslatCevaplaBitirRapor()
    {
        using var db = new TestDatabase();
        var (teacher, ali, ayse, sessionId) = await db.StartedSessionAsync(2);

        // 1. soru: Ali doğru, Ayşe yanlış
        Assert.True((await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1)).Success);
        var last = await db.Services().Session.SubmitAnswerAsync(sessionId, ayse, 0);
        Assert.True(last.Success);
        Assert.True(last.Data!.QuestionClosed);           // herkes cevapladı -> soru kapandı
        Assert.Equal("Ali", last.Data.Leaderboard[0].Nickname);

        Assert.True((await db.Services().Session.NextQuestionAsync(sessionId, teacher)).Success);
        Assert.True((await db.Services().Session.FinishAsync(sessionId, teacher)).Success);

        var report = await db.Services().Session.GetReportAsync(sessionId, teacher);
        Assert.True(report.Success);
        Assert.Equal(2, report.Data!.ParticipantCount);
        Assert.Equal(50, report.Data.Questions[0].CorrectPercent);
        Assert.Equal(2, report.Data.Questions[1].BlankCount); // 2. soru boş kaldı
        Assert.Equal(25, report.Data.ClassSuccessPercent);    // 4 olası cevaptan 1 doğru
    }

    [Fact]
    public async Task HizliCevap_SureBonusuAlir()
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync();

        await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1);

        using var ctx = db.NewContext();
        var answer = ctx.ParticipantAnswers.Single();
        Assert.True(answer.IsCorrect);
        Assert.InRange(answer.PointsAwarded, 950, 1000); // hemen cevapladı
    }

    [Fact]
    public async Task AyniSoruyaIkinciCevap_Reddedilir()
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync();

        await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1);
        var second = await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 2);

        Assert.False(second.Success);
        Assert.Contains("zaten cevapladın", second.Errors[0]);
    }

    // Sınır durumu: süre + 2 sn ağ payı. 21. saniye kabul, 23. saniye ret.
    [Theory]
    [InlineData(21, true)]
    [InlineData(23, false)]
    public async Task SureSiniri(int gecenSaniye, bool kabulBekleniyor)
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync();
        db.MoveQuestionStart(sessionId, gecenSaniye);

        var result = await db.Services().Session.SubmitAnswerAsync(sessionId, ali, 1);

        Assert.Equal(kabulBekleniyor, result.Success);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    [InlineData(99)]
    public async Task GecersizSik_Reddedilir(int optionIndex)
    {
        using var db = new TestDatabase();
        var (_, ali, _, sessionId) = await db.StartedSessionAsync();

        var result = await db.Services().Session.SubmitAnswerAsync(sessionId, ali, optionIndex);

        Assert.False(result.Success);
        Assert.Contains("Geçersiz şık", result.Errors[0]);
    }

    [Fact]
    public async Task KatilmayanOgrenci_CevapVeremez()
    {
        using var db = new TestDatabase();
        var (_, _, _, sessionId) = await db.StartedSessionAsync();
        int yabanci = await db.RegisterAsync("Yabanci Ogrenci", UserRole.Student);

        var result = await db.Services().Session.SubmitAnswerAsync(sessionId, yabanci, 1);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }

    [Fact]
    public async Task AyniTakmaAd_IkinciOgrenciyeVerilmez()
    {
        using var db = new TestDatabase();
        int teacher = await db.RegisterAsync("Test Ogretmen", UserRole.Teacher);
        int a = await db.RegisterAsync("Bir Ogrenci", UserRole.Student);
        int b = await db.RegisterAsync("Iki Ogrenci", UserRole.Student);
        int quiz = await db.CreatePublishedQuizAsync(teacher);
        var created = await db.Services().Session.CreateAsync(quiz, teacher);
        string code = (await db.Services().Session.GetHostViewAsync(created.Data, teacher)).Data!.JoinCode;

        Assert.True((await db.Services().Session.JoinAsync(new() { JoinCode = code, Nickname = "Kartal" }, a)).Success);
        var second = await db.Services().Session.JoinAsync(new() { JoinCode = code, Nickname = "kartal" }, b);

        Assert.False(second.Success);
    }

    // Hafta 13'te bulunan hata: Türkçe büyük/küçük harf ("IŞIK" ve "ışık") aynı ad sayılmıyordu
    [Fact]
    public async Task AyniTakmaAd_TurkceHarflerle()
    {
        using var db = new TestDatabase();
        var (teacher, ali, ayse, _) = await db.StartedSessionAsync();
        int quiz = await db.CreatePublishedQuizAsync(teacher);
        var created = await db.Services().Session.CreateAsync(quiz, teacher);
        string code = (await db.Services().Session.GetHostViewAsync(created.Data, teacher)).Data!.JoinCode;

        Assert.True((await db.Services().Session.JoinAsync(new() { JoinCode = code, Nickname = "IŞIK" }, ali)).Success);
        var second = await db.Services().Session.JoinAsync(new() { JoinCode = code, Nickname = "ışık" }, ayse);

        Assert.False(second.Success);
    }

    [Fact]
    public async Task BaskaOgretmen_RaporuGoremez_OturumuYonetemez()
    {
        using var db = new TestDatabase();
        var (teacher, _, _, sessionId) = await db.StartedSessionAsync();
        int other = await db.RegisterAsync("Baska Ogretmen", UserRole.Teacher);

        Assert.Equal(ErrorType.Forbidden, (await db.Services().Session.NextQuestionAsync(sessionId, other)).ErrorType);
        await db.Services().Session.FinishAsync(sessionId, teacher);
        Assert.Equal(ErrorType.Forbidden, (await db.Services().Session.GetReportAsync(sessionId, other)).ErrorType);
    }

    [Fact]
    public async Task OturumBitmedenRaporYok()
    {
        using var db = new TestDatabase();
        var (teacher, _, _, sessionId) = await db.StartedSessionAsync();

        var report = await db.Services().Session.GetReportAsync(sessionId, teacher);

        Assert.False(report.Success);
    }
}
