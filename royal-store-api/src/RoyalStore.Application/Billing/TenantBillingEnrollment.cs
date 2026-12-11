using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Billing;

namespace RoyalStore.Application.Billing;

/// <summary>
/// Enrolls a store in the default plan and, while founder slots remain, grants it the founder discount. Only local
/// rows: the provider customer and subscription are created afterwards by the provisioning worker, so registration
/// never waits on (or fails because of) Stripe.
/// <para>
/// Founder: one of the first <see cref="BillingOptions.FounderSlots"/> stores to get the discount. A store gets it once:
/// when its subscription is canceled the discount ends with it and is never granted again, and its slot stays taken.
/// Two stores enrolled at the very same moment for the last slot may both get it: accepted, the count is not locked.
/// </para>
/// </summary>
public sealed class TenantBillingEnrollment(
    IBillingCatalogRepository catalog,
    ITenantSubscriptionRepository subscriptions,
    IOptions<BillingOptions> options,
    ILogger<TenantBillingEnrollment> logger)
{
    /// <summary>Adds the store's subscription (not saved). Null when the catalog has no default plan yet.</summary>
    public async Task<TenantSubscription?> EnrollAsync(Guid tenantId, string email, DateTimeOffset now,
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
        await GrantFounderIfEligibleAsync(subscription, now, ct);
        await subscriptions.AddAsync(subscription, ct);
        return subscription;
    }

    /// <summary>
    /// Grants the founder discount to a store that never had it, while slots remain (not saved, not pushed to the
    /// provider). Null when nothing was granted.
    /// </summary>
    public async Task<TenantDiscount?> GrantFounderIfEligibleAsync(TenantSubscription subscription,
        DateTimeOffset now, CancellationToken ct)
    {
        if (HadFounderDiscount(subscription))
            return null;

        var slots = options.Value.FounderSlots;
        if (slots <= 0 || await subscriptions.CountFounderStoresAsync(ct) >= slots)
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

    /// <summary>In force or ended: either way the store already had its turn.</summary>
    public static bool HadFounderDiscount(TenantSubscription subscription) =>
        subscription.Discounts.Any(d => d.Kind == CouponKind.Lifetime);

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
}
