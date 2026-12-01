using System.Globalization;
using System.Text;
using QuizArena.Business.Dtos;

namespace QuizArena.Business.Analysis;

// Hafta 12: Raporu CSV (Excel'de açılabilen) dosyaya çevirir.
// - Ayraç olarak noktalı virgül (;) kullanıyorum: Türkçe Excel virgülü ondalık ayracı sayıyor.
// - Dosyanın başına UTF-8 BOM ekleniyor (controller'da), yoksa Excel Türkçe harfleri bozuk gösteriyor.
// - Güvenlik: "=", "+", "-", "@" ile başlayan hücreler Excel'de formül gibi çalışabilir
//   (CSV injection). Takma adı "=HYPERLINK(...)" olan bir öğrenci olabilir; başına ' koyuyorum.
public static class ReportCsvExporter
{
    private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

    public static string StudentsCsv(SessionReportDto report)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Row("Sıra", "Takma ad", "Puan", "Doğru", "Yanlış", "Boş", "Başarı %", "Ort. süre (sn)", "Seviye"));
        foreach (var s in report.Students)
        {
            sb.AppendLine(Row(s.Rank.ToString(), s.Nickname, s.Score.ToString(), s.CorrectCount.ToString(),
                s.WrongCount.ToString(), s.BlankCount.ToString(), s.SuccessPercent.ToString("0.#", Tr),
                s.AverageResponseSeconds.ToString("0.#", Tr), s.Level));
        }
        return sb.ToString();
    }

    public static string QuestionsCsv(SessionReportDto report)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Row("No", "Soru", "Doğru cevap", "Doğru", "Yanlış", "Boş", "Doğru %", "Ort. süre (sn)", "Zorluk", "En çok seçilen yanlış"));
        foreach (var q in report.Questions)
        {
            sb.AppendLine(Row(q.No.ToString(), q.Text, q.CorrectOptionText, q.CorrectCount.ToString(), q.WrongCount.ToString(),
                q.BlankCount.ToString(), q.CorrectPercent.ToString("0.#", Tr), q.AverageResponseSeconds.ToString("0.#", Tr),
                q.Difficulty, q.CommonMistake ?? ""));
        }
        return sb.ToString();
    }

    private static string Row(params string[] cells)
    {
        return string.Join(";", cells.Select(Escape));
    }

    // Hücreyi güvenli hale getirir
    public static string Escape(string value)
    {
        value ??= "";
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            value = "'" + value; // formül olarak çalışmasın
        if (value.Contains(';') || value.Contains('"') || value.Contains('\n'))
            value = "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
