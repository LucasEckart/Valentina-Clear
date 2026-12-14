using Microsoft.Extensions.Diagnostics.HealthChecks;
using Valentina_Clear.Infrastructure.Data;

namespace Valentina_Clear.Infrastructure.Web
{
    /// <summary>
    /// Chequeo de salud para /salud: la app responde y llega a la base.
    /// Lo usa el healthcheck de docker-compose.
    /// </summary>
    public class BaseDeDatosHealthCheck : IHealthCheck
    {
        private readonly AppDbContext _db;

        public BaseDeDatosHealthCheck(AppDbContext db) => _db = db;

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
            => await _db.Database.CanConnectAsync(ct)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("No se puede conectar a la base de datos.");
    }
}
