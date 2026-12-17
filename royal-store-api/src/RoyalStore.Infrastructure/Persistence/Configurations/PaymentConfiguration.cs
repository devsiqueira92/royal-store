using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Application.Payments;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();

        builder.Property(e => e.Name).HasMaxLength(Payment.NameMaxLength).IsRequired();
        builder.Property(e => e.NormalizedName).HasMaxLength(Payment.NameMaxLength).IsRequired();

        // Stored as the enum's number (equal to the fiscal code); clients translate it.
        builder.Property(e => e.PaymentMethod)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(e => e.PaymentType)
            .HasMaxLength(2)
            .IsFixedLength()
            .IsRequired();

        builder.Property(e => e.MaxInstallments).IsRequired();

        // integer[] of CardBrand values.
        builder.PrimitiveCollection(e => e.AcceptedBrands)
            .ElementType(e => e.HasConversion<int>())
            .IsRequired();

        builder.HasMany(e => e.Fees)
            .WithOne()
            .HasForeignKey(f => f.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(e => e.Discount).IsRequired();

        builder.Property(e => e.PassFeesToCustomer).IsRequired();

        builder.Property(e => e.SettlementDays).IsRequired();
        builder.Property(e => e.SettlementIntervalDays).IsRequired();

        builder.Property(e => e.Active).IsRequired();

        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(e => e.UpdatedAt).IsRequired();
        builder.Property(e => e.UpdatedBy).HasMaxLength(450).IsRequired();

        // Names unique per store ignoring case and surrounding spaces. Fiscal codes may repeat
        // ("Boleto à vista" and "Boleto 15 dias" are both "15").
        builder.HasIndex(e => new { e.TenantId, e.NormalizedName })
            .IsUnique()
            .HasDatabaseName(PaymentErrors.NameIndex);
    }
}
