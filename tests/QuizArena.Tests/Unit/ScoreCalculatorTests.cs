using QuizArena.Business.Scoring;

namespace QuizArena.Tests.Unit;

// Hafta 11'deki puan formülünün testleri:
// puan = (soru puanı / 2) + (soru puanı / 2) x (1 - geçen süre / soru süresi), 2x kartı varsa x2
public class ScoreCalculatorTests
{
    [Theory]
    [InlineData(0, 1000)]      // hemen cevap: tam puan
    [InlineData(5000, 875)]    // 5. saniye: 500 + 375
    [InlineData(10000, 750)]   // sürenin yarısı
    [InlineData(20000, 500)]   // son saniye: sadece taban puan
    public void DogruCevap_SureyeGorePuanAzalir(int responseMs, int expected)
    {
        var result = ScoreCalculator.Calculate(true, 1000, 20, responseMs, doublePoints: false);
        Assert.Equal(expected, result.Total);
    }

    [Fact]
    public void YanlisCevap_SifirPuan_EksiYok()
    {
        var result = ScoreCalculator.Calculate(false, 1000, 20, 1000, doublePoints: true);
        Assert.Equal(0, result.Total);
    }

    [Fact]
    public void IkiKatKarti_PuaniIkiyeKatlar()
    {
        var result = ScoreCalculator.Calculate(true, 1000, 20, 5000, doublePoints: true);
        Assert.Equal(1750, result.Total);
        Assert.Equal(2, result.Multiplier);
        Assert.Equal(375, result.SpeedBonus);
    }

    // Sınır durumu: +10 sn kartıyla süre aşıldığında hız bonusu eksiye düşmemeli
    [Fact]
    public void SureAsilirsa_TabanPuanAltinaDusmez()
    {
        var result = ScoreCalculator.Calculate(true, 1000, 20, 28000, doublePoints: false);
        Assert.Equal(500, result.Total);
        Assert.Equal(0, result.SpeedBonus);
    }

    // Sınır durumu: bozuk veri (süre 0 ya da negatif zaman) çökertmemeli
    [Theory]
    [InlineData(1000, 0, 5000, 0)]     // soru süresi 0 -> bölme hatası olmasın, puan 0
    [InlineData(0, 20, 5000, 0)]       // 0 puanlık soru
    [InlineData(1000, 20, -300, 1000)] // saat farkından negatif süre -> tam puan, fazlası değil
    public void BozukVeri_GuvenliSonuc(int points, int limit, int responseMs, int expected)
    {
        var result = ScoreCalculator.Calculate(true, points, limit, responseMs, doublePoints: false);
        Assert.Equal(expected, result.Total);
    }

    [Fact]
    public void TekSayiliPuan_YuvarlamaHatasiYok()
    {
        // 999 puan: taban 499, bonus 500 -> hemen cevapta 999 (1000 olmamalı)
        var result = ScoreCalculator.Calculate(true, 999, 20, 0, doublePoints: false);
        Assert.Equal(999, result.Total);
    }
}
