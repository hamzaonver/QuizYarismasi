using Microsoft.Extensions.Diagnostics.HealthChecks;
using QuizArena.Data;

namespace QuizArena.Web.Infrastructure;

// Hafta 14 (dağıtım hazırlığı): Sağlık kontrolü. Sunucuyu izleyen bir araç (ya da biz)
// /saglik adresine bakıp sitenin ve veritabanının çalışıp çalışmadığını anlayabilir.
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly QuizArenaDbContext _db;

    public DatabaseHealthCheck(QuizArenaDbContext db)
    {
        _db = db;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            bool ok = await _db.Database.CanConnectAsync(cancellationToken);
            return ok ? HealthCheckResult.Healthy("Veritabanı bağlantısı çalışıyor.")
                      : HealthCheckResult.Unhealthy("Veritabanına bağlanılamıyor.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Veritabanı hatası: " + ex.GetType().Name);
        }
    }
}
