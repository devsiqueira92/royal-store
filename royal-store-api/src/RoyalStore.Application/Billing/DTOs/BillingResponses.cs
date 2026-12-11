using RoyalStore.Domain.Billing;

namespace RoyalStore.Application.Billing.DTOs;

public sealed record SubscriptionAddonResponse(
    string Code,
    AddonStatus Status,
    long AmountInCents,
    DateTimeOffset RequestedAt,
    DateTimeOffset? ActivatedAt,
    DateTimeOffset? RemovedAt)
{
    public static SubscriptionAddonResponse From(TenantSubscriptionAddon addon) => new(
        addon.AddonCode, addon.Status, addon.AmountInCents, addon.RequestedAt, addon.ActivatedAt, addon.RemovedAt);
}

public sealed record SubscriptionDiscountResponse(
    string CouponCode,
    CouponKind Kind,
    DiscountStatus Status,
    DateTimeOffset GrantedAt,
    DateTimeOffset? EndedAt,
    decimal? PercentOff,
    long? AmountOffInCents)
{
    /// <summary><paramref name="coupon"/> null (removed from the catalog): the amounts are unknown.</summary>
    public static SubscriptionDiscountResponse From(TenantDiscount discount, Coupon? coupon) => new(
        discount.CouponCode, discount.Kind, discount.Status, discount.GrantedAt, discount.EndedAt,
        coupon?.PercentOff, coupon?.AmountOffInCents);
}

/// <summary>
/// The store's subscription. No provider ids: the store never needs them. <c>IsFounder</c>: a lifetime discount is
/// in force. <c>MonthlyAmountInCents</c>: plan plus add-ons in use; <c>DiscountedMonthlyAmountInCents</c>: that after
/// the discounts in force: the lifetime (founder) one on the plan only, then campaigns on the total (an estimate:
/// Stripe's invoice is the reference).
/// </summary>
public sealed record SubscriptionResponse(
    string PlanCode,
    string PlanName,
    long PlanAmountInCents,
    string Currency,
    SubscriptionStatus Status,
    DateTimeOffset? TrialEndsAt,
    DateTimeOffset? CurrentPeriodEndsAt,
    bool CancelAtPeriodEnd,
    bool IsFounder,
    long MonthlyAmountInCents,
    long DiscountedMonthlyAmountInCents,
    IReadOnlyList<SubscriptionAddonResponse> Addons,
    IReadOnlyList<SubscriptionDiscountResponse> Discounts)
{
    /// <param name="plan">Null (deleted from the catalog): its code stands in for the name.</param>
    /// <param name="coupons">The catalog coupons, by id, for the discount amounts.</param>
    public static SubscriptionResponse From(TenantSubscription subscription, SubscriptionPlan? plan,
        IReadOnlyDictionary<Guid, Coupon> coupons)
    {
        var planAmount = plan?.AmountInCents ?? 0;
        var addonsAmount = subscription.Addons.Where(a => a.IsUsable).Sum(a => a.AmountInCents);
        var monthly = planAmount + addonsAmount;

        var inForce = subscription.Discounts.Where(d => d.IsInForce).ToList();
        var discountedPlan = ApplyAll(planAmount, inForce.Where(d => d.Kind == CouponKind.Lifetime), coupons);
        var discounted = ApplyAll(discountedPlan + addonsAmount, inForce.Where(d => d.Kind != CouponKind.Lifetime), coupons);

        return new SubscriptionResponse(
            subscription.PlanCode,
            plan?.Name ?? subscription.PlanCode,
            planAmount,
            plan?.Currency ?? BillingMoney.DefaultCurrency,
            subscription.Status,
            subscription.TrialEndsAt,
            subscription.CurrentPeriodEndsAt,
            subscription.CancelAtPeriodEnd,
            inForce.Any(d => d.Kind == CouponKind.Lifetime),
            monthly,
            (long)Math.Round(discounted, MidpointRounding.AwayFromZero),
            subscription.Addons.Where(a => a.Status != AddonStatus.Removed).Select(SubscriptionAddonResponse.From).ToList(),
            subscription.Discounts
                .Select(d => SubscriptionDiscountResponse.From(d, coupons.GetValueOrDefault(d.CouponId)))
                .ToList());
    }

    private static decimal ApplyAll(decimal amount, IEnumerable<TenantDiscount> discounts,
        IReadOnlyDictionary<Guid, Coupon> coupons) =>
        discounts.Aggregate(amount, (total, discount) =>
            coupons.TryGetValue(discount.CouponId, out var coupon) ? Apply(total, coupon) : total);

    private static decimal Apply(decimal amount, Coupon coupon) =>
        coupon.PercentOff is { } percent
            ? amount * (100m - percent) / 100m
            : Math.Max(0m, amount - (coupon.AmountOffInCents ?? 0));
}

public sealed record AddonCatalogItemResponse(
    string Code, string Name, string Description, long AmountInCents, string Currency, bool IsActive)
{
    public static AddonCatalogItemResponse From(IntegrationAddon addon) => new(
        addon.Code, addon.Name, addon.Description, addon.AmountInCents, addon.Currency, addon.IsActive);
}

public sealed record PlanResponse(
    Guid Id, string Code, string Name, string StripePriceId, long AmountInCents, string Currency,
    int TrialDays, bool IsDefault, bool IsActive)
{
    public static PlanResponse From(SubscriptionPlan plan) => new(
        plan.Id, plan.Code, plan.Name, plan.StripePriceId, plan.AmountInCents, plan.Currency,
        plan.TrialDays, plan.IsDefault, plan.IsActive);
}

public sealed record CouponResponse(
    Guid Id, string Code, string Name, CouponKind Kind, decimal? PercentOff, long? AmountOffInCents,
    CouponDuration Duration, int? DurationInMonths, bool IsStackable, DateTimeOffset? ValidFrom,
    DateTimeOffset? ValidUntil, string? StripeCouponId, bool IsActive)
{
    public static CouponResponse From(Coupon coupon) => new(
        coupon.Id, coupon.Code, coupon.Name, coupon.Kind, coupon.PercentOff, coupon.AmountOffInCents,
        coupon.Duration, coupon.DurationInMonths, coupon.IsStackable, coupon.ValidFrom, coupon.ValidUntil,
        coupon.StripeCouponId, coupon.IsActive);
}

public sealed record PortalSessionResponse(string Url);

/// <summary>What the browser needs to mount the embedded Checkout. <c>PublishableKey</c> null: mock provider.</summary>
public sealed record PaymentMethodSessionResponse(string ClientSecret, string? PublishableKey);

public sealed record InvoicePaymentResponse(string ClientSecret, string? PublishableKey, long AmountInCents, string Currency);
