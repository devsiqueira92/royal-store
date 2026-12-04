using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class IbsCbsCstConfiguration : IEntityTypeConfiguration<IbsCbsCst>
{
    public void Configure(EntityTypeBuilder<IbsCbsCst> builder)
    {
        builder.ToTable("IbsCbsCsts", table => table.HasCheckConstraint(
            "CK_IbsCbsCsts_Period", "\"EffectiveEnd\" >= \"EffectiveStart\""));

        builder.HasKey(x => x.Id);

        // Defaults: the table is loaded by hand, and a load has neither of these.
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Indicators).HasColumnType("jsonb").HasDefaultValueSql("'{}'").IsRequired();

        builder.Property(x => x.Code).HasMaxLength(IbsCbsCst.CodeLength).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.EffectiveStart).IsRequired();

        // One row for each code: what the classifications point to.
        builder.HasAlternateKey(x => x.Code);
    }
}
