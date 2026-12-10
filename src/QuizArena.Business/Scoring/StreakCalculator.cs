namespace QuizArena.Business.Scoring;

// v1.1: Cevap serisi (Kahoot'taki "answer streak"ten esinlendim).
// Öğrencinin üst üste kaç soruyu bildiğini sayar. Yanlış ya da boş cevap seriyi sıfırlar.
//
// Bilinçli karar: Seri EK PUAN VERMİYOR, sadece 🔥 olarak gösteriliyor.
// Kahoot bir dönem seriye bonus puan veriyordu; öğretmenler "güçlü öğrenciyle arka sıradakiler
// arasındaki fark açılıyor, alttakiler küsüyor" dediği için bonusu kaldırdılar.
// Bizim hedefimiz de çocukları teşvik etmek olduğu için sadece motivasyon amaçlı tuttum.
public static class StreakCalculator
{
    // Bir seri ekranda en az kaç doğruda gösterilsin (tek doğru "seri" sayılmaz)
    public const int ShowFrom = 2;

    // results: puanlı soruların sonuçları, soru sırasıyla (true = doğru, false = yanlış/boş)
    // Current: en sondaki seri, Best: oturumdaki en uzun seri
    public static (int Current, int Best) Calculate(IEnumerable<bool> results)
    {
        int current = 0;
        int best = 0;
        foreach (bool correct in results)
        {
            current = correct ? current + 1 : 0;
            if (current > best)
                best = current;
        }
        return (current, best);
    }
}
