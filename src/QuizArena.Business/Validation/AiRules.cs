namespace QuizArena.Business.Validation;

// Hafta 10: Otomatik soru üretimi kuralları
public static class AiRules
{
    public const int TopicMinLength = 3;
    public const int TopicMaxLength = 100;
    public const int MinCount = 1;
    public const int MaxCount = 10;
    public const int MinGrade = 1;
    public const int MaxGrade = 12;
    public const int OptionCount = 4; // İstemde 4 şık istiyorum

    public static readonly string[] Difficulties = { "Kolay", "Orta", "Zor" };

    // Bu şıklar birden fazla doğru cevap anlamına gelebildiği için kabul etmiyorum
    public static readonly string[] ForbiddenOptions =
    {
        "hepsi", "hiçbiri", "tümü", "hepsi doğru", "hiçbiri doğru", "yukarıdakilerin hepsi",
        "yukarıdakilerin hiçbiri", "a ve b", "a ve c", "b ve c", "b ve d"
    };
}
