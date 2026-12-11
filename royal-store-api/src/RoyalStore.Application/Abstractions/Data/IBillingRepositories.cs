using RoyalStore.Domain.Billing;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>Plans, add-ons and coupons: platform data, the same for every store.</summary>
public interface IBillingCatalogRepository
{
    Task<SubscriptionPlan?> GetDefaultPlanAsync(CancellationToken ct = default);
    Task<SubscriptionPlan?> GetPlanAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<SubscriptionPlan>> GetPlansAsync(CancellationToken ct = default);
    Task<bool> PlanCodeExistsAsync(string code, CancellationToken ct = default);
    Task AddPlanAsync(SubscriptionPlan plan, CancellationToken ct = default);

    Task<IntegrationAddon?> GetAddonByCodeAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<IntegrationAddon>> GetAddonsAsync(bool activeOnly, CancellationToken ct = default);
    Task<bool> AddonCodeExistsAsync(string code, CancellationToken ct = default);
    Task AddAddonAsync(IntegrationAddon addon, CancellationToken ct = default);

    Task<Coupon?> GetCouponByCodeAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Coupon>> GetCouponsAsync(CancellationToken ct = default);
    Task AddCouponAsync(Coupon coupon, CancellationToken ct = default);
}

/// <summary>The current store's subscription. Tenant-filtered like every store read.</summary>
public interface ITenantSubscriptionRepository
{
    /// <summary>With its add-ons and discounts.</summary>
    Task<TenantSubscription?> GetCurrentAsync(CancellationToken ct = default);

    /// <summary>Only the status columns of the current store's subscription (no tracking, no children).</summary>
    Task<Abstractions.Billing.SubscriptionAccessState?> GetAccessStateAsync(CancellationToken ct = default);
    Task AddAsync(TenantSubscription subscription, CancellationToken ct = default);

    /// <summary>
    /// How many stores were ever granted the founder (lifetime) discount, in force or ended: an ended one still holds
    /// its slot. Crosses tenants by design: the slots are shared by every store, and only a count leaves the query.
    /// </summary>
    Task<int> CountFounderStoresAsync(CancellationToken ct = default);

    /// <summary>
    /// The store a provider subscription or customer belongs to. Crosses tenants by design: a webhook carries no
    /// tenant, and this only answers which one to open; the subscription itself is then read through the filter.
    /// </summary>
    Task<Guid?> FindTenantIdAsync(string? subscriptionId, string? customerId, CancellationToken ct = default);
}

/// <summary>Webhook events already handled (<c>StripeWebhookEventsProcessed</c>).</summary>
public interface IStripeWebhookEventRepository
{
    /// <summary>
    /// Claims the event inside the current transaction. False when it was already handled, or is being handled by
    /// a concurrent delivery that commits first.
    /// </summary>
    Task<bool> TryClaimAsync(string eventId, string type, DateTimeOffset occurredAt, DateTimeOffset now,
        CancellationToken ct = default);

    Task SetOutcomeAsync(string eventId, Guid? tenantId, WebhookEventOutcome outcome, CancellationToken ct = default);
}
