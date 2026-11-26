using QuizArena.Business.Common;

namespace QuizArena.Business.Ai;

// Hafta 10: Yapay zekâya metin gönderip metin cevap alan sınıfların ortak arayüzü.
// İki tane var: gerçek API'yi çağıran AnthropicAiClient ve anahtar yokken kullanılan DemoAiClient.
// Servis hangisinin çalıştığını bilmiyor; böylece test etmesi ve değiştirmesi kolay.
public interface IAiClient
{
    bool IsDemo { get; }

    // Başarılıysa modelin yazdığı metni döner, değilse anlaşılır bir hata mesajı
    Task<Result<string>> CompleteAsync(string systemPrompt, string userPrompt);
}
