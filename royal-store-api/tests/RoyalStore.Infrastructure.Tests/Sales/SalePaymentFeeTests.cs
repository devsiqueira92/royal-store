using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Tests.Sales;

public sealed class SalePaymentFeeTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    private static PaymentFeeSpec Fee(PaymentFeeType type, decimal value, CardBrand? brand = null, int? installments = null,
        FeeValueType valueType = FeeValueType.Percentage, FeePeriod? period = null) =>
        new(type, valueType, value, brand, installments, period);

    private static Payment Card(params PaymentFeeSpec[] fees) =>
        Payment.Create(Tenant, "Crédito", PaymentMethodType.CreditCard, 3, [CardBrand.Visa, CardBrand.Elo], fees).Value;

    private static Sale NewSale(decimal total, decimal cashback = 0m) =>
        Sale.Create(Guid.NewGuid(), Tenant, null, "user", null, total + cashback, 0, 0, 0, 0, total, cashback, 0,
            FulfillmentMode.Pickup, "main", SaleAddress.Empty, null, DateTime.UtcNow, DateTime.UtcNow).Value;

    private static SalePayment Pay(Sale sale, Payment method, decimal amount, CardBrand? brand = null, int installments = 1)
    {
        var payment = SalePayment.Create(Guid.NewGuid(), Tenant, sale.Id, FiscalPaymentType.Other, amount, method.Id,
            new PaymentCardDetails(brand?.ToString(), null, installments), method.FeesFor(brand, installments)).Value;
        Assert.True(sale.AddPayment(payment).IsSuccess);
        return payment;
    }

    [Fact]
    public void Card_sale_keeps_the_fees_of_its_brand_and_installments()
    {
        var method = Card(
            Fee(PaymentFeeType.Acquirer, 3.15m, CardBrand.Visa, 1),
            Fee(PaymentFeeType.Acquirer, 5.39m, CardBrand.Visa, 2),
            Fee(PaymentFeeType.Acquirer, 6.47m, CardBrand.Elo, 2),
            Fee(PaymentFeeType.Transaction, 0.40m, valueType: FeeValueType.Fixed));
        var sale = NewSale(200m);

        var payment = Pay(sale, method, 200m, CardBrand.Visa, 2);

        Assert.Equal([(PaymentFeeType.Acquirer, 5.39m, 10.78m), (PaymentFeeType.Transaction, 0.40m, 0.40m)],
            payment.Fees.OrderBy(f => f.Type).Select(f => (f.Type, f.Value, f.Amount)));
        Assert.Equal(188.82m, sale.EstimatedNetAmount);
        Assert.Equal(200m, sale.TotalAmount);
    }

    [Fact]
    public void Only_the_most_specific_fee_of_a_kind_applies()
    {
        var method = Card(
            Fee(PaymentFeeType.Acquirer, 5m),
            Fee(PaymentFeeType.Acquirer, 4m, installments: 2),
            Fee(PaymentFeeType.Acquirer, 3m, CardBrand.Visa),
            Fee(PaymentFeeType.Acquirer, 2m, CardBrand.Visa, 2));

        decimal Rate(CardBrand? brand, int installments) => Assert.Single(method.FeesFor(brand, installments)).Value;

        Assert.Equal(2m, Rate(CardBrand.Visa, 2));
        Assert.Equal(3m, Rate(CardBrand.Visa, 3));
        Assert.Equal(4m, Rate(CardBrand.Elo, 2));
        Assert.Equal(5m, Rate(CardBrand.Elo, 1));
        Assert.Equal(5m, Rate(null, 1));
    }

    [Fact]
    public void Bank_slip_pays_the_issuance_but_not_the_late_charges()
    {
        var method = Payment.Create(Tenant, "Boleto", PaymentMethodType.BankSlip, 3, fees:
        [
            Fee(PaymentFeeType.Issuance, 2.50m, valueType: FeeValueType.Fixed),
            Fee(PaymentFeeType.LateFine, 2m),
            Fee(PaymentFeeType.LateInterest, 1m, period: FeePeriod.Monthly),
        ]).Value;
        var sale = NewSale(100m);

        var payment = Pay(sale, method, 100m, installments: 3);

        Assert.Equal(PaymentFeeType.Issuance, Assert.Single(payment.Fees).Type);
        Assert.Equal(97.50m, sale.EstimatedNetAmount);
    }

    [Theory]
    [InlineData(1, 2.00)] // one month
    [InlineData(3, 4.00)] // 1, 2 and 3 months: 2 on average
    public void Monthly_anticipation_is_charged_for_the_average_term(int installments, decimal expected)
    {
        var method = Card(Fee(PaymentFeeType.Anticipation, 2m, period: FeePeriod.Monthly));

        Assert.Equal(expected, Assert.Single(method.FeesFor(CardBrand.Visa, installments)).AmountOn(100m, installments));
    }

    [Fact]
    public void Without_fees_the_store_receives_the_total()
    {
        var sale = NewSale(90m, cashback: 10m);
        var method = Payment.Create(Tenant, "Pix", PaymentMethodType.PixStatic, 1,
            fees: [Fee(PaymentFeeType.Bank, 0m)]).Value;

        var payment = Pay(sale, method, 90m);

        Assert.Empty(payment.Fees);
        Assert.Equal(90m, sale.EstimatedNetAmount);
    }

    [Fact]
    public void Terms_outside_the_configuration_are_refused()
    {
        var method = Card();

        Assert.True(method.CheckTerms(CardBrand.Elo, 3).IsSuccess);
        Assert.True(method.CheckTerms(null, 1).IsSuccess);
        Assert.Equal("payment.installments_not_accepted", method.CheckTerms(CardBrand.Elo, 4).Error.Code);
        Assert.Equal("payment.installments_not_accepted", method.CheckTerms(CardBrand.Elo, 0).Error.Code);
        Assert.Equal("payment.brand_not_accepted", method.CheckTerms(CardBrand.Amex, 1).Error.Code);
    }
}
