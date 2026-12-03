using RoyalStore.Application.Products;
using RoyalStore.Application.Products.Commands.SetDefaultPrice;
using RoyalStore.Domain.Catalog;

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
        Assert.True(_pix.SetRule(_default, -5m, 0).IsSuccess);
        Assert.True(_credit.SetRule(_default, 8m, 0).IsSuccess);
    }

    private Product CreateProduct(params ProductPriceInput[] prices)
    {
        var template = TaxProfileTemplate.Create(Tenant, "Padrão", null, ItemType.Product,
            "5102", "00", "01", "01", isSelectiveTax: false, isDefault: true).Value;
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
        Assert.True(wholesalePix.SetRule(_manual, -10m, 0).IsSuccess);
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
        Assert.Equal(valid, new SetDefaultPriceValidator().Validate(new SetDefaultPriceCommand(Guid.NewGuid(), price)).IsValid);
}
