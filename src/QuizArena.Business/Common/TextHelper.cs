using System.Globalization;

namespace QuizArena.Business.Common;

// Hafta 13: Metin karşılaştırma yardımcısı.
// HATA: Eskiden ToLower() / ToLowerInvariant() kullanıyordum. ToLower() bilgisayarın diline
// bağlı (İngilizce Windows'ta "IŞIK" -> "işik"), ToLowerInvariant() ise Türkçe "İ" harfini
// hiç küçültmüyor ("HEPSİ" -> "hepsİ"). Bu yüzden "HEPSİ" yasaklı şıklarda yakalanmıyor, "IŞIK" ile "ışık"
// farklı şık sayılıyordu. Birim testi bu hatayı buldu; artık her yerde Türkçe kurallarıyla
// küçük harfe çeviriyorum. (E-postalar İngilizce harf olduğu için orada Invariant kalıyor.)
public static class TextHelper
{
    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

    // Karşılaştırma için: baştaki/sondaki boşluklar silinir, Türkçe kurallarıyla küçük harf
    public static string Normalize(string? text)
    {
        return (text ?? "").Trim().ToLower(Turkish);
    }
}
