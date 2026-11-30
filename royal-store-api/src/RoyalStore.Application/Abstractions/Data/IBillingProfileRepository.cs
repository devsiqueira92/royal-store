using RoyalStore.Domain.Billing;

namespace RoyalStore.Application.Abstractions.Data;

public interface IBillingProfileRepository
{
    /// <summary>The current tenant's billing profile (one per tenant), or null when not filled in yet.</summary>
    Task<BillingProfile?> GetCurrentAsync(CancellationToken ct = default);
    Task AddAsync(BillingProfile profile, CancellationToken ct = default);
}
