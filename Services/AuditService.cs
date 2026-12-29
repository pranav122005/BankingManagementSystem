using BankingManagementSystem.Data;
using BankingManagementSystem.Models;

namespace BankingManagementSystem.Services;

public interface IAuditService
{
    Task LogAsync(string actor, string action, string entity, string entityId, string details, CancellationToken ct = default);
}

/// <summary>
/// Centralized audit logging helper keeping audit trail entries consistent across all banking services.
/// </summary>
public sealed class AuditService(BankingDbContext db, TimeProvider timeProvider) : IAuditService
{
    public async Task LogAsync(
        string actor,
        string action,
        string entity,
        string entityId,
        string details,
        CancellationToken ct = default)
    {
        var safeActor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();
        var safeDetails = details.Length > 500 ? details[..500] : details;

        db.AuditLogs.Add(new AuditLog
        {
            Actor = safeActor,
            Action = action.Trim().ToUpperInvariant(),
            Entity = entity.Trim(),
            EntityId = entityId.Trim(),
            Details = safeDetails,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        });

        await db.SaveChangesAsync(ct);
    }
}
