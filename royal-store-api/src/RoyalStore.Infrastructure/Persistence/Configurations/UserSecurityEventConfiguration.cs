using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class UserSecurityEventConfiguration : IEntityTypeConfiguration<UserSecurityEvent>
{
    public void Configure(EntityTypeBuilder<UserSecurityEvent> builder)
    {
        builder.ToTable("UserSecurityEvents");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.UserId).HasMaxLength(450).IsRequired();
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(e => e.OccurredAt).IsRequired();
        builder.Property(e => e.IpAddress).HasMaxLength(ClientDevice.IpAddressMaxLength).IsRequired();
        builder.Property(e => e.Location).HasMaxLength(ClientDevice.LocationMaxLength);
        builder.Property(e => e.Device).HasMaxLength(UserSecurityEvent.DeviceMaxLength).IsRequired();

        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(e => e.UpdatedAt).IsRequired();
        builder.Property(e => e.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasOne<UserEntity>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.UserId, e.OccurredAt });
        builder.HasIndex(e => e.TenantId);
    }
}
