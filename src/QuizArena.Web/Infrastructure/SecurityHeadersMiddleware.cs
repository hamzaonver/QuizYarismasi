namespace QuizArena.Web.Infrastructure;

// Hafta 14 (dağıtım hazırlığı): Her cevaba güvenlik başlıkları ekler.
//  - X-Content-Type-Options: tarayıcı dosya türünü tahmin etmesin (yüklenen dosya script gibi çalışmasın)
//  - X-Frame-Options: site başka bir sitenin içine gömülemesin (tıklama tuzağı / clickjacking)
//  - Referrer-Policy: başka siteye geçerken tam adres (oturum kodu vb.) gönderilmesin
//  - Permissions-Policy: kamera, mikrofon, konum gibi izinler hiç istenmesin
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task Invoke(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        return _next(context);
    }
}
