using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Tests.Domain;

/// <summary>The tax profile template is optional: without one, the product has no fiscal classification of its own.</summary>
public sealed class OptionalTaxProfileTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    private static Result<Product> Create(bool overrideTaxProfile = false, string? cfop = null, string? icmsCst = null,
        string? pisCofinsCst = null, bool? isSelectiveTax = null)
    {
        var priceList = PriceList.Create(TenantId, "Varejo").Value;
        priceList.MarkAsDefault(productsWithoutPrice: 0);

        return Product.CreateProduct(
            TenantId, Guid.NewGuid(), "Camiseta", "CAM-01", false,
            [new ProductPriceInput(priceList.Id, 30m, null)], [priceList],
            10m, null, "UN", "61091000", null, "0",
            null, null, null, null, null,
            null, overrideTaxProfile, cfop, icmsCst, pisCofinsCst, isSelectiveTax, null);
    }

    [Fact]
    public void A_product_is_created_without_a_template_and_has_no_fiscal_classification()
    {
        var product = Create().Value;

        Assert.Null(product.TaxProfileTemplateId);
        Assert.Equal(new ProductFiscalProfile(null, null, null, false), product.ResolveFiscalProfile().Value);
    }

    [Fact]
    public void Without_a_template_an_override_is_the_classification()
    {
        var product = Create(overrideTaxProfile: true, "5102", "102", "49", isSelectiveTax: false).Value;

        Assert.Equal(new ProductFiscalProfile("5102", "102", "49", false), product.ResolveFiscalProfile().Value);
    }

    [Fact]
    public void Without_a_template_only_rules_for_any_profile_apply()
    {
        var any = IbsCbsRule.Create(TenantId, FiscalOperation.Sale, null, null, "000001").Value;
        var forProfile = IbsCbsRule.Create(TenantId, FiscalOperation.Sale, Guid.NewGuid(), null, "000002").Value;

        Assert.Same(any, IbsCbsRule.MostSpecific([any, forProfile], FiscalOperation.Sale, null, "61091000"));
    }
}
