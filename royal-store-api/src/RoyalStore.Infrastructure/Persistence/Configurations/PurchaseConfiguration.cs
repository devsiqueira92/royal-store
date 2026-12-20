using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Purchases;
using RoyalStore.Domain.Suppliers;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> builder)
    {
        builder.ToTable("Purchases", table =>
        {
            table.HasCheckConstraint("CK_Purchases_Freight_NonNegative", "\"Freight\" >= 0");
            table.HasCheckConstraint("CK_Purchases_Discount_NonNegative", "\"Discount\" >= 0");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.Number).IsRequired();
        builder.Property(p => p.PurchaseDate).IsRequired();
        builder.Property(p => p.InvoiceNumber).HasMaxLength(Purchase.InvoiceNumberMaxLength);
        builder.Property(p => p.Freight).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.Discount).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.Notes).HasMaxLength(Purchase.NotesMaxLength);

        builder.Property(p => p.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(p => p.Version)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();
        builder.Property(p => p.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.Ignore(p => p.Subtotal);
        builder.Ignore(p => p.Total);

        // A supplier that has purchases cannot be deleted (074 edge cases), as for expenses.
        builder.HasOne<Supplier>()
            .WithMany()
            .HasForeignKey(p => p.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Items)
            .WithOne()
            .HasForeignKey(i => i.PurchaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Sequential per store (FR-001): the unique index turns a race on the next number into a
        // conflict the application retries, never a duplicate.
        builder.HasIndex(p => new { p.TenantId, p.Number }).IsUnique();
        builder.HasIndex(p => new { p.TenantId, p.PurchaseDate });
        builder.HasIndex(p => new { p.TenantId, p.Status });
        builder.HasIndex(p => p.SupplierId);
    }
}
