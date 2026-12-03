using System.Reflection;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Abstractions.Loyalty;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Sales.Commands.RegisterSale;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Tests.Sales;

/// <summary>What is charged, checked and stored for the payment of a sale, through the real handler.</summary>
public sealed class RegisterSalePaymentTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    private readonly PriceList _priceList = PriceList.SeedDefaults(Tenant)[0];
    private readonly Product _product;
    private Sale? _saved;

    public RegisterSalePaymentTests()
    {
        var template = TaxProfileTemplate.Create(Tenant, "Padrão", null, ItemType.Product,
            "5102", "00", "01", "01", isSelectiveTax: false, isDefault: true).Value;
        _product = Product.CreateProduct(
            Tenant, Guid.NewGuid(), "Camiseta", "CAM-01", false,
            [new ProductPriceInput(_priceList.Id, 100m, null)], [_priceList],
            10m, null, "UN", "61091000", null, "0",
            null, null, null, null, null,
            template, overrideTaxProfile: false, null, null, null, null, null).Value;
        Assert.True(_product.AddVariant(Tenant, "M", null, null, "CAM-01-M", "7890000000001", null, null).IsSuccess);
    }

    private static Payment Card(bool passFees, int discount = 0) =>
        Payment.Create(Tenant, "Crédito", PaymentMethodType.CreditCard, 3, [CardBrand.Visa],
        [
            new PaymentFeeSpec(PaymentFeeType.Acquirer, FeeValueType.Percentage, 5m),
            new PaymentFeeSpec(PaymentFeeType.Transaction, FeeValueType.Fixed, 0.50m),
        ], discount, passFees).Value;

    private Task<Result<RegisterSaleResponse>> Register(Payment method, decimal amount, decimal saleDiscount = 0m,
        string? flag = "visa", int installments = 1)
    {
        var shift = CashShift.Create(Guid.NewGuid(), Tenant, "user", DateTime.UtcNow, 0m).Value;
        var handler = new RegisterSaleCommandHandler(
            Fake<ISaleRepository>(("AddAsync", a => { _saved = (Sale)a[0]!; return Task.CompletedTask; })),
            Fake<IProductRepository>(("GetForCheckoutAsync", _ => Task.FromResult<IReadOnlyList<Product>>([_product]))),
            Fake<IIbptTaxRepository>(),
            Fake<ICustomerRepository>(),
            Fake<ICashbackLedger>(),
            Fake<IPaymentRepository>(("GetByIdAsync", _ => Task.FromResult<Payment?>(method))),
            Fake<IUnitOfWork>(),
            Fake<ITenantContext>(("get_TenantId", _ => Tenant)),
            Fake<ICurrentUserService>(("get_CurrentUserId", _ => "user")),
            Fake<IFiscalReceiptQueue>(),
            Fake<ICashShiftRepository>(("GetOpenByUserIdAsync", _ => Task.FromResult<CashShift?>(shift))),
            Fake<IPriceListRepository>(("GetDefaultAsync", _ => Task.FromResult<PriceList?>(_priceList))));

        return handler.Handle(new RegisterSaleCommand(
            [new RegisterSaleItem(_product.Variants.Single().Id, _product.Id, 1)],
            new RegisterSaleCheckout(null, false, new RegisterSaleFulfillment("pickup", "main"),
                [new RegisterSalePayment(method.Id, 3, amount, 0, new RegisterSalePaymentCard(flag, "credit", installments))],
                new RegisterSaleTotals(100, saleDiscount, 0, 0, 0, 0, 0, 0, 0, 0, 0))), CancellationToken.None);
    }

    [Fact]
    public async Task The_store_pays_the_fees_by_default()
    {
        var result = await Register(Card(passFees: false), 100m);

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal((100m, 0m, 94.50m), (_saved!.TotalAmount, _saved.PaymentSurcharge, _saved.EstimatedNetAmount));
        Assert.Equal(2, _saved.Payments.Single().Fees.Count);
    }

    [Fact]
    public async Task The_customer_pays_the_fees_when_they_are_passed_on()
    {
        var result = await Register(Card(passFees: true), 105.79m);

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal((105.79m, 5.79m, 100m), (_saved!.TotalAmount, _saved.PaymentSurcharge, _saved.EstimatedNetAmount));
        Assert.Equal(105.79m, _saved.Payments.Single().Amount);
    }

    [Fact]
    public async Task Discounts_come_before_the_fees()
    {
        // 100 - 10 by hand = 90, less 10% of the method = 81; (81 + 0.50) / 0.95 = 85.79.
        var result = await Register(Card(passFees: true, discount: 10), 85.79m, saleDiscount: 10m);

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal((9m, 4.79m, 85.79m), (_saved!.PaymentDiscountApplied, _saved.PaymentSurcharge, _saved.TotalAmount));
    }

    [Theory]
    [InlineData(true, 100)] // the terminal left the fees out
    [InlineData(true, 105)] // only the percentage was added
    [InlineData(false, 105.79)] // fees the store should be paying
    public async Task A_charge_that_does_not_follow_the_configuration_is_refused(bool passFees, decimal amount)
    {
        var result = await Register(Card(passFees), amount);

        Assert.Equal("sale.payments_do_not_settle_total", result.Error.Code);
        Assert.Null(_saved);
    }

    [Fact]
    public async Task Terms_the_method_does_not_offer_are_refused()
    {
        Assert.Equal("payment.installments_not_accepted", (await Register(Card(false), 100m, installments: 4)).Error.Code);
        Assert.Equal("payment.brand_not_accepted", (await Register(Card(false), 100m, flag: "elo")).Error.Code);
        Assert.Equal("sale.card_brand_invalid", (await Register(Card(false), 100m, flag: "xpto")).Error.Code);
    }

    // --- fakes: only the members the test names answer; the rest return an empty result ---

    private static T Fake<T>(params (string Member, Func<object?[], object?> Answer)[] answers) where T : class
    {
        var proxy = DispatchProxy.Create<T, FakeProxy>();
        ((FakeProxy)(object)proxy).Answers = answers.ToDictionary(a => a.Member, a => a.Answer);
        return proxy;
    }

    public class FakeProxy : DispatchProxy
    {
        internal Dictionary<string, Func<object?[], object?>> Answers { get; set; } = [];

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (Answers.TryGetValue(method!.Name, out var answer))
                return answer(args ?? []);

            var type = method.ReturnType;
            if (type == typeof(Task))
                return Task.CompletedTask;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
                return typeof(FakeProxy).GetMethod(nameof(Empty), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(type.GetGenericArguments()).Invoke(null, null);

            return type.IsValueType && type != typeof(void) ? Activator.CreateInstance(type) : null;
        }

        private static Task<TResult> Empty<TResult>()
        {
            var type = typeof(TResult);
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>))
                return Task.FromResult((TResult)Activator.CreateInstance(
                    typeof(Dictionary<,>).MakeGenericType(type.GetGenericArguments()))!);
            return Task.FromResult(default(TResult)!);
        }
    }
}
