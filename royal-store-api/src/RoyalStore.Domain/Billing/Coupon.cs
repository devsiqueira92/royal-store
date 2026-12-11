using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>
/// A discount the platform offers, mirrored as a Stripe coupon. Platform data: no TenantId.
/// <list type="bullet">
/// <item><see cref="CouponKind.Lifetime"/>: the founder discount, <c>forever</c> (as long as the subscription lasts), on
/// the basic plan only: the Stripe coupon applies to the plan's product, so add-ons are billed at full price. Granted
/// automatically to the first stores (founder slots); never redeemed by code.</item>
/// <item><see cref="CouponKind.Campaign"/>: <c>once</c> or <c>repeating</c> for some months, redeemed by code within
/// its window. <see cref="IsStackable"/> says whether it may sit alongside a lifetime discount.</item>
/// </list>
/// </summary>
public sealed class Coupon : Entity, IAuditableEntity
{
    public const int CodeMaxLength = 40;
    public const int NameMaxLength = 100;
    public const int MaxDurationInMonths = 36;

    /// <summary>What the store types to redeem a campaign. Unique.</summary>
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public CouponKind Kind { get; private set; }

    /// <summary>Exactly one of this and <see cref="AmountOffInCents"/> is set.</summary>
    public decimal? PercentOff { get; private set; }
    public long? AmountOffInCents { get; private set; }
    public string Currency { get; private set; } = BillingMoney.DefaultCurrency;

    public CouponDuration Duration { get; private set; }
    public int? DurationInMonths { get; private set; }

    /// <summary>A campaign that may be combined with the store's lifetime discount. Lifetime coupons: always true.</summary>
    public bool IsStackable { get; private set; }

    public DateTimeOffset? ValidFrom { get; private set; }
    public DateTimeOffset? ValidUntil { get; private set; }

    /// <summary>The Stripe coupon id, once created there. Redeemable only after that.</summary>
    public string? StripeCouponId { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private Coupon() : base(Guid.NewGuid()) { }

    public static Result<Coupon> Create(string code, string name, CouponKind kind, decimal? percentOff,
        long? amountOffInCents, CouponDuration duration, int? durationInMonths, bool isStackable,
        DateTimeOffset? validFrom, DateTimeOffset? validUntil)
    {
        var normalizedCode = BillingCode.Normalize(code, CodeMaxLength, "coupon");
        if (normalizedCode.IsFailure)
            return normalizedCode.Error;

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > NameMaxLength)
            return Error.Validation("coupon.invalid_name", $"Name is required and must not exceed {NameMaxLength} characters.");

        if (!Enum.IsDefined(kind) || !Enum.IsDefined(duration))
            return Error.Validation("coupon.invalid_kind", "Kind or duration is invalid.");

        if (percentOff.HasValue == amountOffInCents.HasValue)
            return Error.Validation("coupon.discount_required", "Set either a percentage or a fixed amount, not both.");

        if (percentOff is <= 0 or > 100)
            return Error.Validation("coupon.invalid_percent", "Percentage must be greater than 0 and at most 100.");

        if (amountOffInCents is <= 0)
            return Error.Validation("coupon.invalid_amount", "Amount must be greater than zero.");

        // Lifetime means forever; a campaign always ends.
        if (kind == CouponKind.Lifetime && duration != CouponDuration.Forever)
            return Error.Validation("coupon.lifetime_must_be_forever", "A lifetime coupon lasts forever.");

        if (kind == CouponKind.Campaign && duration == CouponDuration.Forever)
            return Error.Validation("coupon.campaign_cannot_be_forever", "A campaign coupon lasts once or some months.");

        if (duration == CouponDuration.Repeating)
        {
            if (durationInMonths is null or < 1 or > MaxDurationInMonths)
                return Error.Validation("coupon.invalid_months",
                    $"A repeating coupon lasts between 1 and {MaxDurationInMonths} months.");
        }
        else if (durationInMonths is not null)
        {
            return Error.Validation("coupon.months_only_when_repeating", "Months apply only to a repeating coupon.");
        }

        if (validFrom is not null && validUntil is not null && validUntil <= validFrom)
            return Error.Validation("coupon.invalid_window", "The coupon must end after it starts.");

        return new Coupon
        {
            Code = normalizedCode.Value,
            Name = name.Trim(),
            Kind = kind,
            PercentOff = percentOff,
            AmountOffInCents = amountOffInCents,
            Duration = duration,
            DurationInMonths = durationInMonths,
            IsStackable = kind == CouponKind.Lifetime || isStackable,
            ValidFrom = validFrom,
            ValidUntil = validUntil,
            IsActive = true,
        };
    }

    public Result LinkStripeCoupon(string stripeCouponId)
    {
        if (string.IsNullOrWhiteSpace(stripeCouponId))
            return Result.Failure(Error.Validation("coupon.provider_id_required", "Stripe coupon id is required."));

        StripeCouponId = stripeCouponId.Trim();
        return Result.Success();
    }

    /// <summary>Whether a store may redeem it by code now.</summary>
    public Result EnsureRedeemable(DateTimeOffset now)
    {
        if (Kind == CouponKind.Lifetime)
            return Result.Failure(Error.Validation("coupon.not_redeemable", "This discount cannot be redeemed by code."));

        if (!IsActive || StripeCouponId is null)
            return Result.Failure(Error.NotFound("coupon.not_found", "Coupon not found."));

        if ((ValidFrom is not null && now < ValidFrom) || (ValidUntil is not null && now >= ValidUntil))
            return Result.Failure(Error.Validation("coupon.expired", "This coupon is not valid now."));

        return Result.Success();
    }
}
