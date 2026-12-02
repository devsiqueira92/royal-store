using RoyalStore.Application.Sales.Commands.RegisterSale;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Catalog;

namespace RoyalStore.Infrastructure.Tests.Sales;

/// <summary>The sale line snapshots the product's cost, which the dashboard's gross profit reads.</summary>
public sealed class SaleItemEnricherTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    [Fact]
    public void Cost_price_is_the_product_cost_not_the_sale_price()
    {
        var (product, variant) = BuildProduct(baseCostPrice: 12.50m, salePrice: 30m);

        var result = SaleItemEnricher.Enrich(
            new RegisterSaleItem(variant.Id, product.Id, 2m),
            TenantId, Guid.NewGuid(), product, variant, unitPrice: 30m, ibptTax: null);

        Assert.True(result.IsSuccess);
        Assert.Equal(30m, result.Value.UnitPrice);
        Assert.Equal(12.50m, result.Value.CostPrice);
        Assert.Equal(60m, result.Value.TotalPrice);
    }

    private static (Product Product, ProductVariant Variant) BuildProduct(decimal baseCostPrice, decimal salePrice)
    {
        var priceList = PriceList.Create(TenantId, "Varejo").Value;
        Assert.True(priceList.MarkAsDefault(productsWithoutPrice: 0).IsSuccess);

        var template = TaxProfileTemplate.Create(TenantId, "Padrão", null, ItemType.Product,
            "5102", "00", "01", "01", isSelectiveTax: false, isDefault: true).Value;

        var product = Product.CreateProduct(
            TenantId, Guid.NewGuid(), "Camiseta", "CAM-01", stockTrack: false,
            [new ProductPriceInput(priceList.Id, salePrice, null)], [priceList],
            baseCostPrice, null, "UN", "61091000", null, "0",
            null, null, null, null, null,
            template, overrideTaxProfile: false, null, null, null, null, null).Value;

        var variant = product.AddVariant(TenantId, "M", null, null, "CAM-01-M", null, null, null).Value;

        return (product, variant);
    }
}
