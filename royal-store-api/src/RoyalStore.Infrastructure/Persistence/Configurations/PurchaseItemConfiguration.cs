using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class PurchaseItemConfiguration : IEntityTypeConfiguration<PurchaseItem>
{
    public void Configure(EntityTypeBuilder<PurchaseItem> builder)
    {
        builder.ToTable("PurchaseItems", table =>
        {
            table.HasCheckConstraint("CK_PurchaseItems_Quantity_Positive", "\"Quantity\" > 0");
            table.HasCheckConstraint("CK_PurchaseItems_UnitCost_NonNegative", "\"UnitCost\" >= 0");
        });

        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.PurchaseId).IsRequired();

        // No foreign keys to Products/ProductVariants: a product can be deleted after it was bought;
        // the snapshot below keeps the purchase readable (as SaleItems since migration 50).
        builder.Property(i => i.ProductId).IsRequired();
        builder.Property(i => i.VariantId).IsRequired();

        builder.Property(i => i.ProductName).HasMaxLength(PurchaseItem.ProductNameMaxLength).IsRequired();
        builder.Property(i => i.VariantLabel).HasMaxLength(PurchaseItem.VariantLabelMaxLength).IsRequired();
        builder.Property(i => i.Sku).HasMaxLength(PurchaseItem.SkuMaxLength);

        builder.Property(i => i.Quantity).HasPrecision(18, Purchase.QuantityDecimals).IsRequired();
        builder.Property(i => i.UnitCost).HasPrecision(18, Purchase.CostDecimals).IsRequired();
        builder.Property(i => i.AllocatedFreight).HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.AllocatedDiscount).HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.LandedUnitCost).HasPrecision(18, Purchase.CostDecimals).IsRequired();
        builder.Property(i => i.SortOrder).IsRequired();

        builder.Ignore(i => i.Value);
        builder.Ignore(i => i.LineTotal);

        builder.HasIndex(i => i.PurchaseId);
        builder.HasIndex(i => new { i.TenantId, i.ProductId });
    }
}
