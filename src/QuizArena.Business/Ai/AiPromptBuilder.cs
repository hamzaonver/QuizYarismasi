using System.Text.RegularExpressions;
using QuizArena.Business.Dtos;

namespace QuizArena.Business.Ai;

// Hafta 10: İstem (prompt) tasarımı. İstemi tek yerde tuttum ki belgelemesi ve
// değiştirmesi kolay olsun. Aynı metin docs/haftalar/hafta-10.md'de ve AI günlüğünde de var.
public static class AiPromptBuilder
{
    // Sistem istemi: modelin rolünü ve genel davranışını belirler
    public const string SystemPrompt =
        "Sen ilkokul ve ortaokul öğretmenlerine sınıf içi quiz hazırlayan dikkatli bir soru yazarısın. " +
        "Bilgilerin doğru olmasına özen gösterirsin. Sadece istenen JSON'u döndürürsün, açıklama yazmazsın.";

    // Kullanıcı istemi: konu + kurallar + çıktı biçimi
    public static string BuildUserPrompt(AiGenerateInputDto input)
    {
        return
$@"Konu: {CleanTopic(input.Topic)}
Sınıf düzeyi: {input.GradeLevel}. sınıf
Zorluk: {input.Difficulty}
Soru sayısı: {input.Count}

Kurallar:
1. Sorular Türkçe, kısa, açık ve tek anlamlı olsun (en fazla 200 karakter).
2. Her sorunun tam 4 şıkkı olsun. Şıklar birbirinden farklı ve kısa olsun (en fazla 80 karakter).
3. Sadece BİR şık doğru olsun. ""Hepsi"", ""Hiçbiri"", ""A ve B"" gibi şıklar kullanma.
4. Yanlış şıklar mantıklı görünsün ama kesinlikle yanlış olsun.
5. Doğru şıkkın yeri sorudan soruya değişsin.
6. Dil çocuklara uygun, cesaretlendirici olsun; korkutucu ya da kırıcı ifade kullanma.
7. Aynı soruyu iki kez yazma.

Cevabı SADECE şu JSON biçiminde ver, başka hiçbir şey yazma:
{{""questions"":[{{""text"":""Soru metni"",""options"":[""Şık 1"",""Şık 2"",""Şık 3"",""Şık 4""],""correctIndex"":0}}]}}
correctIndex: doğru şıkkın 0'dan başlayan sırası (0 = ilk şık, 3 = son şık).";
    }

    // Konu metnini temizliyorum: satır sonlarını ve fazla boşlukları siliyorum.
    // Böylece biri konu kutusuna uzun talimatlar yazıp istemi bozmaya (prompt injection) çalışırsa
    // etkisi azalıyor; zaten konu en fazla 100 karakter olabiliyor.
    public static string CleanTopic(string topic)
    {
        return Regex.Replace(topic ?? "", @"\s+", " ").Trim();
    }
}
