namespace RoyalStore.Domain.Billing;

/// <summary>
/// The subscription as the provider reported it at <see cref="OccurredAt"/> (an API answer or a webhook event).
/// </summary>
/// <param name="ItemIds">Subscription items (<c>si_…</c>) present, base plan included.</param>
/// <param name="CouponIds">Stripe coupons currently discounting the subscription.</param>
/// <param name="TenantId">The <c>tenant_id</c> metadata the platform set on it, when present.</param>
public sealed record ProviderSubscriptionSnapshot(
    string SubscriptionId,
    string CustomerId,
    SubscriptionStatus Status,
    DateTimeOffset? TrialEndsAt,
    DateTimeOffset? CurrentPeriodEndsAt,
    bool CancelAtPeriodEnd,
    IReadOnlyCollection<string> ItemIds,
    IReadOnlyCollection<string> CouponIds,
    Guid? TenantId,
    DateTimeOffset OccurredAt);

/// <summary>What changed on a store's subscription, for the audit log.</summary>
public sealed record SubscriptionChange(string Action, string Detail);
