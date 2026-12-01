using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuizArena.Business;
using QuizArena.Business.Ai;
using QuizArena.Business.Dtos;
using QuizArena.Business.Services;
using QuizArena.Data;
using QuizArena.Data.Repositories;
using QuizArena.Entities.Enums;

namespace QuizArena.Tests.Helpers;

// Entegrasyon testleri için bellekte (RAM'de) çalışan gerçek bir SQLite veritabanı.
// Gerçek migration'lar uygulanıyor, yani tablolar, UNIQUE indeksler ve CHECK kuralları
// sitedeki ile aynı. Test bitince bağlantı kapanır ve veritabanı yok olur.
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    public const string InviteCode = "TEST-KOD";

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open(); // bağlantı açık kaldıkça bellek veritabanı yaşar
        using var db = NewContext();
        db.Database.Migrate();
    }

    public QuizArenaDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<QuizArenaDbContext>().UseSqlite(_connection).Options;
        return new QuizArenaDbContext(options);
    }

    // Her çağrı yeni bir DbContext ile yeni servisler verir (sitede her istek gibi)
    public (AuthService Auth, QuizService Quiz, SessionService Session, QuizArenaDbContext Db) Services()
    {
        var db = NewContext();
        var quizRepo = new QuizRepository(db);
        return (new AuthService(new UserRepository(db), new AuthSettings { TeacherInviteCode = InviteCode }),
                new QuizService(quizRepo, new QuestionRepository(db)),
                new SessionService(new SessionRepository(db), quizRepo),
                db);
    }

    public AiQuestionService AiService(IAiClient client)
    {
        return new AiQuestionService(client, new QuizRepository(NewContext()));
    }

    // ---------- Hazır senaryo adımları ----------

    public async Task<int> RegisterAsync(string name, UserRole role)
    {
        var result = await Services().Auth.RegisterAsync(new RegisterDto
        {
            FullName = name,
            Email = name.Replace(" ", "").ToLowerInvariant() + "@test.local",
            Password = "Parola123",
            Role = role,
            TeacherInviteCode = role == UserRole.Teacher ? InviteCode : null
        });
        Assert.True(result.Success, string.Join(" ", result.Errors));
        return result.Data!.Id;
    }

    // Yayında, 'soruSayisi' soruluk bir quiz. Doğru şık hep B (index 1).
    public async Task<int> CreatePublishedQuizAsync(int teacherId, int soruSayisi = 2, int sure = 20)
    {
        var quizService = Services().Quiz;
        var quiz = await quizService.CreateAsync(teacherId, new QuizInputDto { Title = "Test Quizi", DefaultTimeLimitSeconds = sure });
        Assert.True(quiz.Success);
        for (int i = 1; i <= soruSayisi; i++)
        {
            var q = new QuestionInputDto { Text = $"Soru {i}?", TimeLimitSeconds = sure, Points = 1000 };
            q.Options.Add(new OptionInputDto { Text = "Yanlış 1" });
            q.Options.Add(new OptionInputDto { Text = "Doğru", IsCorrect = true });
            q.Options.Add(new OptionInputDto { Text = "Yanlış 2" });
            q.Options.Add(new OptionInputDto { Text = "Yanlış 3" });
            var added = await Services().Quiz.AddQuestionAsync(quiz.Data, teacherId, q);
            Assert.True(added.Success, string.Join(" ", added.Errors));
        }
        Assert.True((await Services().Quiz.SetPublishedAsync(quiz.Data, teacherId, true)).Success);
        return quiz.Data;
    }

    // Öğretmen + 2 öğrenci + başlamış oturum
    public async Task<(int Teacher, int Ali, int Ayse, int SessionId)> StartedSessionAsync(int soruSayisi = 2)
    {
        int teacher = await RegisterAsync("Test Ogretmen", UserRole.Teacher);
        int ali = await RegisterAsync("Ali Veli", UserRole.Student);
        int ayse = await RegisterAsync("Ayse Kaya", UserRole.Student);
        int quizId = await CreatePublishedQuizAsync(teacher, soruSayisi);

        var created = await Services().Session.CreateAsync(quizId, teacher);
        Assert.True(created.Success);
        var detail = await Services().Session.GetHostViewAsync(created.Data, teacher);
        string code = detail.Data!.JoinCode;

        Assert.True((await Services().Session.JoinAsync(new JoinSessionDto { JoinCode = code, Nickname = "Ali" }, ali)).Success);
        Assert.True((await Services().Session.JoinAsync(new JoinSessionDto { JoinCode = code.ToLower(), Nickname = "Ayşe" }, ayse)).Success);
        Assert.True((await Services().Session.StartAsync(created.Data, teacher)).Success);
        return (teacher, ali, ayse, created.Data);
    }

    // Sorunun başlama zamanını geriye alır (süre dolmuş gibi yapmak için)
    public void MoveQuestionStart(int sessionId, int secondsAgo)
    {
        using var db = NewContext();
        var session = db.QuizSessions.Single(s => s.Id == sessionId);
        session.QuestionStartedAt = DateTime.UtcNow.AddSeconds(-secondsAgo);
        db.SaveChanges();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
