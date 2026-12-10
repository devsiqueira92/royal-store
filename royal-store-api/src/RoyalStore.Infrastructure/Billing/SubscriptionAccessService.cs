using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Billing;

namespace RoyalStore.Infrastructure.Billing;

/// <summary>
/// The store's access, cached for a minute per store: it is read on every write request. The webhook handler
/// invalidates it when the status changes, so a payment unlocks the store at once; the short expiry covers the grace
/// period running out, which no event announces.
/// </summary>
public sealed class SubscriptionAccessService(
    ITenantContext tenantContext,
    ITenantSubscriptionRepository subscriptions,
    IMemoryCache cache,
    IOptions<BillingOptions> options,
    TimeProvider timeProvider) : ISubscriptionAccessService
{
    private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(1);

    public async Task<SubscriptionAccessInfo> GetCurrentAsync(CancellationToken ct = default)
    {
        var tenantId = tenantContext.TenantId;
        var now = timeProvider.GetUtcNow();

        // Before billing starts nobody is charged, so nobody is restricted.
        if (tenantId == Guid.Empty || !options.Value.IsBillingActive(now))
            return SubscriptionAccessInfo.Unrestricted;

        var state = await cache.GetOrCreateAsync(Key(tenantId), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheFor;
            return subscriptions.GetAccessStateAsync(ct);
        });

        // No subscription (a store enrolled before billing existed, not yet backfilled): never locked out.
        if (state is null)
            return SubscriptionAccessInfo.Unrestricted;

        var grace = TimeSpan.FromDays(options.Value.GraceDays);
        var access = TenantSubscription.AccessFor(state.Status, state.PastDueSince, now, grace);
        return new SubscriptionAccessInfo(access, state.Status, state.PastDueSince, state.PastDueSince + grace);
    }

    public void Invalidate(Guid tenantId) => cache.Remove(Key(tenantId));

    private static string Key(Guid tenantId) => $"billing:access:{tenantId}";
}
