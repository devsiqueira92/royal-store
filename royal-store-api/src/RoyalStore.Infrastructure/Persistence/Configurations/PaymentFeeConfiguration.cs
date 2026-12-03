using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class PaymentFeeConfiguration : IEntityTypeConfiguration<PaymentFee>
{
    public void Configure(EntityTypeBuilder<PaymentFee> builder)
    {
        builder.ToTable("PaymentFees");

        builder.HasKey(e => e.Id);

        // The entity generates its own id. Without this, a fee added to a tracked payment is mistaken
        // for an existing row and updated instead of inserted.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.Type).HasConversion<int>().IsRequired();
        builder.Property(e => e.ValueType).HasConversion<int>().IsRequired();
        builder.Property(e => e.Value).HasPrecision(18, 4).IsRequired();
        builder.Property(e => e.Brand).HasConversion<int?>();
        builder.Property(e => e.Period).HasConversion<int?>();
        builder.Property(e => e.Description).HasMaxLength(PaymentFee.DescriptionMaxLength);

        builder.HasIndex(e => e.TenantId);
    }
}
