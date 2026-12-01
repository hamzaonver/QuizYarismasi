using QuizArena.Business.Dtos;
using QuizArena.Entities.Enums;
using QuizArena.Tests.Helpers;

namespace QuizArena.Tests.Integration;

// Hafta 5: Kayıt ve giriş kuralları
public class AuthServiceTests
{
    [Fact]
    public async Task AyniEposta_IkinciKezKayitOlamaz()
    {
        using var db = new TestDatabase();
        await db.RegisterAsync("Ali Veli", UserRole.Student);

        var again = await db.Services().Auth.RegisterAsync(new RegisterDto
        { FullName = "Ali Veli", Email = "ALIVELI@test.local", Password = "Parola123", Role = UserRole.Student });

        Assert.False(again.Success);
    }

    [Fact]
    public async Task YanlisDavetKodu_OgretmenOlamaz()
    {
        using var db = new TestDatabase();
        var result = await db.Services().Auth.RegisterAsync(new RegisterDto
        { FullName = "Sahte Ogretmen", Email = "sahte@test.local", Password = "Parola123", Role = UserRole.Teacher, TeacherInviteCode = "YANLIS" });

        Assert.False(result.Success);
    }

    [Fact]
    public async Task DogruParola_GirisYapar_ParolaDuzMetinSaklanmaz()
    {
        using var db = new TestDatabase();
        await db.RegisterAsync("Ali Veli", UserRole.Student);

        var login = await db.Services().Auth.LoginAsync(new LoginDto { Email = "aliveli@test.local", Password = "Parola123" });

        Assert.True(login.Success);
        using var ctx = db.NewContext();
        Assert.DoesNotContain("Parola123", ctx.Users.Single().PasswordHash);
    }

    [Fact]
    public async Task BesHataliDenemedenSonra_HesapKilitlenir()
    {
        using var db = new TestDatabase();
        await db.RegisterAsync("Ali Veli", UserRole.Student);

        for (int i = 0; i < 5; i++)
            await db.Services().Auth.LoginAsync(new LoginDto { Email = "aliveli@test.local", Password = "yanlis" });
        var correct = await db.Services().Auth.LoginAsync(new LoginDto { Email = "aliveli@test.local", Password = "Parola123" });

        Assert.False(correct.Success); // doğru parola bile olsa kilitli
    }
}
