namespace QuizArena.Entities.Enums;

// v1.1: Soru türleri (Kahoot'taki soru türlerinden esinlenildi). v1.2'de 3 ve 4 eklendi.
// Veritabanında sayı olarak tutulur; eski sorular 0 (çoktan seçmeli) olarak kalır.
public enum QuestionType
{
    MultipleChoice = 0, // Çoktan seçmeli: 2-6 şık, tek doğru (eskisi gibi)
    TrueFalse = 1,      // Doğru / Yanlış: şıklar hazır gelir, değiştirilemez
    Poll = 2,           // Anket: doğru cevap yok, puan yok; sınıfın fikri sorulur
    InfoCard = 3,       // v1.2 Bilgi kartı: soru değil, sorular arasında kısa açıklama/ipucu ekranı
    TypeAnswer = 4      // v1.2 Yazılı cevap: öğrenci cevabı yazar; şıklar = kabul edilen cevaplar
}
