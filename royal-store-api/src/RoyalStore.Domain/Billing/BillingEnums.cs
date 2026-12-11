namespace RoyalStore.Domain.Billing;

/// <summary>The store's subscription, as the billing provider (Stripe) last reported it.</summary>
public enum SubscriptionStatus
{
    /// <summary>Saved locally at registration; the provider customer and subscription are still being created.</summary>
    PendingProvisioning = 0,
    Trialing = 1,
    Active = 2,
    /// <summary>A renewal failed; the provider keeps retrying.</summary>
    PastDue = 3,
    /// <summary>The provider gave up retrying; the invoice stays open.</summary>
    Unpaid = 4,
    Canceled = 5,
    /// <summary>The first payment is still required (provider <c>incomplete</c>/<c>incomplete_expired</c>).</summary>
    Incomplete = 6,
    Paused = 7,
}

/// <summary>What a store may do with the platform, from its subscription (see <c>TenantSubscription.AccessFor</c>).</summary>
public enum SubscriptionAccess
{
    Full = 0,
    /// <summary>Behind on payment, within the grace period: everything still works; the store is warned.</summary>
    Warning = 1,
    /// <summary>Past the grace period, or the subscription ended: the store can read but not change anything,
    /// except its billing, account and privacy settings.</summary>
    ReadOnly = 2,
}

public enum AddonStatus
{
    /// <summary>Requested; enabled only once the provider confirms the subscription item.</summary>
    PendingActivation = 0,
    Active = 1,
    /// <summary>Removal requested; stays usable until the provider confirms the item is gone.</summary>
    PendingRemoval = 2,
    Removed = 3,
}

public enum CouponKind
{
    /// <summary>
    /// Founder discount: as long as the subscription lasts (ends if it is canceled), on the basic plan only, granted
    /// automatically to the first stores, never redeemed by code.
    /// </summary>
    Lifetime = 0,
    /// <summary>Marketing campaign (Black Friday…): once or for some months, redeemed by code.</summary>
    Campaign = 1,
}

/// <summary>Stripe's coupon <c>duration</c>.</summary>
public enum CouponDuration
{
    Once = 0,
    Repeating = 1,
    Forever = 2,
}

public enum DiscountStatus
{
    /// <summary>Granted locally; not yet confirmed on the provider subscription.</summary>
    Pending = 0,
    Active = 1,
    /// <summary>Expired at the provider (its months ran out) or removed.</summary>
    Ended = 2,
}

/// <summary>What became of a provider webhook event.</summary>
public enum WebhookEventOutcome
{
    Processed = 0,
    /// <summary>A type the platform doesn't act on, or a store it doesn't know.</summary>
    Ignored = 1,
    /// <summary>Contradicts the store it claims to belong to; nothing was changed.</summary>
    Rejected = 2,
}
