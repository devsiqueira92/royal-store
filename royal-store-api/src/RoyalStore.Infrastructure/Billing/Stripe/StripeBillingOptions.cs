namespace RoyalStore.Infrastructure.Billing.Stripe;

/// <summary>Section <c>Billing:Stripe</c>. Secrets come from user secrets / App Service settings, never appsettings.</summary>
public sealed class StripeBillingOptions
{
    public const string Section = "Billing:Stripe";

    /// <summary><c>sk_live_…</c> / <c>sk_test_…</c> (or a restricted <c>rk_…</c> key).</summary>
    public string SecretKey { get; init; } = string.Empty;

    /// <summary>
    /// <c>pk_live_…</c> / <c>pk_test_…</c>: public by design, sent to the browser to mount the embedded Checkout.
    /// </summary>
    public string PublishableKey { get; init; } = string.Empty;

    /// <summary>The endpoint's signing secret, <c>whsec_…</c>.</summary>
    public string WebhookSecret { get; init; } = string.Empty;

    /// <summary>Seconds an event's signature timestamp may be old (replay window). Stripe's default: 300.</summary>
    public long WebhookToleranceSeconds { get; init; } = 300;
}
