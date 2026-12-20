using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Inventory;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.TenantId).IsRequired();
        builder.Property(m => m.ProductId).IsRequired();

        // No foreign key to ProductVariants: removing a variant keeps its history (074 edge cases).
        builder.Property(m => m.VariantId).IsRequired();

        builder.Property(m => m.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(m => m.Quantity).HasPrecision(18, Purchase.QuantityDecimals).IsRequired();
        builder.Property(m => m.UnitCost).HasPrecision(18, Product.AverageCostDecimals).IsRequired();
        builder.Property(m => m.VariantStockAfter).HasPrecision(18, Purchase.QuantityDecimals);
        builder.Property(m => m.AverageCostBefore).HasPrecision(18, Product.AverageCostDecimals).IsRequired();
        builder.Property(m => m.AverageCostAfter).HasPrecision(18, Product.AverageCostDecimals).IsRequired();
        builder.Property(m => m.Reason).HasMaxLength(StockMovement.ReasonMaxLength);
        builder.Property(m => m.OccurredAt).IsRequired();

        builder.Property(m => m.CreatedAt).IsRequired();
        builder.Property(m => m.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(m => m.UpdatedAt).IsRequired();
        builder.Property(m => m.UpdatedBy).HasMaxLength(450).IsRequired();

        // The history goes with its product when the product is deleted (FR-017).
        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(m => new { m.TenantId, m.ProductId, m.OccurredAt });
        builder.HasIndex(m => new { m.VariantId, m.OccurredAt });
        builder.HasIndex(m => m.SourceId);
    }
}
