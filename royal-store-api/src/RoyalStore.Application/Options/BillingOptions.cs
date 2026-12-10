namespace RoyalStore.Application.Options;

/// <summary>Section <c>Billing</c>.</summary>
public sealed class BillingOptions
{
    public const string Section = "Billing";

    /// <summary><c>Stripe</c> bills for real (section <c>Billing:Stripe</c>); anything else, the in-memory mock.</summary>
    public string Provider { get; init; } = "Mock";

    /// <summary>Lifetime coupon granted to founders (seeded from <see cref="BillingCatalogOptions.FounderCoupon"/>).</summary>
    public string FounderCouponCode { get; init; } = "FOUNDER";

    /// <summary>
    /// Public launch. Stores registered before it are founders. Null: not launched yet, so every store that
    /// registers (and every store that already exists) is a founder. Set it on launch day.
    /// </summary>
    public DateTimeOffset? LaunchDate { get; init; }

    /// <summary>
    /// Start of billing. Before it no store is provisioned at the provider: subscriptions stay pending, so no trial
    /// runs and nothing is invoiced; from it, every pending store is provisioned and its trial counts from then.
    /// Null: provision right away (development and tests).
    /// </summary>
    public DateTimeOffset? ActivationDate { get; init; }

    /// <summary>
    /// Days a store behind on payment keeps full use, with a warning, before it becomes read-only (it can still read
    /// everything and pay). Counted from when the subscription fell past due.
    /// </summary>
    public int GraceDays { get; init; } = 7;

    /// <summary>Where the Customer Portal sends the store back.</summary>
    public string PortalReturnUrl { get; init; } = string.Empty;

    /// <summary>Provisioning attempts before a store is left for someone to look at.</summary>
    public int MaxProvisioningAttempts { get; init; } = 10;

    public int ProvisioningIntervalMinutes { get; init; } = 1;

    public BillingCatalogOptions Catalog { get; init; } = new();

    /// <summary>Whether a store registered at <paramref name="registeredAt"/> is a founder.</summary>
    public bool IsFounderRegistration(DateTimeOffset registeredAt) => LaunchDate is null || registeredAt < LaunchDate;

    /// <summary>Whether billing has started at <paramref name="now"/> (see <see cref="ActivationDate"/>).</summary>
    public bool IsBillingActive(DateTimeOffset now) => ActivationDate is null || now >= ActivationDate;
}

/// <summary>
/// Section <c>Billing:Catalog</c>: the plan and the founder coupon recorded at startup when missing (by code). Both
/// are created in the Stripe dashboard; this app only links them by id and never changes Stripe's catalog.
/// </summary>
public sealed class BillingCatalogOptions
{
    public BasicPlanOptions BasicPlan { get; init; } = new();
    public FounderCouponOptions FounderCoupon { get; init; } = new();
}

public sealed class BasicPlanOptions
{
    public string Code { get; init; } = "basic";
    public string Name { get; init; } = "Básico";
    public long AmountInCents { get; init; } = 12_990;

    /// <summary>
    /// The Stripe recurring price (<c>price_…</c>) of R$ 129,90/month, created in the Stripe dashboard. Empty with the
    /// mock provider: a fake id is used. Empty with Stripe: the plan is not seeded (logged).
    /// </summary>
    public string StripePriceId { get; init; } = string.Empty;

    /// <summary>
    /// Days before the first charge. Stores register without a card: after the trial the invoice opens and the
    /// store pays it through the Customer Portal. Zero would leave a card-less subscription <c>incomplete</c>.
    /// </summary>
    public int TrialDays { get; init; } = 14;
}

public sealed class FounderCouponOptions
{
    public string Name { get; init; } = "Founder";
    public decimal PercentOff { get; init; } = 40m;

    /// <summary>
    /// The Stripe coupon id (40% off, forever), created in the Stripe dashboard. Empty with the mock provider: a fake
    /// id is used. Empty with Stripe: the coupon is not seeded (logged).
    /// </summary>
    public string StripeCouponId { get; init; } = string.Empty;
}
