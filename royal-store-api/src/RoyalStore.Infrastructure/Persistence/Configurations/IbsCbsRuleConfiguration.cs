using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Application.Fiscal.IbsCbs;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class IbsCbsRuleConfiguration : IEntityTypeConfiguration<IbsCbsRule>
{
    public void Configure(EntityTypeBuilder<IbsCbsRule> builder)
    {
        builder.ToTable("IbsCbsRules");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.Operation).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.NcmPrefix).HasMaxLength(IbsCbsRule.NcmLength);
        builder.Property(x => x.ClassificationCode).HasMaxLength(IbsCbsClassification.CodeLength).IsRequired();

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired();
        builder.Property(x => x.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasOne<TaxProfileTemplate>()
            .WithMany()
            .HasForeignKey(x => x.TaxProfileTemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        // Two rules with the same conditions would leave the choice to chance. "Any" counts as a value, hence the nulls.
        builder.HasIndex(x => new { x.TenantId, x.Operation, x.TaxProfileTemplateId, x.NcmPrefix })
            .IsUnique()
            .AreNullsDistinct(false)
            .HasDatabaseName(IbsCbsRuleErrors.ConditionsIndex);
    }
}
