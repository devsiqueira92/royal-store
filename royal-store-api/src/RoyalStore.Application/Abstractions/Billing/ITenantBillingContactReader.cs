namespace RoyalStore.Application.Abstractions.Billing;

/// <summary>Where a store that registered before billing existed receives its billing e-mails.</summary>
public interface ITenantBillingContactReader
{
    /// <summary>The store owner's e-mail (its first admin), else the finance e-mail of its billing profile.</summary>
    Task<string?> GetBillingEmailAsync(Guid tenantId, CancellationToken ct = default);
}
