using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Sales;

/// <summary>When a payment's money reaches the store, as the method said when the sale was made.</summary>
/// <param name="Guaranteed">See <see cref="Payment.GuaranteesSettlement"/>.</param>
/// <param name="SoldOn">The store's calendar day of the sale, which D+N counts from.</param>
public sealed record SalePaymentSettlement(SettlementTerms Terms, bool Guaranteed, DateOnly SoldOn)
{
    public static SalePaymentSettlement Of(Payment method, DateOnly soldOn) =>
        new(method.Settlement, method.GuaranteesSettlement, soldOn);
}

public sealed class SalePayment : Entity
{
    private readonly List<SalePaymentFee> _fees = [];
    private readonly List<SalePaymentReceivable> _receivables = [];

    public Guid TenantId { get; private set; }
    public Guid SaleId { get; private set; }
    public FiscalPaymentType FiscalType { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentCardDetails Card { get; private set; } = PaymentCardDetails.Empty;

    /// <summary>The catalog <c>Payment</c> (037-payment-methods-catalog) this line settles against.
    /// Always required — every checkout line now references a resolved, active, tenant-owned catalog
    /// entry; resolving/validating it happens one layer up, in the command handler, against live
    /// tenant data this entity cannot see (data-model.md §SalePayment).</summary>
    public Guid PaymentId { get; private set; }

    /// <summary>What the store pays on this line; empty when the method has no fees (or on sales made before
    /// fees were recorded).</summary>
    public IReadOnlyList<SalePaymentFee> Fees => _fees.AsReadOnly();

    public decimal FeeAmount => _fees.Sum(f => f.Amount);

    /// <summary>Installments received after the day of the sale; empty when it is all received on it.</summary>
    public IReadOnlyList<SalePaymentReceivable> Receivables => _receivables.AsReadOnly();

    private SalePayment() : base(Guid.NewGuid()) { }

    private SalePayment(Guid id, Guid tenantId, Guid saleId, FiscalPaymentType fiscalType,
        decimal amount, PaymentCardDetails card, Guid paymentId)
        : base(id)
    {
        TenantId = tenantId;
        SaleId = saleId;
        FiscalType = fiscalType;
        Amount = amount;
        Card = card;
        PaymentId = paymentId;
    }

    public static Result<SalePayment> Create(Guid id, Guid tenantId, Guid saleId,
        FiscalPaymentType fiscalType, decimal amount, Guid paymentId, PaymentCardDetails? card = null,
        IReadOnlyCollection<PaymentFee>? fees = null, SalePaymentSettlement? settlement = null)
    {
        if (id == Guid.Empty)
            return Error.Validation("salepayment.id_required", "Sale payment ID is required.");

        if (tenantId == Guid.Empty)
            return Error.Validation("salepayment.tenant_required", "Tenant identifier is required.");

        if (saleId == Guid.Empty)
            return Error.Validation("salepayment.sale_required", "Sale identifier is required.");

        if (!Enum.IsDefined(fiscalType))
            return Error.Validation("sale.fiscal_type_invalid", "Fiscal payment type is invalid.");

        if (amount <= 0)
            return Error.Validation("salepayment.amount_invalid", "Payment amount must be greater than zero.");

        if (paymentId == Guid.Empty)
            return Error.Validation("salepayment.payment_method_required", "Payment method reference is required.");

        card ??= PaymentCardDetails.Empty;

        var cardResult = ValidateCard(card);
        if (cardResult.IsFailure)
            return cardResult.Error;

        var installments = card.Installments ?? 1;
        var terms = settlement?.Terms ?? SettlementTerms.Immediate;
        var anticipatedMonths = terms.AnticipatedMonthsFor(installments);

        var payment = new SalePayment(id, tenantId, saleId, fiscalType, amount, card, paymentId);
        foreach (var fee in fees ?? [])
        {
            // A fee that comes to nothing (0%) says nothing about the sale.
            var feeAmount = fee.AmountOn(amount, anticipatedMonths);
            if (feeAmount > 0)
                payment._fees.Add(SalePaymentFee.From(fee, tenantId, id, feeAmount));
        }

        if (settlement is not null && terms.IsDeferred)
            payment.ScheduleReceivables(settlement, installments);

        return payment;
    }

    /// <summary>One receivable per installment; amount and fees split evenly, the cents left over on the last.</summary>
    private void ScheduleReceivables(SalePaymentSettlement settlement, int installments)
    {
        var days = settlement.Terms.DaysFor(installments);
        var amounts = Split(Amount, days.Count);
        var fees = Split(FeeAmount, days.Count);

        for (var k = 0; k < days.Count; k++)
            _receivables.Add(SalePaymentReceivable.Create(TenantId, Id, k + 1,
                settlement.SoldOn.AddDays(days[k]), amounts[k], fees[k], settlement.Guaranteed));
    }

    private static decimal[] Split(decimal total, int parts)
    {
        var share = Math.Round(total / parts, 2, MidpointRounding.ToZero);
        var result = Enumerable.Repeat(share, parts).ToArray();
        result[^1] = total - share * (parts - 1);
        return result;
    }

    private static Result ValidateCard(PaymentCardDetails card)
    {
        if (card.Installments is not null)
        {
            if (card.Installments < 1)
                return Result.Failure(Error.Validation("salepayment.installments_invalid",
                    "Installment count must be at least one."));
        }

        if (card.Type is { Length: > 20 })
            return Result.Failure(Error.Validation("salepayment.type_too_long",
                "Payment type must not exceed 20 characters."));

        if (card.Flag is { Length: > 30 })
            return Result.Failure(Error.Validation("salepayment.flag_too_long",
                "Card flag must not exceed 30 characters."));

        return Result.Success();
    }
}
