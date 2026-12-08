using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Tests.Domain;

/// <summary>The unit goes on the NFC-e as is (uCom, up to 6 characters): a product keeps a code, never an id.</summary>
public sealed class UnitOfMeasureTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    private static Result<Product> Create(string? unit)
    {
        var priceList = PriceList.Create(TenantId, "Varejo").Value;
        priceList.MarkAsDefault(productsWithoutPrice: 0);
        var template = TaxProfileTemplate.Create(TenantId, "Padrão", null, ItemType.Product,
            "5102", "102", "49", isSelectiveTax: false, isDefault: true).Value;

        return Product.CreateProduct(
            TenantId, Guid.NewGuid(), "Camiseta", "CAM-01", false,
            [new ProductPriceInput(priceList.Id, 30m, null)], [priceList],
            10m, null, unit!, "61091000", null, "0",
            null, null, null, null, null,
            template, overrideTaxProfile: false, null, null, null, null, null);
    }

    [Theory]
    [InlineData(" kg ", "KG")]
    [InlineData("", "UN")]
    [InlineData(null, "UN")]
    public void A_code_is_kept_trimmed_and_upper_case(string? unit, string expected) =>
        Assert.Equal(expected, Create(unit).Value.UnitOfMeasure);

    [Fact]
    public void An_option_id_is_refused() =>
        Assert.Equal("product.unit_of_measure_too_long", Create(Guid.NewGuid().ToString()).Error.Code);

    [Fact]
    public void An_option_code_cannot_exceed_six_characters()
    {
        Assert.Equal("unit_measure_option.code_too_long",
            UnitMeasureOption.Create(TenantId, "UNIDADE", "Unidade", "Unidade").Error.Code);
        Assert.Equal("PAR", UnitMeasureOption.Create(TenantId, " par ", "Par", "Par").Value.Code);
    }

    [Fact]
    public void Reissuing_takes_the_product_unit()
    {
        var fiscal = new SaleItemFiscalSnapshot("0", "61091000", null, "5102", "102", "49", null, null, null, false);
        var item = SaleItem.Create(Guid.NewGuid(), TenantId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            ItemType.Product, "Camiseta", null, 1, 10m, 0m, 0m,
            new SaleItemCatalogSnapshot("M", "M", null, null, null, Guid.NewGuid().ToString()), fiscal,
            SaleItemTaxRates.None).Value;

        Assert.True(item.RefreshFiscal(fiscal, ItemType.Product, "KG").IsSuccess);
        Assert.Equal("KG", item.Catalog.UnitMeasure);
    }
}
