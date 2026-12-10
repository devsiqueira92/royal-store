using RoyalStore.Domain.Billing;

namespace RoyalStore.Application.Abstractions.Billing;

/// <summary>
/// What the current store may do with the platform, from its subscription. Read on every write request, so the
/// answer is cached briefly per store; anything that changes the subscription's status invalidates it.
/// </summary>
public interface ISubscriptionAccessService
{
    Task<SubscriptionAccessInfo> GetCurrentAsync(CancellationToken ct = default);

    void Invalidate(Guid tenantId);
}

/// <param name="Access">Full while billing has not started, or the store has no subscription.</param>
/// <param name="PastDueSince">When the store fell behind on payment; null while in good standing.</param>
/// <param name="ReadOnlyFrom">When a store behind on payment becomes read-only (end of the grace period).</param>
public sealed record SubscriptionAccessInfo(
    SubscriptionAccess Access,
    SubscriptionStatus? Status,
    DateTimeOffset? PastDueSince,
    DateTimeOffset? ReadOnlyFrom)
{
    public static readonly SubscriptionAccessInfo Unrestricted = new(SubscriptionAccess.Full, null, null, null);
}

/// <summary>The subscription columns the access decision needs.</summary>
public sealed record SubscriptionAccessState(SubscriptionStatus Status, DateTimeOffset? PastDueSince);
