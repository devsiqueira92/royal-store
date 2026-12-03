using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;
using RoyalStore.Infrastructure.Persistence;
using RoyalStore.Infrastructure.Tests.Security;

namespace RoyalStore.Infrastructure.Tests.Payments;

public sealed class PaymentTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    private static PaymentFeeSpec Acquirer(CardBrand brand, int installments, decimal percent) =>
        new(PaymentFeeType.Acquirer, FeeValueType.Percentage, percent, brand, installments);

    private static Result<Payment> Card(params PaymentFeeSpec[] fees) =>
        Payment.Create(Tenant, "Cartão", PaymentMethodType.CreditCard, 2, [CardBrand.Mastercard, CardBrand.Elo], fees);

    private static Result<Payment> BankSlip(params PaymentFeeSpec[] fees) =>
        Payment.Create(Tenant, "Boleto", PaymentMethodType.BankSlip, 3, fees: fees);

    [Fact]
    public void Only_name_type_and_installments_are_required()
    {
        var payment = Payment.Create(Tenant, "  Bitcoin ", PaymentMethodType.Other, 1).Value;

        Assert.Equal("Bitcoin", payment.Name);
        Assert.Equal("BITCOIN", payment.NormalizedName);
        Assert.Equal("99", payment.PaymentType);
        Assert.Empty(payment.AcceptedBrands);
        Assert.Empty(payment.Fees);
        Assert.True(payment.Active);
    }

    [Theory]
    [InlineData("", PaymentMethodType.Cash, 1)]
    [InlineData("Boleto", (PaymentMethodType)98, 1)]
    [InlineData("Boleto", PaymentMethodType.BankSlip, 0)]
    [InlineData("Boleto", PaymentMethodType.BankSlip, 25)]
    public void Missing_or_invalid_required_values_are_refused(string name, PaymentMethodType type, int installments) =>
        Assert.True(Payment.Create(Tenant, name, type, installments).IsFailure);

    [Fact]
    public void Card_fees_vary_by_brand_and_installments()
    {
        var payment = Card(
            Acquirer(CardBrand.Mastercard, 1, 2m),
            Acquirer(CardBrand.Mastercard, 2, 2.5m),
            Acquirer(CardBrand.Elo, 1, 2.75m),
            Acquirer(CardBrand.Elo, 2, 4.75m),
            new(PaymentFeeType.Transaction, FeeValueType.Fixed, 0.40m),
            new(PaymentFeeType.Anticipation, FeeValueType.Percentage, 1.99m, Period: FeePeriod.Monthly)).Value;

        Assert.Equal(6, payment.Fees.Count);
        Assert.Equal(4.75m, payment.Fees.Single(f => f is { Brand: CardBrand.Elo, Installments: 2 }).Value);
        Assert.All(payment.Fees, f => Assert.Equal((Tenant, payment.Id), (f.TenantId, f.PaymentId)));
    }

    [Fact]
    public void Bank_slip_mixes_percentage_and_fixed_fees_with_late_charges()
    {
        var payment = BankSlip(
            new(PaymentFeeType.Issuance, FeeValueType.Percentage, 1.5m, Installments: 1),
            new(PaymentFeeType.Issuance, FeeValueType.Fixed, 7.50m, Installments: 3),
            new(PaymentFeeType.LateFine, FeeValueType.Percentage, 2m),
            new(PaymentFeeType.LateInterest, FeeValueType.Percentage, 0.0333m, Period: FeePeriod.Daily));

        Assert.True(payment.IsSuccess);
        Assert.Equal("15", payment.Value.PaymentType);
        Assert.Contains(payment.Value.Fees, f => f is { Type: PaymentFeeType.LateInterest, Value: 0.0333m });
    }

    [Fact]
    public void Inconsistent_fees_are_refused()
    {
        Assert.Equal("payment.fee_installments_out_of_range", Card(Acquirer(CardBrand.Elo, 3, 1m)).Error.Code);
        Assert.Equal("payment.fee_brand_not_accepted", Card(Acquirer(CardBrand.Visa, 1, 1m)).Error.Code);
        Assert.Equal("payment.fee_duplicated",
            Card(Acquirer(CardBrand.Elo, 1, 1m), Acquirer(CardBrand.Elo, 1, 2m)).Error.Code);
        Assert.Equal("payment.fee_value_out_of_range", Card(Acquirer(CardBrand.Elo, 1, 100.01m)).Error.Code);
        Assert.Equal("payment.brands_only_for_cards", BankSlip(Acquirer(CardBrand.Elo, 1, 1m)).Error.Code);
        Assert.Equal("payment.fee_period_required",
            BankSlip(new PaymentFeeSpec(PaymentFeeType.LateInterest, FeeValueType.Percentage, 1m)).Error.Code);
        Assert.Equal("payment.fee_period_not_allowed",
            BankSlip(new PaymentFeeSpec(PaymentFeeType.LateFine, FeeValueType.Fixed, 5m, Period: FeePeriod.Daily)).Error.Code);
    }

    [Fact]
    public void A_refused_update_changes_nothing()
    {
        var payment = Card(Acquirer(CardBrand.Elo, 1, 2.75m)).Value;

        var update = payment.Update("Novo nome", PaymentMethodType.CreditCard, 1, [CardBrand.Visa],
            [Acquirer(CardBrand.Elo, 1, 1m)], 0);

        Assert.True(update.IsFailure);
        Assert.Equal("Cartão", payment.Name);
        Assert.Equal(2.75m, Assert.Single(payment.Fees).Value);
    }

    [Fact]
    public void Default_catalog_has_unique_names()
    {
        var defaults = Payment.SeedDefaults(Tenant);

        Assert.Equal(9, defaults.Select(p => p.NormalizedName).Distinct().Count());
    }

    /// <summary>The fees carry their own ids: on a tracked payment EF must insert the new ones and delete
    /// the old, not update rows that don't exist.</summary>
    [Fact]
    public void Replacing_the_fees_of_a_tracked_payment_inserts_and_deletes()
    {
        using var context = new RoyalStoreContext(
            new DbContextOptionsBuilder<RoyalStoreContext>().UseNpgsql("Host=unused").Options,
            new FixedTenant(), TestKeys.Service());
        var payment = Card(Acquirer(CardBrand.Elo, 1, 2.75m)).Value;
        var old = payment.Fees.Single();
        context.Attach(payment);
        foreach (var entry in context.ChangeTracker.Entries())
            entry.State = EntityState.Unchanged;

        payment.Update("Cartão", PaymentMethodType.CreditCard, 2, [], [Acquirer(CardBrand.Visa, 1, 3m)], 0);
        context.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Deleted, context.Entry(old).State);
        Assert.Equal(EntityState.Added, context.Entry(payment.Fees.Single()).State);
    }

    private sealed class FixedTenant : ITenantContext
    {
        public Guid TenantId => Tenant;
    }
}
