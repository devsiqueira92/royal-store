using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>Who caused a subscription change.</summary>
public enum SubscriptionEventSource
{
    /// <summary>Stripe reported it (webhook or a provider answer).</summary>
    Provider = 1,
    /// <summary>The store's admin asked for it in the app.</summary>
    Store = 2,
    /// <summary>The platform itself (backfill, workers).</summary>
    Platform = 3,
}

/// <summary>Event types of the subscription history. Same names as the billing audit log.</summary>
public static class SubscriptionEventTypes
{
    public const string StatusChanged = "subscription.status_changed";
    public const string CancellationScheduled = "subscription.cancellation_scheduled";
    public const string CancellationWithdrawn = "subscription.cancellation_withdrawn";
    public const string PaymentSucceeded = "invoice.paid";
    public const string PaymentFailed = "invoice.payment_failed";
    public const string AddonActivated = "addon.activated";
    public const string AddonRemoved = "addon.removed";
    public const string DiscountApplied = "discount.applied";
    public const string DiscountEnded = "discount.ended";
    /// <summary>Starting point written by the migration for subscriptions that predate the history.</summary>
    public const string Backfilled = "subscription.backfilled";
}

/// <summary>
/// One line of a store's subscription history: append-only, never updated. Status changes carry both ends, so
/// churn, delinquency and trial conversion can be measured from this table alone.
/// </summary>
public sealed class TenantSubscriptionEvent : Entity, IAuditableEntity
{
    public const int TypeMaxLength = 64;
    public const int DetailMaxLength = 500;

    public Guid TenantId { get; private set; }
    public Guid TenantSubscriptionId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public SubscriptionStatus? FromStatus { get; private set; }
    public SubscriptionStatus? ToStatus { get; private set; }
    public string? Detail { get; private set; }
    public SubscriptionEventSource Source { get; private set; }

    /// <summary>When it happened (provider time for provider events), not when it was saved.</summary>
    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private TenantSubscriptionEvent() : base(Guid.NewGuid()) { }

    internal TenantSubscriptionEvent(Guid tenantId, Guid subscriptionId, string type, SubscriptionEventSource source,
        DateTimeOffset occurredAt, SubscriptionStatus? fromStatus, SubscriptionStatus? toStatus, string? detail)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        TenantSubscriptionId = subscriptionId;
        Type = type;
        Source = source;
        OccurredAt = occurredAt;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Detail = detail is { Length: > DetailMaxLength } ? detail[..DetailMaxLength] : detail;
    }
}
