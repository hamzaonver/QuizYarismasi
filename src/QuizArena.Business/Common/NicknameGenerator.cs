namespace QuizArena.Business.Common;

// v1.2: Takma ad önerici (Kahoot'taki "friendly nickname generator"dan esinlendim).
// Çocuklar hızlıca katılsın ve uygunsuz takma ad yazılmasın diye "sıfat + hayvan" öneriyor.
// Hepsi 20 karakterden kısa (takma ad sınırı); öğrenci isterse değiştirebilir.
public static class NicknameGenerator
{
    public static readonly string[] Adjectives =
    {
        "Mor", "Hızlı", "Cesur", "Neşeli", "Akıllı", "Parlak", "Sevimli", "Uçan",
        "Mavi", "Turuncu", "Minik", "Kocaman", "Sakin", "Şanslı", "Meraklı", "Yıldız"
    };

    public static readonly string[] Animals =
    {
        "Yunus", "Kartal", "Panda", "Tilki", "Kaplan", "Baykuş", "Penguen", "Zürafa",
        "Kirpi", "Sincap", "Ahtapot", "Aslan", "Kelebek", "Koala", "Fil", "Kaplumbağa"
    };

    public static string Suggest(Random random)
    {
        return Adjectives[random.Next(Adjectives.Length)] + " " + Animals[random.Next(Animals.Length)];
    }
}
