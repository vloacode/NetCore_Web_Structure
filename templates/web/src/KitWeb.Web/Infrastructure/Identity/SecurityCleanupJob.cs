using Microsoft.EntityFrameworkCore;
using KitWeb.Infrastructure.Persistence;

namespace KitWeb.Infrastructure.Identity;

/// <summary>
/// Limpieza diaria de la bitácora de seguridad: borra los eventos más viejos que SecurityAudit:RetentionDays (365 por defecto).
/// Sin esto, la tabla crece para siempre.
/// </summary>
public sealed class SecurityCleanupJob(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    TimeProvider clock,
    ILogger<SecurityCleanupJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24), clock);
        do
        {
            try
            {
                var now = clock.GetUtcNow().UtcDateTime;
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var auditLimit = now.AddDays(-configuration.GetValue("SecurityAudit:RetentionDays", 365));
                var events = await db.SecurityEvents.Where(e => e.OccurredAt < auditLimit).ExecuteDeleteAsync(stoppingToken);

                if (events > 0)
                    logger.LogInformation("Limpieza de seguridad: {Events} eventos de bitácora borrados", events);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Falló la limpieza de seguridad");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
