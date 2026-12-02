using RoyalStore.Domain.Catalog;

namespace RoyalStore.Infrastructure.Tests.Domain;

/// <summary>
/// Product stock status from its variants: "out of stock" only when nothing can be sold; one sold-out
/// size among others in stock is a partial stock-out, not an out-of-stock product.
/// </summary>
public sealed class ProductStockStatusTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    [Fact]
    public void Every_variant_sold_out_is_out_of_stock() =>
        Assert.Equal(StockStatus.OutOfStock, Status((0m, null), (0m, null)));

    [Fact]
    public void Some_variants_sold_out_is_partial_stock() =>
        Assert.Equal(StockStatus.PartialStock, Status((0m, null), (5m, null)));

    [Fact]
    public void Partial_stock_wins_over_low_stock() =>
        Assert.Equal(StockStatus.PartialStock, Status((0m, null), (2m, 3m)));

    [Fact]
    public void A_variant_at_its_minimum_is_low_stock() =>
        Assert.Equal(StockStatus.LowStock, Status((3m, 3m), (10m, 2m)));

    [Fact]
    public void Every_variant_above_its_minimum_is_in_stock() =>
        Assert.Equal(StockStatus.InStock, Status((4m, 3m), (10m, null)));

    [Fact]
    public void A_single_sold_out_variant_is_out_of_stock() =>
        Assert.Equal(StockStatus.OutOfStock, Status((0m, null)));

    [Fact]
    public void A_product_without_stock_control_is_in_stock() =>
        Assert.Equal(StockStatus.InStock, Status(stockTrack: false, (0m, null)));

    private static StockStatus Status(params (decimal? Quantity, decimal? Minimum)[] variants) =>
        Status(stockTrack: true, variants);

    private static StockStatus Status(bool stockTrack, params (decimal? Quantity, decimal? Minimum)[] variants)
    {
        var priceList = PriceList.Create(TenantId, "Varejo").Value;
        Assert.True(priceList.MarkAsDefault(productsWithoutPrice: 0).IsSuccess);

        var template = TaxProfileTemplate.Create(TenantId, "Padrão", null, ItemType.Product,
            "5102", "00", "01", "01", isSelectiveTax: false, isDefault: true).Value;

        var product = Product.CreateProduct(
            TenantId, Guid.NewGuid(), "Camiseta", "CAM-01", stockTrack,
            [new ProductPriceInput(priceList.Id, 30m, null)], [priceList],
            10m, null, "UN", "61091000", null, "0",
            null, null, null, null, null,
            template, overrideTaxProfile: false, null, null, null, null, null).Value;

        var sizes = new[] { "P", "M", "G", "GG" };
        for (var i = 0; i < variants.Length; i++)
        {
            var (quantity, minimum) = variants[i];
            Assert.True(product.AddVariant(TenantId, sizes[i], null, null, $"CAM-01-{sizes[i]}", $"789000000000{i}",
                quantity, minimum ?? 0m).IsSuccess);
        }

        return product.GetStockStatus();
    }
}
