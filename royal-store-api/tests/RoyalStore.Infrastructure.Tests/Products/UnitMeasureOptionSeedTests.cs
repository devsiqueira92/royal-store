using RoyalStore.Domain.Catalog;

namespace RoyalStore.Infrastructure.Tests.Products;

public sealed class UnitMeasureOptionSeedTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    [Fact]
    public void Defaults_belong_to_the_tenant_and_have_unique_codes()
    {
        var defaults = UnitMeasureOption.SeedDefaults(Tenant);

        Assert.All(defaults, o => Assert.Equal(Tenant, o.TenantId));
        Assert.Equal(defaults.Count, defaults.Select(o => o.Code).Distinct().Count());
    }

    /// <summary>A product's unit defaults to UN: every store must have it.</summary>
    [Fact]
    public void Defaults_include_the_product_default_unit()
    {
        Assert.Contains(UnitMeasureOption.SeedDefaults(Tenant), o => o.Code == "UN");
    }

    [Fact]
    public void Each_tenant_gets_its_own_rows()
    {
        var first = UnitMeasureOption.SeedDefaults(Tenant);
        var second = UnitMeasureOption.SeedDefaults(Guid.NewGuid());

        Assert.Empty(first.Select(o => o.Id).Intersect(second.Select(o => o.Id)));
    }
}
