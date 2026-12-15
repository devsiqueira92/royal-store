using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Billing;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Billing;

/// <summary>
/// Reads the store's usable add-ons straight from its subscription items (tenant query filter): the same rule as
/// <see cref="TenantSubscriptionAddon.IsUsable"/>, so an add-on counts from the provider's confirmation until its
/// removal is confirmed. Not cached: activation and removal arrive by webhook and must take effect at once.
/// </summary>
public sealed class TenantAddonAccess(RoyalStoreContext context) : ITenantAddonAccess
{
    public Task<bool> HasAsync(string addonCode, CancellationToken ct = default) =>
        Usable().AnyAsync(a => a.AddonCode == addonCode, ct);

    public async Task<IReadOnlyList<string>> GetUsableCodesAsync(CancellationToken ct = default) =>
        await Usable().Select(a => a.AddonCode).Distinct().ToListAsync(ct);

    private IQueryable<TenantSubscriptionAddon> Usable() =>
        context.TenantSubscriptionAddons
            .AsNoTracking()
            .Where(a => a.Status == AddonStatus.Active || a.Status == AddonStatus.PendingRemoval);
}
