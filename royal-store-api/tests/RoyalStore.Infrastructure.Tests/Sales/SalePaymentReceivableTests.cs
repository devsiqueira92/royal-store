using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Tests.Sales;

public sealed class SalePaymentReceivableTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly DateOnly SoldOn = new(2026, 12, 15);

    private static Payment Method(PaymentMethodType type, SettlementTerms? terms = null, params PaymentFeeSpec[] fees) =>
        Payment.Create(Tenant, type.ToString(), type, 12, fees: fees, settlement: terms).Value;

    private static SalePayment Pay(Payment method, decimal amount, int installments, bool withSettlement = true) =>
        SalePayment.Create(Guid.NewGuid(), Tenant, Guid.NewGuid(), FiscalPaymentType.Other, amount, method.Id,
            new PaymentCardDetails(null, null, installments), method.FeesFor(null, installments),
            withSettlement ? SalePaymentSettlement.Of(method, SoldOn) : null).Value;

    [Fact]
    public void Each_type_starts_with_its_usual_terms()
    {
        Assert.Equal(new SettlementTerms(30, 30), Method(PaymentMethodType.CreditCard).Settlement);
        Assert.Equal(new SettlementTerms(1, 0), Method(PaymentMethodType.DebitCard).Settlement);
        Assert.Equal(new SettlementTerms(30, 30), Method(PaymentMethodType.BankSlip).Settlement);
        Assert.Equal(SettlementTerms.Immediate, Method(PaymentMethodType.PixDynamic).Settlement);
    }

    [Fact]
    public void Update_without_terms_keeps_the_stored_ones_and_refuses_out_of_range()
    {
        var method = Method(PaymentMethodType.CreditCard, new SettlementTerms(1, 0));

        Assert.True(method.Update("Crédito", PaymentMethodType.CreditCard, 12, null, null, 0).IsSuccess);
        Assert.Equal(new SettlementTerms(1, 0), method.Settlement);

        var refused = method.Update("Crédito", PaymentMethodType.CreditCard, 12, null, null, 0,
            settlement: new SettlementTerms(366, 0));
        Assert.Equal("payment.settlement_days_out_of_range", refused.Error.Code);
        Assert.Equal(new SettlementTerms(1, 0), method.Settlement);
    }

    [Fact]
    public void Card_installments_are_scheduled_every_interval_with_their_share_of_the_fees()
    {
        var method = Method(PaymentMethodType.CreditCard, new SettlementTerms(30, 30),
            new PaymentFeeSpec(PaymentFeeType.Acquirer, FeeValueType.Percentage, 5m));

        var payment = Pay(method, 100m, 3);

        Assert.Equal(
        [
            (1, SoldOn.AddDays(30), 33.33m, 1.66m, ReceivableStatus.Scheduled),
            (2, SoldOn.AddDays(60), 33.33m, 1.66m, ReceivableStatus.Scheduled),
            (3, SoldOn.AddDays(90), 33.34m, 1.68m, ReceivableStatus.Scheduled),
        ], payment.Receivables.Select(r => (r.Installment, r.DueDate, r.Amount, r.FeeAmount, r.Status)));
        Assert.Equal(95m, payment.Receivables.Sum(r => r.NetAmount));
    }

    [Theory]
    [InlineData(PaymentMethodType.BankSlip)]
    [InlineData(PaymentMethodType.StoreCard)]
    [InlineData(PaymentMethodType.Other)]
    public void What_depends_on_the_customer_paying_is_pending(PaymentMethodType type)
    {
        var payment = Pay(Method(type, new SettlementTerms(15, 30)), 90m, 2);

        Assert.Equal([SoldOn.AddDays(15), SoldOn.AddDays(45)], payment.Receivables.Select(r => r.DueDate));
        Assert.All(payment.Receivables, r => Assert.Equal(ReceivableStatus.Pending, r.Status));
    }

    [Fact]
    public void Anticipated_installments_fall_on_the_same_day()
    {
        var payment = Pay(Method(PaymentMethodType.CreditCard, new SettlementTerms(1, 0)), 100m, 2);

        Assert.All(payment.Receivables, r => Assert.Equal(SoldOn.AddDays(1), r.DueDate));
    }

    [Fact]
    public void Nothing_is_receivable_when_it_is_all_received_on_the_day_of_the_sale()
    {
        Assert.Empty(Pay(Method(PaymentMethodType.PixDynamic), 50m, 1).Receivables);
        Assert.Empty(Pay(Method(PaymentMethodType.CreditCard), 50m, 3, withSettlement: false).Receivables);
    }

    [Theory]
    [InlineData(0, 0, 3, 2)]          // 1, 2 and 3 months brought to the day of the sale
    [InlineData(30, 30, 3, 0)]        // received when due: nothing anticipated
    [InlineData(1, 0, 1, 29 / 30.0)]  // D+1 instead of D+30
    public void Anticipation_is_charged_for_the_months_actually_brought_forward(
        int first, int interval, int installments, double months)
    {
        var terms = new SettlementTerms(first, interval);
        Assert.Equal((decimal)months, terms.AnticipatedMonthsFor(installments), 4);

        var method = Method(PaymentMethodType.CreditCard, terms,
            new PaymentFeeSpec(PaymentFeeType.Anticipation, FeeValueType.Percentage, 2m, Period: FeePeriod.Monthly));
        var expected = Math.Round(100m * 0.02m * (decimal)months, 2, MidpointRounding.AwayFromZero);

        Assert.Equal(expected, Pay(method, 100m, installments).FeeAmount);
    }

    // --- receipt (baixa) ---

    private static readonly Guid Account = Guid.NewGuid();

    private static SalePaymentReceivable First(PaymentMethodType type) =>
        Pay(Method(type, new SettlementTerms(30, 30)), 100m, 2).Receivables[0];

    [Fact]
    public void Receiving_records_what_came_in_and_reversing_reopens_it_as_it_was()
    {
        var receivable = First(PaymentMethodType.BankSlip);
        var today = SoldOn.AddDays(40);

        Assert.True(receivable.IsOverdueOn(today));
        Assert.Equal(10, receivable.DaysOverdueOn(today));

        Assert.True(receivable.Receive(today, 51.30m, Account, "  pago no balcão ", today).IsSuccess);
        Assert.Equal((ReceivableStatus.Received, today, 51.30m, Account, "pago no balcão"),
            (receivable.Status, receivable.ReceivedOn, receivable.ReceivedAmount, receivable.FinancialAccountId, receivable.Notes));
        Assert.False(receivable.IsOverdueOn(today));
        Assert.Equal("receivable.already_received", receivable.Receive(today, 50m, Account, null, today).Error.Code);

        Assert.True(receivable.ReverseReceipt().IsSuccess);
        Assert.Equal(ReceivableStatus.Pending, receivable.Status);
        Assert.Null(receivable.ReceivedOn);
        Assert.Equal("receivable.not_received", receivable.ReverseReceipt().Error.Code);
    }

    [Fact]
    public void A_guaranteed_installment_is_never_overdue_and_reopens_as_scheduled()
    {
        var receivable = First(PaymentMethodType.CreditCard);
        var today = SoldOn.AddDays(90);

        Assert.False(receivable.IsOverdueOn(today));
        Assert.True(receivable.Receive(today, receivable.NetAmount, Account, null, today).IsSuccess);
        Assert.True(receivable.ReverseReceipt().IsSuccess);
        Assert.Equal(ReceivableStatus.Scheduled, receivable.Status);
    }

    [Fact]
    public void A_receipt_cannot_be_dated_in_the_future_nor_be_empty()
    {
        var receivable = First(PaymentMethodType.BankSlip);

        Assert.Equal("receivable.received_on_future",
            receivable.Receive(SoldOn.AddDays(1), 50m, Account, null, SoldOn).Error.Code);
        Assert.Equal("receivable.amount_invalid", receivable.Receive(SoldOn, 0m, Account, null, SoldOn).Error.Code);
        Assert.Equal("receivable.account_required",
            receivable.Receive(SoldOn, 50m, Guid.Empty, null, SoldOn).Error.Code);
        Assert.Equal(ReceivableStatus.Pending, receivable.Status);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 2.33)] // 2% fine + 1% a month for 10 days: 2.00 + 0.33
    [InlineData(60, 4.00)] // 2.00 + 2 months of 1%
    public void Late_charges_add_the_fine_once_and_the_interest_per_period(int daysLate, decimal expected)
    {
        var method = Method(PaymentMethodType.BankSlip, null,
            new PaymentFeeSpec(PaymentFeeType.LateFine, FeeValueType.Percentage, 2m),
            new PaymentFeeSpec(PaymentFeeType.LateInterest, FeeValueType.Percentage, 1m, Period: FeePeriod.Monthly),
            new PaymentFeeSpec(PaymentFeeType.Issuance, FeeValueType.Fixed, 2.50m));

        Assert.Equal(expected, method.LateChargeOn(100m, 1, daysLate));
    }

    [Fact]
    public void Daily_fixed_interest_is_charged_per_day()
    {
        var method = Method(PaymentMethodType.StoreCard, null,
            new PaymentFeeSpec(PaymentFeeType.LateInterest, FeeValueType.Fixed, 0.10m, Period: FeePeriod.Daily));

        Assert.Equal(0.50m, method.LateChargeOn(100m, 1, 5));
    }
}
