namespace QuizArena.Business.Ai;

// Hafta 10: Yapay zekâ (LLM) ayarları. appsettings.json içindeki "Ai" bölümünden okunuyor.
// DİKKAT: API anahtarı burada ve appsettings.json'da YOK. Program.cs, anahtarı
// QUIZARENA_AI_API_KEY ortam değişkeninden okuyup ApiKey'e koyuyor.
public class AiSettings
{
    public const string ApiKeyEnvironmentVariable = "QUIZARENA_AI_API_KEY";

    public string ApiUrl { get; set; } = "https://api.anthropic.com/v1/messages";
    public string Model { get; set; } = "claude-haiku-5-5";
    public int TimeoutSeconds { get; set; } = 30;
    public int MaxTokens { get; set; } = 2000;

    // Ortam değişkeninden gelir. Boşsa site "demo modunda" çalışır (gerçek AI çağrılmaz).
    public string? ApiKey { get; set; }

    public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);
}
