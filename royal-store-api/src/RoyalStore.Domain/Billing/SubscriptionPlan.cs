using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>
/// The core plan every store subscribes to (access to the POS and back office). Platform data: no TenantId.
/// The price itself lives at Stripe; the amount here is a copy for display and auditing.
/// </summary>
public sealed class SubscriptionPlan : Entity, IAuditableEntity
{
    public const int CodeMaxLength = 40;
    public const int NameMaxLength = 100;
    public const int ProviderIdMaxLength = 255;
    public const int MaxTrialDays = 90;

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    /// <summary>Stripe recurring price (<c>price_…</c>) of the plan.</summary>
    public string StripePriceId { get; private set; } = string.Empty;

    public long AmountInCents { get; private set; }
    public string Currency { get; private set; } = BillingMoney.DefaultCurrency;
    public int TrialDays { get; private set; }

    /// <summary>The plan new stores are enrolled in. At most one.</summary>
    public bool IsDefault { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private SubscriptionPlan() : base(Guid.NewGuid()) { }

    public static Result<SubscriptionPlan> Create(string code, string name, string stripePriceId,
        long amountInCents, int trialDays, bool isDefault)
    {
        var normalizedCode = BillingCode.Normalize(code, CodeMaxLength, "billing_plan");
        if (normalizedCode.IsFailure)
            return normalizedCode.Error;

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > NameMaxLength)
            return Error.Validation("billing_plan.invalid_name", $"Name is required and must not exceed {NameMaxLength} characters.");

        var priceId = BillingCode.ProviderId(stripePriceId, "price_", "billing_plan");
        if (priceId.IsFailure)
            return priceId.Error;

        if (amountInCents <= 0)
            return Error.Validation("billing_plan.invalid_amount", "Amount must be greater than zero.");

        if (trialDays is < 0 or > MaxTrialDays)
            return Error.Validation("billing_plan.invalid_trial", $"Trial must be between 0 and {MaxTrialDays} days.");

        return new SubscriptionPlan
        {
            Code = normalizedCode.Value,
            Name = name.Trim(),
            StripePriceId = priceId.Value,
            AmountInCents = amountInCents,
            TrialDays = trialDays,
            IsDefault = isDefault,
            IsActive = true,
        };
    }

    public void ClearDefault() => IsDefault = false;
}
