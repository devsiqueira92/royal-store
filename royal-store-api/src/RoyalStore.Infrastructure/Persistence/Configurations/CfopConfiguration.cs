using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class CfopConfiguration : IEntityTypeConfiguration<Cfop>
{
    public void Configure(EntityTypeBuilder<Cfop> builder)
    {
        builder.ToTable("Cfops", table =>
        {
            table.HasCheckConstraint("CK_Cfops_Period", "\"EffectiveEnd\" >= \"EffectiveStart\"");
            table.HasCheckConstraint("CK_Cfops_Code", "length(\"Code\") = 4");
            table.HasCheckConstraint("CK_Cfops_FuelIndicator", "\"FuelIndicator\" BETWEEN 0 AND 2");
        });

        builder.HasKey(x => x.Id);

        // The table is loaded by hand: a load has no id.
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Code).HasMaxLength(Cfop.CodeLength).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Note).HasColumnType("text").IsRequired();
        builder.Property(x => x.EffectiveStart).IsRequired();

        // A code may come back with a new wording: one row for each period.
        builder.HasIndex(x => new { x.Code, x.EffectiveStart }).IsUnique();
    }
}
