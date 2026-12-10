using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Services;

namespace RoyalStore.Infrastructure.Billing;

/// <summary>
/// Billing changes as structured log events (Serilog picks up the named properties): tenant, action, detail,
/// requesting user id, client IP and time. Only ids, codes and amounts are written; never names, e-mails,
/// documents or card data. The user id is the opaque Identity id, not the login.
/// </summary>
public sealed class BillingAuditLog(
    ICurrentUserService currentUser,
    IClientContext clientContext,
    TimeProvider timeProvider,
    ILogger<BillingAuditLog> logger) : IBillingAuditLog
{
    public void Record(Guid tenantId, string action, string detail, string? source = null)
    {
        var userId = currentUser.CurrentUserId;
        var requestedBy = userId ?? $"system:{source ?? "unknown"}";
        var ip = userId is null ? null : clientContext.Current.IpAddress;

        logger.LogInformation(
            "BillingAudit {BillingAction} tenant {TenantId}: {BillingDetail}. RequestedBy {RequestedBy} from {ClientIp} at {OccurredAt}",
            action, tenantId, detail, requestedBy, ip ?? "n/a", timeProvider.GetUtcNow());
    }
}
