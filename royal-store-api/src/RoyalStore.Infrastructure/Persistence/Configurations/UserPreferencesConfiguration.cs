using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class UserPreferencesConfiguration : IEntityTypeConfiguration<UserPreferences>
{
    public void Configure(EntityTypeBuilder<UserPreferences> builder)
    {
        builder.ToTable("UserPreferences");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.UserId).HasMaxLength(450).IsRequired();
        builder.Property(p => p.Theme).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(p => p.Language).HasConversion<string>().HasMaxLength(8).IsRequired();
        builder.Property(p => p.TimeZone).HasMaxLength(UserPreferences.TimeZoneMaxLength).IsRequired();
        // Default only fills rows saved before the column existed: they keep the menu entry.
        builder.Property(p => p.UseLoyalty).HasDefaultValue(true).IsRequired();
        builder.Property(p => p.MaxInstallments).HasDefaultValue(UserPreferences.DefaultMaxInstallments).IsRequired();

        builder.OwnsOne(p => p.NotificationChannels, channels =>
        {
            channels.Property(c => c.Email).HasColumnName("NotifyByEmail").IsRequired();
            channels.Property(c => c.Whatsapp).HasColumnName("NotifyByWhatsapp").IsRequired();
            channels.Property(c => c.Browser).HasColumnName("NotifyByBrowser").IsRequired();
        });
        builder.Navigation(p => p.NotificationChannels).IsRequired();

        builder.OwnsOne(p => p.ProductNotifications, product =>
        {
            product.Property(c => c.Newsletter).HasColumnName("ReceiveNewsletter").IsRequired();
            product.Property(c => c.WeeklyReports).HasColumnName("ReceiveWeeklyReports").IsRequired();
            product.Property(c => c.Offers).HasColumnName("ReceiveOffers").IsRequired();
        });
        builder.Navigation(p => p.ProductNotifications).IsRequired();

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();
        builder.Property(p => p.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasOne<UserEntity>()
            .WithOne()
            .HasForeignKey<UserPreferences>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.UserId).IsUnique();
        builder.HasIndex(p => p.TenantId);
    }
}
