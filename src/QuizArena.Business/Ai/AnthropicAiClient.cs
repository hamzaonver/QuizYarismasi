using System.Net;
using System.Text;
using System.Text.Json;
using QuizArena.Business.Common;

namespace QuizArena.Business.Ai;

// Hafta 10: Claude API'sine (Anthropic Messages API, REST) istek gönderen sınıf.
//
// İstek:  POST https://api.anthropic.com/v1/messages
//         Başlıklar: x-api-key (anahtar), anthropic-version, content-type: application/json
//         Gövde:     { "model": "...", "max_tokens": 2000, "system": "...",
//                      "messages": [ { "role": "user", "content": "..." } ] }
// Cevap:  { "content": [ { "type": "text", "text": "...modelin yazdığı..." } ], "stop_reason": "end_turn", ... }
public class AnthropicAiClient : IAiClient
{
    private readonly HttpClient _http;
    private readonly AiSettings _settings;

    public AnthropicAiClient(HttpClient http, AiSettings settings)
    {
        _http = http;
        _settings = settings;
        // Zaman aşımı: 30 saniyede cevap gelmezse beklemeyi bırak
        _http.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
    }

    public bool IsDemo => false;

    public async Task<Result<string>> CompleteAsync(string systemPrompt, string userPrompt)
    {
        var body = new
        {
            model = _settings.Model,
            max_tokens = _settings.MaxTokens,
            system = systemPrompt,
            messages = new[] { new { role = "user", content = userPrompt } }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, _settings.ApiUrl);
        request.Headers.Add("x-api-key", _settings.ApiKey);      // kimlik doğrulama
        request.Headers.Add("anthropic-version", "2023-06-01");  // API sürümü
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request);
        }
        catch (TaskCanceledException)
        {
            return Result<string>.Fail($"Yapay zekâ servisi {_settings.TimeoutSeconds} saniye içinde cevap vermedi (zaman aşımı). Biraz sonra tekrar deneyin.");
        }
        catch (HttpRequestException)
        {
            return Result<string>.Fail("Yapay zekâ servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.");
        }

        using (response)
        {
            // HTTP durum koduna göre anlaşılır mesaj
            if (!response.IsSuccessStatusCode)
            {
                return Result<string>.Fail(response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "API anahtarı geçersiz. QUIZARENA_AI_API_KEY ortam değişkenini kontrol edin.",
                    HttpStatusCode.Forbidden => "Bu API anahtarının bu işlem için izni yok.",
                    HttpStatusCode.TooManyRequests => "Yapay zekâ servisinin hız sınırına (rate limit) takıldık. Bir dakika sonra tekrar deneyin.",
                    HttpStatusCode.BadRequest => "Yapay zekâ servisi isteği kabul etmedi (model adı ya da ayarlar hatalı olabilir).",
                    _ => $"Yapay zekâ servisi şu an yanıt vermiyor (HTTP {(int)response.StatusCode}). Biraz sonra tekrar deneyin."
                });
            }

            // Cevabı ayrıştır: content dizisindeki "text" parçalarını birleştir
            try
            {
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                var text = "";
                foreach (var part in json.RootElement.GetProperty("content").EnumerateArray())
                {
                    if (part.GetProperty("type").GetString() == "text")
                        text += part.GetProperty("text").GetString();
                }

                if (string.IsNullOrWhiteSpace(text))
                    return Result<string>.Fail("Yapay zekâ boş bir cevap döndürdü.");

                return Result<string>.Ok(text);
            }
            catch (Exception ex) when (ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException)
            {
                return Result<string>.Fail("Yapay zekâ servisinden beklenmeyen biçimde bir cevap geldi.");
            }
        }
    }
}
