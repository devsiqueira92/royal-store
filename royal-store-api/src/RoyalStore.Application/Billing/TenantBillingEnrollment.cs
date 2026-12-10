using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Billing;

namespace RoyalStore.Application.Billing;

/// <summary>
/// Enrolls a store in the default plan and, when it is a founder, grants the lifetime founder discount. Only local
/// rows: the provider customer and subscription are created afterwards by the provisioning worker, so registration
/// never waits on (or fails because of) Stripe.
/// <para>
/// Founder: registered before <see cref="BillingOptions.LaunchDate"/> (null = not launched yet, everyone), or on the
/// launch waitlist.
/// </para>
/// </summary>
public sealed class TenantBillingEnrollment(
    IBillingCatalogRepository catalog,
    ITenantSubscriptionRepository subscriptions,
    ILaunchRepository launch,
    IOptions<BillingOptions> options,
    ILogger<TenantBillingEnrollment> logger)
{
    /// <summary>Adds the store's subscription (not saved). Null when the catalog has no default plan yet.</summary>
    public async Task<TenantSubscription?> EnrollAsync(Guid tenantId, string email, DateTimeOffset registeredAt,
        CancellationToken ct)
    {
        var plan = await catalog.GetDefaultPlanAsync(ct);
        if (plan is null)
        {
            // Registration must not depend on the catalog being set up: the provisioning worker enrolls it later.
            logger.LogWarning("No default billing plan: tenant {TenantId} registered without a subscription.", tenantId);
            return null;
        }

        var enrollment = TenantSubscription.Enroll(tenantId, plan, email);
        if (enrollment.IsFailure)
        {
            logger.LogWarning("Tenant {TenantId} could not be enrolled: {Error}.", tenantId, enrollment.Error.Code);
            return null;
        }

        var subscription = enrollment.Value;
        await GrantFounderIfEligibleAsync(subscription, email, registeredAt, registeredAt, ct);
        await subscriptions.AddAsync(subscription, ct);
        return subscription;
    }

    /// <summary>
    /// Grants the founder discount to an eligible store that has no lifetime discount yet (not saved, not pushed to
    /// the provider). Null when nothing was granted.
    /// </summary>
    public async Task<TenantDiscount?> GrantFounderIfEligibleAsync(TenantSubscription subscription, string email,
        DateTimeOffset registeredAt, DateTimeOffset now, CancellationToken ct)
    {
        if (subscription.Discounts.Any(d => d.IsInForce && d.Kind == CouponKind.Lifetime))
            return null;

        if (!await IsFounderAsync(email, registeredAt, ct))
            return null;

        var coupon = await GetFounderCouponAsync(ct);
        if (coupon is null)
            return null;

        var granted = subscription.GrantDiscount(coupon, now);
        if (granted.IsFailure)
        {
            logger.LogWarning("Founder discount not granted to tenant {TenantId}: {Error}.",
                subscription.TenantId, granted.Error.Code);
            return null;
        }

        return granted.Value;
    }

    private async Task<Coupon?> GetFounderCouponAsync(CancellationToken ct)
    {
        var code = options.Value.FounderCouponCode;
        if (string.IsNullOrWhiteSpace(code))
            return null;

        var coupon = await catalog.GetCouponByCodeAsync(code.Trim().ToUpperInvariant(), ct);
        if (coupon is { Kind: CouponKind.Lifetime, IsActive: true, StripeCouponId: not null })
            return coupon;

        logger.LogWarning("Founder coupon {CouponCode} is missing, inactive or not lifetime.", code);
        return null;
    }

    private async Task<bool> IsFounderAsync(string email, DateTimeOffset registeredAt, CancellationToken ct) =>
        options.Value.IsFounderRegistration(registeredAt) || await launch.IsSignedUpAsync(email, null, ct);
}
