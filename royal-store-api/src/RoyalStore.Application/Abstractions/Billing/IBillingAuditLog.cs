namespace RoyalStore.Application.Abstractions.Billing;

/// <summary>
/// Structured record of every change to what a store pays: who asked, from where, when. Carries ids and amounts
/// only, never names, e-mails or documents (LGPD).
/// </summary>
public interface IBillingAuditLog
{
    /// <param name="source">Who caused it when no user did: <c>stripe-webhook</c>, <c>provisioning</c>.</param>
    void Record(Guid tenantId, string action, string detail, string? source = null);
}
