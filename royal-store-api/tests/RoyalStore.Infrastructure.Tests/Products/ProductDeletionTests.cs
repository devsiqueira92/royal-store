using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Inventory;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Persistence;
using RoyalStore.Infrastructure.Tests.Security;

namespace RoyalStore.Infrastructure.Tests.Products;

/// <summary>A product can be deleted for good while its sales stay as sold (real Npgsql model, no database).</summary>
public sealed class ProductDeletionTests
{
    private static readonly IModel Model = new RoyalStoreContext(
        new DbContextOptionsBuilder<RoyalStoreContext>().UseNpgsql("Host=unused").Options,
        new EmptyTenant(),
        TestKeys.Service()).Model;

    private sealed class EmptyTenant : ITenantContext
    {
        public Guid TenantId => Guid.Empty;
    }

    [Fact]
    public void Sale_lines_hold_no_foreign_key_to_the_catalog()
    {
        var saleItem = Model.FindEntityType(typeof(SaleItem))!;

        Assert.DoesNotContain(saleItem.GetForeignKeys(), fk =>
            fk.PrincipalEntityType.ClrType == typeof(Product)
            || fk.PrincipalEntityType.ClrType == typeof(ProductVariant));
    }

    [Fact]
    public void Deleting_a_product_cascades_only_to_its_own_rows()
    {
        // Owned types (the measure) live in the product's own row.
        var referencing = Model.FindEntityType(typeof(Product))!.GetReferencingForeignKeys()
            .Where(fk => !fk.IsOwnership)
            .ToList();

        // Stock movements go with their product (074 FR-017); purchase items keep a snapshot instead.
        Assert.True(referencing.Select(fk => fk.DeclaringEntityType.ClrType).ToHashSet()
            .SetEquals([typeof(ProductVariant), typeof(ProductPhoto), typeof(ProductPrice), typeof(StockMovement)]));
        Assert.All(referencing, fk => Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior));
    }

    [Fact]
    public void A_sale_line_keeps_the_category_it_was_sold_under()
    {
        var categoryId = Guid.NewGuid();
        var fiscal = new SaleItemFiscalSnapshot("0", "61091000", null, "5102", "102", "49", null, null, null, false);

        var item = SaleItem.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            ItemType.Product, "Camiseta", null, 1, 10m, 0m, 0m,
            new SaleItemCatalogSnapshot("M", "M", null, null, null, "UN"), fiscal,
            SaleItemTaxRates.None, categoryId).Value;

        Assert.Equal(categoryId, item.CategoryId);
    }
}
