namespace QuizArena.Business.Dtos;

// Hafta 10: Otomatik soru üretimi için veri taşıyıcılar

// Öğretmenin formda girdiği bilgiler
public class AiGenerateInputDto
{
    public string Topic { get; set; } = string.Empty;   // Konu, ör: "Güneş sistemi"
    public int GradeLevel { get; set; } = 4;            // Sınıf düzeyi (1-12)
    public string Difficulty { get; set; } = "Orta";    // Kolay / Orta / Zor
    public int Count { get; set; } = 5;                 // Kaç soru (1-10)
}

// Yapay zekânın ürettiği (ve doğrulamadan geçen) bir soru
public class GeneratedQuestionDto
{
    public string Text { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public int CorrectIndex { get; set; }                // 0 = ilk şık
}

// Üretim sonucu: geçerli sorular + elenenlerin nedenleri
public class AiGenerateResultDto
{
    public List<GeneratedQuestionDto> Questions { get; set; } = new();
    public List<string> Warnings { get; set; } = new();  // "3. soru elendi: ..." gibi
    public int ReceivedCount { get; set; }               // Yapay zekâdan kaç soru geldi
    public bool IsDemo { get; set; }
}
