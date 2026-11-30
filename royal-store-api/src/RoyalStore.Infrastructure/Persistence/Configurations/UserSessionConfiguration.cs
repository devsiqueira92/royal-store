using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.UserId).HasMaxLength(450).IsRequired();
        builder.Property(s => s.DeviceType).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(s => s.Browser).HasMaxLength(ClientDevice.BrowserMaxLength).IsRequired();
        builder.Property(s => s.Os).HasMaxLength(ClientDevice.OsMaxLength).IsRequired();
        builder.Property(s => s.IpAddress).HasMaxLength(ClientDevice.IpAddressMaxLength).IsRequired();
        builder.Property(s => s.Location).HasMaxLength(ClientDevice.LocationMaxLength);
        builder.Property(s => s.StartedAt).IsRequired();
        builder.Property(s => s.LastSeenAt).IsRequired();
        builder.Property(s => s.ExpiresAt).IsRequired();
        builder.Property(s => s.RevokedAt);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();
        builder.Property(s => s.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasOne<UserEntity>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // "Active sessions of this user" is the hot query (sessions list, end others, deletion).
        builder.HasIndex(s => new { s.UserId, s.RevokedAt, s.ExpiresAt });
        builder.HasIndex(s => s.TenantId);
    }
}
