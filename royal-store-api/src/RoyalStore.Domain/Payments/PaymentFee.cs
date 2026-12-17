using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Payments;

/// <summary>A fee as informed by the user, before <see cref="Payment"/> checks it against itself.</summary>
public sealed record PaymentFeeSpec(
    PaymentFeeType Type,
    FeeValueType ValueType,
    decimal Value,
    CardBrand? Brand = null,
    int? Installments = null,
    FeePeriod? Period = null,
    string? Description = null);

/// <summary>
/// One fee of a <see cref="Payment"/>, for one scenario: "Mastercard, 2x, 2.5%". A scenario may carry
/// several fees (acquirer + transaction + anticipation); each is its own row and they add up.
/// </summary>
public sealed class PaymentFee : Entity
{
    public const int DescriptionMaxLength = 100;
    public const decimal MaxPercentage = 100m;

    /// <summary>What fits the column, numeric(18,4).</summary>
    public const decimal MaxFixedValue = 99_999_999_999_999m;

    public Guid TenantId { get; private set; }
    public Guid PaymentId { get; private set; }
    public PaymentFeeType Type { get; private set; }
    public FeeValueType ValueType { get; private set; }

    /// <summary>Percent or amount, see <see cref="ValueType"/>. Up to 4 decimals. A fixed amount covers
    /// the whole payment, not each installment.</summary>
    public decimal Value { get; private set; }

    /// <summary>Null applies to every brand without a fee of its own for the same type and
    /// installments.</summary>
    public CardBrand? Brand { get; private set; }

    /// <summary>Exact installment count (2 = 2x). Null applies to every count without a fee of its own for
    /// the same type.</summary>
    public int? Installments { get; private set; }

    /// <summary>Required for late interest, optional for anticipation, null for the rest.</summary>
    public FeePeriod? Period { get; private set; }

    public string? Description { get; private set; }

    /// <summary>Paid by the customer, and only when the payment is late: never part of a sale's cost.</summary>
    public bool IsLateCharge => Type is PaymentFeeType.LateFine or PaymentFeeType.LateInterest;

    private PaymentFee() : base(Guid.NewGuid()) { }

    /// <summary>
    /// What this fee takes from a payment. A fee with a period (anticipation) is charged, as simple
    /// interest, for the <paramref name="anticipatedMonths"/> the money is brought forward on average
    /// (<see cref="SettlementTerms.AnticipatedMonthsFor"/>). A month counts as 30 days.
    /// </summary>
    public decimal AmountOn(decimal paymentAmount, decimal anticipatedMonths) =>
        Math.Round(paymentAmount * RateFor(anticipatedMonths) + FixedFor(anticipatedMonths), 2,
            MidpointRounding.AwayFromZero);

    /// <summary>The fee's share of the payment (0.05 = 5%); zero for a fixed amount.</summary>
    internal decimal RateFor(decimal anticipatedMonths) =>
        ValueType == FeeValueType.Percentage ? Value / 100m * PeriodsFor(anticipatedMonths) : 0m;

    /// <summary>The fee's fixed amount; zero for a percentage.</summary>
    internal decimal FixedFor(decimal anticipatedMonths) =>
        ValueType == FeeValueType.Fixed ? Value * PeriodsFor(anticipatedMonths) : 0m;

    /// <summary>
    /// What a late charge adds to <paramref name="amount"/> paid <paramref name="daysLate"/> days late: the
    /// fine once, the interest per day or per 30-day month of delay. Zero for any other fee.
    /// </summary>
    internal decimal LateAmountOn(decimal amount, int daysLate)
    {
        if (!IsLateCharge || daysLate <= 0)
            return 0m;

        var periods = Type == PaymentFeeType.LateFine ? 1m
            : Period == FeePeriod.Daily ? daysLate
            : daysLate / 30m;

        return ValueType == FeeValueType.Percentage ? amount * Value / 100m * periods : Value * periods;
    }

    private decimal PeriodsFor(decimal anticipatedMonths) => Period switch
    {
        FeePeriod.Monthly => anticipatedMonths,
        FeePeriod.Daily => anticipatedMonths * 30m,
        _ => 1m,
    };

    internal static Result<PaymentFee> Create(Guid tenantId, Guid paymentId, PaymentFeeSpec spec)
    {
        if (!Enum.IsDefined(spec.Type))
            return Error.Validation("payment.fee_type_invalid", "Fee type is invalid.");

        if (!Enum.IsDefined(spec.ValueType))
            return Error.Validation("payment.fee_value_type_invalid", "Fee value type is invalid.");

        var max = spec.ValueType == FeeValueType.Percentage ? MaxPercentage : MaxFixedValue;
        if (spec.Value < 0 || spec.Value > max)
            return Error.Validation("payment.fee_value_out_of_range", $"Fee value must be between 0 and {max}.");

        if (spec.Brand is { } brand && !Enum.IsDefined(brand))
            return Error.Validation("payment.brand_invalid", "Card brand is invalid.");

        if (spec.Period is { } period && !Enum.IsDefined(period))
            return Error.Validation("payment.fee_period_invalid", "Fee period is invalid.");

        if (spec.Type == PaymentFeeType.LateInterest && spec.Period is null)
            return Error.Validation("payment.fee_period_required", "Late interest must say whether it is daily or monthly.");

        if (spec.Period is not null && spec.Type is not (PaymentFeeType.LateInterest or PaymentFeeType.Anticipation))
            return Error.Validation("payment.fee_period_not_allowed",
                "Only late interest and anticipation fees have a period.");

        var description = string.IsNullOrWhiteSpace(spec.Description) ? null : spec.Description.Trim();
        if (description is { Length: > DescriptionMaxLength })
            return Error.Validation("payment.fee_description_too_long",
                $"Fee description must not exceed {DescriptionMaxLength} characters.");

        return new PaymentFee
        {
            TenantId = tenantId,
            PaymentId = paymentId,
            Type = spec.Type,
            ValueType = spec.ValueType,
            Value = Math.Round(spec.Value, 4, MidpointRounding.AwayFromZero),
            Brand = spec.Brand,
            Installments = spec.Installments,
            Period = spec.Period,
            Description = description,
        };
    }
}
