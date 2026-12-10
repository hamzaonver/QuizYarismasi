using System.Text.RegularExpressions;

namespace QuizArena.Business.Validation;

// v1.2: Soru resmi yükleme kuralları.
// Dosya adına ya da tarayıcının söylediği türe güvenmiyorum: dosyanın İLK BAYTLARINA bakıp
// gerçekten resim mi diye kontrol ediyorum ("imza" / magic number). Böylece adı .png olan bir
// .exe ya da içinde script olan bir SVG yüklenemez. SVG'yi bilerek kabul etmiyorum (içine JavaScript yazılabilir).
public static class ImageRules
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB: telefonla çekilmiş fotoğraf yeter, sunucu dolmasın
    public const string UploadFolder = "uploads/sorular"; // wwwroot altında

    // Kaydedilen resmin adresi: /uploads/sorular/<32 haneli rastgele ad>.<uzantı>
    // ya da projeyle gelen örnek resimler: /img/ornek/<ad>.<uzantı>
    private static readonly Regex StoredPathPattern =
        new Regex(@"^(/uploads/sorular/[a-f0-9]{32}|/img/ornek/[a-z0-9-]+)\.(png|jpg|gif|webp)$", RegexOptions.Compiled);

    // Dosyanın ilk baytlarından türünü bulur. Resim değilse null.
    public static string? DetectExtension(byte[] header)
    {
        if (header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            return ".png";   // \x89PNG
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";   // JPEG
        if (header.Length >= 6 && header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38)
            return ".gif";   // GIF8
        if (header.Length >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
            header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            return ".webp";  // RIFF....WEBP
        return null;
    }

    // Yüklenen dosyayı kontrol eder. Sorun yoksa null, varsa hata mesajı döner.
    public static string? Validate(long length, byte[] header)
    {
        if (length == 0)
            return "Resim dosyası boş.";
        if (length > MaxBytes)
            return "Resim en fazla 2 MB olabilir.";
        if (DetectExtension(header) == null)
            return "Sadece PNG, JPG, GIF ya da WEBP resim yüklenebilir.";
        return null;
    }

    // Veritabanına yazılacak adres bizim ürettiğimiz biçimde mi? (formdan başka adres gönderilmesin)
    public static bool IsValidStoredPath(string? path)
    {
        return path != null && StoredPathPattern.IsMatch(path);
    }

    // Yeni dosya için rastgele, tahmin edilemeyen bir ad üretir
    public static string NewStoredPath(string extension)
    {
        return "/" + UploadFolder + "/" + Guid.NewGuid().ToString("N") + extension;
    }
}
