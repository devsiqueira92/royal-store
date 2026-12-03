using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Sales;

/// <summary>
/// One fee the store pays on a sale's payment, frozen when the sale was made: what was configured on the
/// payment method then (<see cref="Type"/>, <see cref="Value"/>…) and what it came to
/// (<see cref="Amount"/>). Changing the method later never touches past sales.
/// </summary>
public sealed class SalePaymentFee : Entity
{
    public Guid TenantId { get; private set; }
    public Guid SalePaymentId { get; private set; }
    public PaymentFeeType Type { get; private set; }
    public FeeValueType ValueType { get; private set; }

    /// <summary>The configured percent or amount, see <see cref="ValueType"/>.</summary>
    public decimal Value { get; private set; }

    public FeePeriod? Period { get; private set; }
    public string? Description { get; private set; }

    /// <summary>What the fee takes from the payment, in the store's currency.</summary>
    public decimal Amount { get; private set; }

    private SalePaymentFee() : base(Guid.NewGuid()) { }

    internal static SalePaymentFee From(PaymentFee fee, Guid tenantId, Guid salePaymentId, decimal amount) => new()
    {
        TenantId = tenantId,
        SalePaymentId = salePaymentId,
        Type = fee.Type,
        ValueType = fee.ValueType,
        Value = fee.Value,
        Period = fee.Period,
        Description = fee.Description,
        Amount = amount,
    };
}
