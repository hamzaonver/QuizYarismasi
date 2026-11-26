namespace QuizArena.Business.Validation;

// Canlı oturum kuralları için sabit değerler (Hafta 7)
public static class SessionRules
{
    public const int JoinCodeLength = 6;

    // Karışmasın diye 0/O ve 1/I harflerini koymadım
    public const string JoinCodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public const int NicknameMinLength = 2;
    public const int NicknameMaxLength = 20;

    public const int MaxParticipants = 50;

    // Hafta 9: Cevap internetten sunucuya gelene kadar biraz gecikebilir.
    // Süre bittikten sonraki 2 saniye içinde gelen cevabı hâlâ kabul ediyorum.
    public const int AnswerGraceSeconds = 2;

    // Hafta 11: Güç kartları
    public const int ExtraTimeSeconds = 10;     // +Süre kartı kaç saniye ekler
    public const int MinOptionsForFiftyFifty = 3; // 2 şıklı soruda 50:50 cevabı direkt verir, izin yok
    public const int LeaderboardTopCount = 5;   // öğrenci ekranında ilk kaç kişi gösterilir
}
