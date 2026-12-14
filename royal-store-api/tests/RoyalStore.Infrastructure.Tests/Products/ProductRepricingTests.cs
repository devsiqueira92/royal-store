using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Products;
using RoyalStore.Application.Products.Commands.SetDefaultPrices;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Products;

/// <summary>A new price on the default list, and what it does to the other lists.</summary>
public sealed class ProductRepricingTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    private readonly PriceList _default = PriceList.SeedDefaults(Tenant)[0];
    private readonly PriceList _pix = PriceList.Create(Tenant, "Pix").Value;
    private readonly PriceList _credit = PriceList.Create(Tenant, "A prazo").Value;
    private readonly PriceList _manual = PriceList.Create(Tenant, "Atacado").Value;

    private PriceList[] Lists => [_default, _pix, _credit, _manual];

    public ProductRepricingTests()
    {
        Assert.True(_pix.SetRule(_default, -5m, []).IsSuccess);
        Assert.True(_credit.SetRule(_default, 8m, []).IsSuccess);
    }

    private Product CreateProduct(params ProductPriceInput[] prices)
    {
        var template = TaxProfileTemplate.Create(Tenant, "Padrão", null, ItemType.Product,
            "5102", "00", "01", isSelectiveTax: false, isDefault: true).Value;
        return Product.CreateProduct(
            Tenant, Guid.NewGuid(), "Camiseta", "CAM-01", false, prices, Lists,
            10m, null, "UN", "61091000", null, "0", null, null, null, null, null,
            template, overrideTaxProfile: false, null, null, null, null, null).Value;
    }

    private ProductPriceChanges Reprice(Product product, decimal salePrice)
    {
        var inputs = ProductPriceInputs.ForDefaultListAndRules(salePrice, product, Lists);
        Assert.True(inputs.IsSuccess);
        var changes = product.SetPrices(inputs.Value, Lists);
        Assert.True(changes.IsSuccess);
        return changes.Value;
    }

    private static decimal? On(Product product, PriceList list) =>
        product.Prices.FirstOrDefault(p => p.PriceListId == list.Id)?.SalePrice;

    [Fact]
    public void Lists_based_on_the_default_follow_by_their_percentage()
    {
        // The price on "A prazo" had been typed over: it goes back to the percentage.
        var product = CreateProduct(new(_default.Id, 100m, null), new(_pix.Id, 95m, null), new(_credit.Id, 120m, null));

        var changes = Reprice(product, 54.92m);

        Assert.Equal((54.92m, 52.17m, 59.31m), (On(product, _default), On(product, _pix), On(product, _credit)));
        Assert.Empty(changes.Added);
        Assert.Empty(changes.Removed);
    }

    [Fact]
    public void Lists_without_a_percentage_on_the_default_keep_their_price()
    {
        var wholesalePix = PriceList.Create(Tenant, "Atacado Pix").Value;
        Assert.True(wholesalePix.SetRule(_manual, -10m, []).IsSuccess);
        PriceList[] lists = [.. Lists, wholesalePix];
        var product = CreateProduct(new(_default.Id, 100m, null), new(_manual.Id, 80m, 70m));
        Assert.True(product.SetPrices(
            [new(_default.Id, 100m, null), new(_manual.Id, 80m, 70m), new(wholesalePix.Id, 72m, null)], lists).IsSuccess);

        Assert.True(product.SetPrices(
            ProductPriceInputs.ForDefaultListAndRules(200m, product, lists).Value, lists).IsSuccess);

        Assert.Equal((200m, 80m, 72m), (On(product, _default), On(product, _manual), On(product, wholesalePix)));
        Assert.Equal(70m, product.Prices.Single(p => p.PriceListId == _manual.Id).MinPrice);
    }

    [Fact]
    public void A_list_calculated_from_a_calculated_list_follows_the_whole_chain()
    {
        var wholesalePix = PriceList.Create(Tenant, "Atacado Pix").Value;
        Assert.True(wholesalePix.SetRule(_pix, -10m, Lists).IsSuccess);
        PriceList[] lists = [.. Lists, wholesalePix];
        var product = CreateProduct(new ProductPriceInput(_default.Id, 100m, null));
        Assert.True(product.SetPrices(
            [new(_default.Id, 100m, null), new(_pix.Id, 95m, null), new(wholesalePix.Id, 85.50m, null)], lists).IsSuccess);

        Assert.True(product.SetPrices(
            ProductPriceInputs.ForDefaultListAndRules(200m, product, lists).Value, lists).IsSuccess);

        // 200 − 5% = 190, then − 10% = 171.
        Assert.Equal((200m, 190m, 171m), (On(product, _default), On(product, _pix), On(product, wholesalePix)));
    }

    [Fact]
    public void A_sale_follows_the_chain_through_a_list_the_product_has_no_price_on()
    {
        var wholesalePix = PriceList.Create(Tenant, "Atacado Pix").Value;
        Assert.True(wholesalePix.SetRule(_pix, -10m, Lists).IsSuccess);
        PriceList[] lists = [.. Lists, wholesalePix];
        var product = CreateProduct(new ProductPriceInput(_default.Id, 100m, null));

        Assert.Equal(85.50m, product.SalePriceOn(wholesalePix, lists));
        Assert.Equal(95m, product.SalePriceOn(_pix, lists));
    }

    [Fact]
    public void Rules_never_go_in_a_circle()
    {
        var wholesalePix = PriceList.Create(Tenant, "Atacado Pix").Value;
        Assert.True(wholesalePix.SetRule(_pix, -10m, Lists).IsSuccess);
        PriceList[] lists = [.. Lists, wholesalePix];

        Assert.Equal("pricelist.rule_cycle", _pix.SetRule(wholesalePix, 5m, lists).Error.Code);
        Assert.Equal("pricelist.base_is_self", _pix.SetRule(_pix, 5m, lists).Error.Code);
        // A list other lists are calculated from may get a rule of its own.
        Assert.True(_pix.SetRule(_credit, -5m, lists).IsSuccess);
    }

    [Fact]
    public void An_inactive_list_is_left_alone()
    {
        var product = CreateProduct(new(_default.Id, 100m, null), new(_pix.Id, 95m, null));
        Assert.True(_pix.Deactivate(0).IsSuccess);

        Reprice(product, 200m);

        Assert.Equal((200m, 95m), (On(product, _default), On(product, _pix)));
    }

    [Fact]
    public void A_list_the_product_is_not_priced_on_stays_without_a_price()
    {
        var product = CreateProduct(new ProductPriceInput(_default.Id, 100m, null));

        Reprice(product, 200m);

        Assert.Equal(_default.Id, Assert.Single(product.Prices).PriceListId);
    }

    [Fact]
    public void The_discount_floor_is_kept_only_while_it_fits_under_the_new_price()
    {
        var product = CreateProduct(new(_default.Id, 100m, 60m), new(_pix.Id, 95m, 40m));

        Reprice(product, 50m);

        Assert.Null(product.Prices.Single(p => p.PriceListId == _default.Id).MinPrice);
        Assert.Equal(40m, product.Prices.Single(p => p.PriceListId == _pix.Id).MinPrice); // under 47.50
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(10.999, false)]
    [InlineData(10.99, true)]
    public void Only_a_positive_price_in_cents_is_accepted(decimal price, bool valid) =>
        Assert.Equal(valid, IsValid(new ProductDefaultPrice(Guid.NewGuid(), price)));

    [Fact]
    public void A_request_names_each_product_once_and_has_a_limit()
    {
        var price = new ProductDefaultPrice(Guid.NewGuid(), 10m);
        var many = Enumerable.Range(0, SetDefaultPricesValidator.MaxProducts + 1)
            .Select(_ => new ProductDefaultPrice(Guid.NewGuid(), 10m)).ToArray();

        Assert.False(IsValid());
        Assert.False(IsValid(price, price));
        Assert.False(IsValid(many));
        Assert.True(IsValid(many[1..]));
    }

    [Fact]
    public async Task Several_products_are_repriced_in_one_save()
    {
        var shirt = CreateProduct(new(_default.Id, 100m, null), new(_pix.Id, 95m, null));
        var shoes = CreateProduct(new ProductPriceInput(_default.Id, 300m, null));

        var (result, saves) = await Handle([shirt, shoes], new(shirt.Id, 80m), new(shoes.Id, 350m));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, saves);
        Assert.Equal((80m, 76m, 350m), (On(shirt, _default), On(shirt, _pix), On(shoes, _default)));
    }

    [Fact]
    public async Task Nothing_is_saved_when_one_of_the_products_is_missing()
    {
        var shirt = CreateProduct(new ProductPriceInput(_default.Id, 100m, null));

        var (result, saves) = await Handle([shirt], new(shirt.Id, 80m), new(Guid.NewGuid(), 50m));

        Assert.Equal("product.not_found", result.Error.Code);
        Assert.Equal(0, saves);
        Assert.Equal(100m, On(shirt, _default));
    }

    private static bool IsValid(params ProductDefaultPrice[] prices) =>
        new SetDefaultPricesValidator().Validate(new SetDefaultPricesCommand(prices)).IsValid;

    private async Task<(Result Result, int Saves)> Handle(Product[] stored, params ProductDefaultPrice[] prices)
    {
        var saves = 0;
        var handler = new SetDefaultPricesCommandHandler(
            Fake<IProductRepository>(("GetForRepricingAsync", _ => Task.FromResult<IReadOnlyList<Product>>(stored))),
            Fake<IPriceListRepository>(("GetAllAsync", _ => Task.FromResult<IReadOnlyList<PriceList>>(Lists))),
            Fake<IUnitOfWork>(("SaveChangesAsync", _ => Task.FromResult(++saves))),
            Fake<ISecurityAuditService>(),
            Fake<ITenantContext>(("get_TenantId", _ => Tenant)),
            Fake<ICurrentUserService>(("get_CurrentUserId", _ => "user")));

        return (await handler.Handle(new SetDefaultPricesCommand(prices), CancellationToken.None), saves);
    }
}
