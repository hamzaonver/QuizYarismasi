using System.Text.Json;
using System.Text.RegularExpressions;
using QuizArena.Business.Common;

namespace QuizArena.Business.Ai;

// Hafta 10: API anahtarı yokken kullanılan "sahte" yapay zekâ (demo modu).
// Gerçek bir model gibi JSON metni döndürür ama içerik hazır şablondan (çarpım soruları) gelir.
// Amacı: anahtar olmadan da akışın (istem -> cevap -> ayrıştırma -> doğrulama -> öğretmen onayı)
// gösterilebilmesi. Ekranda "Demo modu" yazdığı için kimse bunu gerçek AI sanmaz (şeffaflık).
//
// Bilerek 2 tane HATALI soru da ekliyorum (biri iki doğru şıklı, biri boş şıklı).
// Böylece doğrulama kodunun hatalı AI çıktısını yakaladığı ekranda görülebiliyor.
public class DemoAiClient : IAiClient
{
    public bool IsDemo => true;

    public Task<Result<string>> CompleteAsync(string systemPrompt, string userPrompt)
    {
        // İstemden soru sayısını okuyorum ("Soru sayısı: 5")
        int count = 5;
        var match = Regex.Match(userPrompt, @"Soru sayısı:\s*(\d+)");
        if (match.Success)
            count = int.Parse(match.Groups[1].Value);

        var questions = new List<object>();
        var used = new HashSet<string>();
        while (questions.Count < count)
        {
            int a = Random.Shared.Next(2, 10);
            int b = Random.Shared.Next(2, 10);
            if (!used.Add($"{Math.Min(a, b)}x{Math.Max(a, b)}"))
                continue; // aynı soruyu iki kez sorma

            int correct = a * b;
            // Çeldiriciler: çocukların sık yaptığı hatalara benzeyen sayılar
            var options = new List<int> { correct };
            foreach (int wrong in new[] { correct + a, correct - b, correct + 1, (a + 1) * (b + 1), correct + 10 })
            {
                if (wrong > 0 && !options.Contains(wrong) && options.Count < 4)
                    options.Add(wrong);
            }
            options = options.OrderBy(_ => Random.Shared.Next()).ToList(); // şıkları karıştır

            questions.Add(new
            {
                text = $"{a} x {b} kaçtır?",
                options = options.Select(o => o.ToString()).ToList(),
                correctIndex = options.IndexOf(correct)
            });
        }

        // Bilerek hatalı 2 soru (doğrulama bunları elemeli)
        questions.Add(new { text = "Hangisi çift sayıdır?", options = new[] { "2", "3", "4", "5" }, correctIndex = new[] { 0, 2 } });
        questions.Add(new { text = "10 + 5 kaçtır?", options = new[] { "15", "", "14", "16" }, correctIndex = 0 });

        string json = JsonSerializer.Serialize(new { questions });

        // Gerçek modeller bazen JSON'u ```json ... ``` içine koyuyor; ayrıştırıcı bunu da
        // temizleyebiliyor mu görmek için demo cevabı da öyle döndürüyorum.
        return Task.FromResult(Result<string>.Ok("```json\n" + json + "\n```"));
    }
}
