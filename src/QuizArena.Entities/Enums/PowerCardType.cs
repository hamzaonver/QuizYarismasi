namespace QuizArena.Entities.Enums;

// Hafta 11: Güç kartları. Her öğrenci bir oturumda her karttan 1 tane kullanabilir.
public enum PowerCardType
{
    DoublePoints = 1, // 2x: Bu soruyu bilirse puanı ikiye katlanır
    FiftyFifty = 2,   // 50:50: İki yanlış şık elenir
    ExtraTime = 3     // +10 sn: Bu soruda 10 saniye fazladan süre
}
