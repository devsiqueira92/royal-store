using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class SalePaymentFeeConfiguration : IEntityTypeConfiguration<SalePaymentFee>
{
    public void Configure(EntityTypeBuilder<SalePaymentFee> builder)
    {
        builder.ToTable("SalePaymentFees");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.Type).HasConversion<int>().IsRequired();
        builder.Property(e => e.ValueType).HasConversion<int>().IsRequired();
        builder.Property(e => e.Value).HasPrecision(18, 4).IsRequired();
        builder.Property(e => e.Period).HasConversion<int?>();
        builder.Property(e => e.Description).HasMaxLength(PaymentFee.DescriptionMaxLength);
        builder.Property(e => e.Amount).HasPrecision(18, 2).IsRequired();

        builder.HasIndex(e => e.TenantId);
    }
}
