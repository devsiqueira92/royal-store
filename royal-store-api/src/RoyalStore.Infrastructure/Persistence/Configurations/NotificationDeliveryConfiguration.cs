using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Identity;
using RoyalStore.Domain.Notifications;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> builder)
    {
        builder.ToTable("NotificationDeliveries");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.UserId).HasMaxLength(450).IsRequired();
        builder.Property(d => d.Channel).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(d => d.SentAt);
        builder.Property(d => d.ReadAt);

        builder.Property(d => d.CreatedAt).IsRequired();
        builder.Property(d => d.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(d => d.UpdatedAt).IsRequired();
        builder.Property(d => d.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasOne<UserEntity>()
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // A person gets a notification once on each channel.
        builder.HasIndex(d => new { d.NotificationId, d.UserId, d.Channel }).IsUnique();

        // The inbox, in its order.
        builder.HasIndex(d => new { d.UserId, d.Channel, d.CreatedAt, d.Id });

        // The number on the bell, asked by every open app every few minutes: only the unread rows are in it.
        builder.HasIndex(d => new { d.UserId, d.Channel })
            .HasFilter("\"ReadAt\" IS NULL")
            .HasDatabaseName("IX_NotificationDeliveries_Unread");

        builder.HasIndex(d => d.TenantId);
    }
}
