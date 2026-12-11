using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Catalog;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("ProductVariants");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.ProductId).IsRequired();

        builder.Property(v => v.TenantId).IsRequired();

        builder.Property(v => v.Size).HasMaxLength(50);

        builder.Property(v => v.Color).HasMaxLength(50);

        builder.Property(v => v.OptionName).HasMaxLength(50);

        builder.Property(v => v.Sku).HasMaxLength(50);

        builder.Property(v => v.Barcode).HasMaxLength(14);

        builder.Property(v => v.StockQuantity)
            .HasPrecision(18, 3);

        builder.Property(v => v.MinStockQuantity)
            .HasPrecision(18, 3);

        builder.HasIndex(v => new { v.TenantId, v.Sku })
            .IsUnique()
            .HasFilter("\"Sku\" IS NOT NULL");

        builder.HasIndex(v => v.ProductId);

        // Persistence-only normalized search column (accent- and punctuation-insensitive).
        // Populated by the fn_normalize_search_text function created in the InitialCreate migration.
        // A null Sku normalizes to an empty string (fn_normalize_search_text coalesces to ''), not null.
        builder.Property<string>("NormalizedSku")
            .HasMaxLength(4000)
            .HasComputedColumnSql("fn_normalize_search_text(\"Sku\")", stored: true);

        builder.HasIndex("NormalizedSku");

        // POS search: LIKE '%term%' on the SKU, ILIKE '%term%' on the barcode.
        builder.HasIndex(["NormalizedSku"], "IX_ProductVariants_NormalizedSku_Trgm")
            .HasMethod("gin").HasOperators("gin_trgm_ops");
        builder.HasIndex(v => v.Barcode, "IX_ProductVariants_Barcode_Trgm")
            .HasMethod("gin").HasOperators("gin_trgm_ops");
    }
}
