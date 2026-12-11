using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Billing;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class BillingCatalogRepository(RoyalStoreContext context) : IBillingCatalogRepository
{
    public Task<SubscriptionPlan?> GetDefaultPlanAsync(CancellationToken ct = default) =>
        context.SubscriptionPlans.FirstOrDefaultAsync(p => p.IsDefault && p.IsActive, ct);

    public Task<SubscriptionPlan?> GetPlanAsync(Guid id, CancellationToken ct = default) =>
        context.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<SubscriptionPlan>> GetPlansAsync(CancellationToken ct = default) =>
        await context.SubscriptionPlans.OrderBy(p => p.Code).ToListAsync(ct);

    public Task<bool> PlanCodeExistsAsync(string code, CancellationToken ct = default) =>
        context.SubscriptionPlans.AnyAsync(p => p.Code == code, ct);

    public async Task AddPlanAsync(SubscriptionPlan plan, CancellationToken ct = default) =>
        await context.SubscriptionPlans.AddAsync(plan, ct);

    public Task<IntegrationAddon?> GetAddonByCodeAsync(string code, CancellationToken ct = default) =>
        context.IntegrationAddons.FirstOrDefaultAsync(a => a.Code == code, ct);

    public async Task<IReadOnlyList<IntegrationAddon>> GetAddonsAsync(bool activeOnly, CancellationToken ct = default) =>
        await context.IntegrationAddons.Where(a => !activeOnly || a.IsActive).OrderBy(a => a.Name).ToListAsync(ct);

    public Task<bool> AddonCodeExistsAsync(string code, CancellationToken ct = default) =>
        context.IntegrationAddons.AnyAsync(a => a.Code == code, ct);

    public async Task AddAddonAsync(IntegrationAddon addon, CancellationToken ct = default) =>
        await context.IntegrationAddons.AddAsync(addon, ct);

    public Task<Coupon?> GetCouponByCodeAsync(string code, CancellationToken ct = default) =>
        context.Coupons.FirstOrDefaultAsync(c => c.Code == code, ct);

    public async Task<IReadOnlyList<Coupon>> GetCouponsAsync(CancellationToken ct = default) =>
        await context.Coupons.OrderBy(c => c.Code).ToListAsync(ct);

    public async Task AddCouponAsync(Coupon coupon, CancellationToken ct = default) =>
        await context.Coupons.AddAsync(coupon, ct);
}

public sealed class TenantSubscriptionRepository(RoyalStoreContext context) : ITenantSubscriptionRepository
{
    // The tenant query filter narrows the table to the current store, whose subscription is unique.
    public Task<TenantSubscription?> GetCurrentAsync(CancellationToken ct = default) =>
        context.TenantSubscriptions
            .Include(s => s.Addons)
            .Include(s => s.Discounts)
            .AsSplitQuery()
            .FirstOrDefaultAsync(ct);

    public Task<SubscriptionAccessState?> GetAccessStateAsync(CancellationToken ct = default) =>
        context.TenantSubscriptions
            .AsNoTracking()
            .Select(s => new SubscriptionAccessState(s.Status, s.PastDueSince))
            .FirstOrDefaultAsync(ct);

    public async Task AddAsync(TenantSubscription subscription, CancellationToken ct = default) =>
        await context.TenantSubscriptions.AddAsync(subscription, ct);

    public Task<int> CountFounderStoresAsync(CancellationToken ct = default) =>
        context.TenantDiscounts
            .IgnoreQueryFilters()
            .Where(d => d.Kind == CouponKind.Lifetime)
            .Select(d => d.TenantId)
            .Distinct()
            .CountAsync(ct);

    public async Task<Guid?> FindTenantIdAsync(string? subscriptionId, string? customerId, CancellationToken ct = default)
    {
        if (subscriptionId is null && customerId is null)
            return null;

        // IgnoreQueryFilters only to learn which store to open: a webhook has no tenant. Only the TenantId leaves
        // this query; the subscription is then read through the filter inside that store's scope.
        var tenantIds = await context.TenantSubscriptions
            .IgnoreQueryFilters()
            .Where(s => (subscriptionId != null && s.StripeSubscriptionId == subscriptionId)
                        || (customerId != null && s.StripeCustomerId == customerId))
            .Select(s => s.TenantId)
            .Distinct()
            .Take(2)
            .ToListAsync(ct);

        // Subscription and customer of two different stores: trust neither.
        return tenantIds.Count == 1 ? tenantIds[0] : null;
    }
}

public sealed class StripeWebhookEventRepository(RoyalStoreContext context) : IStripeWebhookEventRepository
{
    public async Task<bool> TryClaimAsync(string eventId, string type, DateTimeOffset occurredAt, DateTimeOffset now,
        CancellationToken ct = default)
    {
        // ON CONFLICT DO NOTHING on the unique EventId: a concurrent delivery of the same event waits for this
        // transaction and then inserts nothing (or claims it, if this one rolled back).
        var inserted = await context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "StripeWebhookEventsProcessed" ("Id", "EventId", "Type", "TenantId", "Outcome", "OccurredAt", "ProcessedAt")
            VALUES ({Guid.NewGuid()}, {eventId}, {Truncate(type)}, {null}, {(int)WebhookEventOutcome.Processed}, {occurredAt}, {now})
            ON CONFLICT ("EventId") DO NOTHING
            """, ct);

        return inserted == 1;
    }

    public Task SetOutcomeAsync(string eventId, Guid? tenantId, WebhookEventOutcome outcome, CancellationToken ct = default) =>
        context.StripeWebhookEvents
            .Where(e => e.EventId == eventId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(e => e.TenantId, tenantId)
                .SetProperty(e => e.Outcome, outcome), ct);

    private static string Truncate(string type) =>
        type.Length > StripeWebhookEvent.TypeMaxLength ? type[..StripeWebhookEvent.TypeMaxLength] : type;
}
