using BankingManagementSystem.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BankingManagementSystem.Infrastructure;

/// <summary>
/// Verifies SQLite database connectivity by executing a lightweight scalar query.
/// </summary>
public sealed class SqliteHealthCheck(BankingDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await db.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
                return HealthCheckResult.Unhealthy("Unable to connect to SQLite database.");

            await db.Database.ExecuteSqlRawAsync("SELECT 1;", cancellationToken);
            return HealthCheckResult.Healthy("SQLite database is reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SQLite connectivity check failed.", ex);
        }
    }
}
