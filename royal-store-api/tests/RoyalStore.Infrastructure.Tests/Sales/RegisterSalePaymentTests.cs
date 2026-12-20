using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Abstractions.Loyalty;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Sales.Commands.RegisterSale;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Sales;

/// <summary>What is charged, checked and stored for the payment of a sale, through the real handler.</summary>
public sealed class RegisterSalePaymentTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    private readonly PriceList _priceList = PriceList.SeedDefaults(Tenant)[0];
    private readonly Product _product;
    private IReadOnlyList<IbsCbsRule> _ibsCbsRules = [];
    private IReadOnlyDictionary<string, IbsCbsClassification> _ibsCbsInForce = new Dictionary<string, IbsCbsClassification>();
    private Sale? _saved;
    private Customer? _customer;
    private UserPreferences? _preferences;
    private decimal? _accruedOn;
    private bool _hasFiscalModule = true;
    private int _queued;

    public RegisterSalePaymentTests()
    {
        var template = TaxProfileTemplate.Create(Tenant, "Padrão", null, ItemType.Product,
            "5102", "00", "01", isSelectiveTax: false, isDefault: true).Value;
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
            Fake<ICustomerRepository>(("GetByIdAsync", _ => Task.FromResult(_customer))),
            Fake<ICashbackLedger>(("AccrueAsync", a =>
            {
                _accruedOn = (decimal)a[3]!;
                return Task.FromResult(Result<decimal>.Success(5m));
            })),
            Fake<IPaymentRepository>(("GetByIdAsync", _ => Task.FromResult<Payment?>(method))),
            Fake<IUnitOfWork>(),
            Fake<ITenantContext>(("get_TenantId", _ => Tenant)),
            Fake<ICurrentUserService>(("get_CurrentUserId", _ => "user")),
            Fake<IFiscalReceiptQueue>(("QueueSaleAsync", _ => { _queued++; return ValueTask.CompletedTask; })),
            Fake<ITenantAddonAccess>(("HasAsync", _ => Task.FromResult(_hasFiscalModule))),
            Fake<ICashShiftRepository>(("GetOpenByUserIdAsync", _ => Task.FromResult<CashShift?>(shift))),
            Fake<IPriceListRepository>(("GetDefaultAsync", _ => Task.FromResult<PriceList?>(_priceList))),
            Fake<IIbsCbsRepository>(
                ("GetRulesAsync", _ => Task.FromResult(_ibsCbsRules)),
                ("GetClassificationsByCodeAsync", _ => Task.FromResult(_ibsCbsInForce))),
            Fake<IUserPreferencesRepository>(("GetByUserIdAsync", _ => Task.FromResult(_preferences))),
            Fake<IStockMovementRepository>());

        return handler.Handle(new RegisterSaleCommand(
            [new RegisterSaleItem(_product.Variants.Single().Id, _product.Id, 1)],
            new RegisterSaleCheckout(_customer is null ? null : new RegisterSaleCustomerRef(_customer.Id), false, new RegisterSaleFulfillment("pickup", "main"),
                [new RegisterSalePayment(method.Id, 3, amount, 0, new RegisterSalePaymentCard(flag, "credit", installments))],
                new RegisterSaleTotals(100, saleDiscount, 0, 0, 0, 0, 0, 0, 0, 0, 0))), CancellationToken.None);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task The_nfce_is_queued_only_with_the_fiscal_module(bool hasModule, int queued)
    {
        _hasFiscalModule = hasModule;

        var result = await Register(Card(passFees: false), 100m);

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(queued, _queued);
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
    public async Task The_line_keeps_the_ibs_cbs_treatment_and_is_sold_without_one()
    {
        (string?, string?) Line() => (_saved!.Items.Single().Fiscal.IvaCst, _saved.Items.Single().Fiscal.ClassTrib);

        await Register(Card(passFees: false), 100m);
        Assert.Equal((null, null), Line());

        // A rule, but its classification is not in force on the day.
        _ibsCbsRules = [IbsCbsRule.Create(Tenant, FiscalOperation.Sale, null, "6109", "200003").Value];
        await Register(Card(passFees: false), 100m);
        Assert.Equal((null, null), Line());

        _ibsCbsInForce = new Dictionary<string, IbsCbsClassification>
        {
            ["200003"] = IbsCbsClassification.Create("200003", "Nome", "Texto", new DateOnly(2026, 1, 1)).Value,
        };
        await Register(Card(passFees: false), 100m);
        Assert.Equal(("200", "200003"), Line());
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
    [InlineData(null, 5)] // preferences never saved: loyalty stays on
    [InlineData(true, 5)]
    [InlineData(false, 0)]
    public async Task The_customer_earns_cashback_only_while_loyalty_is_on(bool? useLoyalty, decimal earned)
    {
        _customer = Customer.Create(Tenant, "Ana", null, null, Guid.NewGuid()).Value;
        _preferences = useLoyalty is { } on
            ? UserPreferences.Create(Tenant, "user", NotificationChannels.Default, ProductNotifications.Default,
                ThemePreference.System, LanguagePreference.Pt, "America/Sao_Paulo", on).Value
            : null;

        var result = await Register(Card(passFees: false), 100m);

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal((earned, earned), (result.Value.CashbackEarned, _saved!.CashbackEarned));
        Assert.Equal(useLoyalty is false ? null : 100m, _accruedOn);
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
}
