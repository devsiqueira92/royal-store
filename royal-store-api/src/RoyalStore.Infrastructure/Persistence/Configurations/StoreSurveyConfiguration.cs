using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class StoreSurveyConfiguration : IEntityTypeConfiguration<StoreSurvey>
{
    public void Configure(EntityTypeBuilder<StoreSurvey> builder)
    {
        builder.ToTable("StoreSurveys");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.Segment).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(s => s.InventoryControl).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(s => s.UsesManagementSystem).IsRequired();
        builder.Property(s => s.CurrentSystem).HasMaxLength(StoreSurvey.CurrentSystemMaxLength);
        builder.Property(s => s.AcquisitionChannel).HasConversion<string>().HasMaxLength(32).IsRequired();

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();
        builder.Property(s => s.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasIndex(s => s.TenantId).IsUnique();
    }
}
