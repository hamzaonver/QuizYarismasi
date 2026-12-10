using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using QuizArena.Business;
using QuizArena.Business.Ai;
using QuizArena.Business.Helpers;
using QuizArena.Business.Services;
using QuizArena.Data;
using QuizArena.Data.Repositories;
using QuizArena.Data.Seed;
using QuizArena.Web.Hubs;
using QuizArena.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ---------- Ayarlar (appsettings.json) ----------
string connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=quizarena.db";
var authSettings = builder.Configuration.GetSection("Auth").Get<AuthSettings>() ?? new AuthSettings();

// ---------- Veritabanı ----------
// SQL Server kullanmak istersem UseSqlite yerine UseSqlServer yazmam yeterli
builder.Services.AddDbContext<QuizArenaDbContext>(options => options.UseSqlite(connectionString));

// ---------- Repository'ler (Veri katmanı) ----------
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IQuizRepository, QuizRepository>();
builder.Services.AddScoped<IQuestionRepository, QuestionRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>(); // Hafta 7

// ---------- Servisler (İş katmanı) ----------
builder.Services.AddSingleton(authSettings);
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<QuizService>();
builder.Services.AddScoped<SessionService>(); // Hafta 7

// ---------- Hafta 10: Yapay zekâ ile soru üretimi ----------
// API anahtarı KODDA ve appsettings.json'da YOK; sadece ortam değişkeninden okunuyor.
// (Windows: setx QUIZARENA_AI_API_KEY "anahtar"  -> Visual Studio'yu yeniden başlat)
var aiSettings = builder.Configuration.GetSection("Ai").Get<AiSettings>() ?? new AiSettings();
aiSettings.ApiKey = Environment.GetEnvironmentVariable(AiSettings.ApiKeyEnvironmentVariable);
builder.Services.AddSingleton(aiSettings);
if (aiSettings.HasApiKey)
    builder.Services.AddHttpClient<IAiClient, AnthropicAiClient>(); // gerçek yapay zekâ (REST API)
else
    builder.Services.AddSingleton<IAiClient, DemoAiClient>();       // anahtar yok -> demo modu
builder.Services.AddScoped<AiQuestionService>();

builder.Services.AddControllersWithViews(options =>
{
    // Bütün POST isteklerinde CSRF token kontrolü yap
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// ---------- Giriş sistemi (çerez ile oturum) ----------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";               // giriş yapmamışsa buraya
        options.AccessDeniedPath = "/Account/AccessDenied"; // yetkisi yoksa buraya
        options.ExpireTimeSpan = TimeSpan.FromHours(2);     // oturum süresi
        options.SlidingExpiration = true;                   // kullandıkça süre uzar
        options.Cookie.HttpOnly = true;                     // JavaScript çereze erişemez
        options.Cookie.Name = "QuizArena.Auth";
    });

// Hafta 8: Sayfaları sıkıştırarak (gzip/brotli) gönder. Demo linki (tünel) üzerinden
// açılınca CSS/JS dosyaları çok daha hızlı yüklenir (bootstrap.css ~160 KB -> ~25 KB).
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);

// ---------- Hafta 9: Gerçek zamanlı iletişim (SignalR / WebSocket) ----------
builder.Services.AddSignalR(options =>
{
    // Zaman aşımı ayarları: sunucu 15 sn'de bir "buradayım" der, istemciden 30 sn ses
    // gelmezse bağlantıyı kopmuş sayar (varsayılan değerler, bilerek yazdım)
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});
builder.Services.AddSingleton<SessionNotifier>();

// ---------- Hafta 9: Hız sınırı (rate limit) ----------
// Bir öğrenci cevap butonuna sürekli basarak ya da betikle sunucuyu yormasın.
// Her kullanıcı için ayrı sayaç: 10 saniyede en fazla 10 cevap isteği. Aşarsa 429 hatası alır.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("cevap", context => RateLimitPartition.GetFixedWindowLimiter(
        // v1.1 düzeltme: sayaç kullanıcı Id'sine göre (önceden ad-soyada göreydi; aynı isimli iki öğrenci aynı sayacı paylaşıyordu)
        context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonim",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromSeconds(10) }));

    // Hafta 10: Yapay zekâ isteği ücretli ve servisin kendi hız sınırı var.
    // Her öğretmen dakikada en fazla 5 kez soru üretebilir.
    options.AddPolicy("ai", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.Identity?.Name ?? "anonim",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

// ---------- Hafta 14: Dağıtım hazırlığı ----------
// Sağlık kontrolü: /saglik adresi "Healthy" ya da "Unhealthy" döner (izleme araçları için)
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("veritabani");

var app = builder.Build();

app.Logger.LogInformation(aiSettings.HasApiKey
    ? "Yapay zekâ: gerçek API kullanılacak (model: {Model})"
    : "Yapay zekâ: {EnvVar} tanımlı değil, DEMO modunda çalışıyor", aiSettings.HasApiKey ? aiSettings.Model : AiSettings.ApiKeyEnvironmentVariable);

// ---------- Veritabanını hazırla ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QuizArenaDbContext>();
    bool seedDemoData = app.Configuration.GetValue<bool>("Database:SeedDemoData");
    await DbInitializer.InitializeAsync(db, PasswordHelper.HashPassword, seedDemoData);
}

// Hafta 8: Demo linki (tünel) üzerinden açılınca site, tarayıcının https ile geldiğini
// tünelin eklediği X-Forwarded-Proto başlığından öğrenir. Normal kullanımda etkisi yoktur.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseMiddleware<SecurityHeadersMiddleware>(); // Hafta 14: güvenlik başlıkları
app.UseStatusCodePagesWithReExecute("/Home/StatusCodePage", "?code={0}"); // 404 için özel sayfa
app.UseHttpsRedirection();
app.UseResponseCompression(); // Hafta 8
// Hafta 8: CSS/JS/resim dosyaları tarayıcıda 1 gün saklansın; her sayfada yeniden indirilmesin
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=86400"
});

app.UseRouting();

app.UseAuthentication(); // önce kim olduğunu bul
app.UseAuthorization();  // sonra yetkisi var mı bak
app.UseRateLimiter();    // Hafta 9: hız sınırı

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Hafta 9: Tarayıcılar bu adrese WebSocket ile bağlanır
app.MapHub<QuizHub>("/hubs/quiz");

// Hafta 14: Sağlık kontrolü (giriş gerektirmez, bilgi sızdırmaz: sadece Healthy/Unhealthy yazar)
app.MapHealthChecks("/saglik");

app.Run();
