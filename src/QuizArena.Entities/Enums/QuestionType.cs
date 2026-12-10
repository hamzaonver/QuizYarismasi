namespace QuizArena.Entities.Enums;

// v1.1: Soru türleri (Kahoot'taki soru türlerinden esinlenildi).
// Veritabanında sayı olarak tutulur; eski sorular 0 (çoktan seçmeli) olarak kalır.
public enum QuestionType
{
    MultipleChoice = 0, // Çoktan seçmeli: 2-6 şık, tek doğru (eskisi gibi)
    TrueFalse = 1,      // Doğru / Yanlış: şıklar hazır gelir, değiştirilemez
    Poll = 2            // Anket: doğru cevap yok, puan yok; sınıfın fikri sorulur
}
