namespace QuizArena.Business.Scoring;

// Hafta 11: Puan hesabı (süre bonusu). Veritabanına hiç dokunmuyor, sadece hesap yapıyor;
// bu yüzden ayrı bir sınıf yaptım, kolayca test edilebiliyor ve açıklaması kolay.
//
// KURAL: Doğru cevap, sorunun puanının YARISINI garanti eder. Diğer yarısı hız bonusudur:
//        ne kadar hızlı cevaplarsan o kadar fazla alırsın.
//
//   puan = taban + hız bonusu
//   taban      = soru puanı / 2
//   hız bonusu = (soru puanı - taban) x (1 - geçen süre / soru süresi)
//   2x kartı varsa toplam ikiyle çarpılır. Yanlış ya da boş cevap: 0 (eksi puan yok).
//
// Örnek: 1000 puanlık, 20 saniyelik soru, 5. saniyede doğru cevap
//   taban = 500, hız bonusu = 500 x (1 - 5/20) = 375  -> toplam 875 puan
public static class ScoreCalculator
{
    public static ScoreResult Calculate(bool isCorrect, int questionPoints, int timeLimitSeconds, int responseTimeMs, bool doublePoints)
    {
        if (!isCorrect || questionPoints <= 0 || timeLimitSeconds <= 0)
            return new ScoreResult();

        // Sürenin ne kadarı kullanıldı? 0 = hemen, 1 = son saniye (ek süreyle geç kalırsa yine 1)
        double usedRatio = responseTimeMs / 1000.0 / timeLimitSeconds;
        usedRatio = Math.Clamp(usedRatio, 0, 1);

        int basePoints = questionPoints / 2;
        int speedBonus = (int)Math.Round((questionPoints - basePoints) * (1 - usedRatio));
        int multiplier = doublePoints ? 2 : 1;

        return new ScoreResult
        {
            BasePoints = basePoints,
            SpeedBonus = speedBonus,
            Multiplier = multiplier,
            Total = (basePoints + speedBonus) * multiplier
        };
    }
}

// Puanın nereden geldiğini öğrenciye göstermek için parçaları da tutuyorum
public class ScoreResult
{
    public int BasePoints { get; set; }
    public int SpeedBonus { get; set; }
    public int Multiplier { get; set; } = 1;
    public int Total { get; set; }
}
