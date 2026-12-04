using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Application.Notifications;
using RoyalStore.Domain.Notifications;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.TenantId).IsRequired();
        builder.Property(n => n.Type).HasConversion<string>().HasMaxLength(60).IsRequired();

        // No foreign key: the source is a different table for each kind of record.
        builder.Property(n => n.SourceType).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(n => n.SourceId).IsRequired();

        builder.Property(n => n.OccurredOn).IsRequired();
        builder.Property(n => n.Data).HasColumnType("jsonb").IsRequired();

        builder.Property(n => n.CreatedAt).IsRequired();
        builder.Property(n => n.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(n => n.UpdatedAt).IsRequired();
        builder.Property(n => n.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasMany(n => n.Deliveries)
            .WithOne(d => d.Notification)
            .HasForeignKey(d => d.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);

        // The collection is exposed read-only, so EF must write through the backing field.
        builder.Navigation(n => n.Deliveries).UsePropertyAccessMode(PropertyAccessMode.Field);

        // THE idempotency guarantee: an event is stored once, however many runs or servers try. A check before the
        // insert would lose the race between the two.
        builder.HasIndex(n => new { n.TenantId, n.Type, n.SourceId, n.OccurredOn })
            .IsUnique()
            .HasDatabaseName(NotificationIndexNames.Event);
    }
}
