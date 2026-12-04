using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class IbsCbsClassificationConfiguration : IEntityTypeConfiguration<IbsCbsClassification>
{
    public void Configure(EntityTypeBuilder<IbsCbsClassification> builder)
    {
        // The table is loaded by hand, so what the domain would refuse has to be refused here.
        builder.ToTable("IbsCbsClassifications", table =>
        {
            table.HasCheckConstraint("CK_IbsCbsClassifications_Code",
                "length(\"Code\") = 6 AND substr(\"Code\", 1, 3) = \"CstCode\"");
            table.HasCheckConstraint("CK_IbsCbsClassifications_Period", "\"EffectiveEnd\" >= \"EffectiveStart\"");
            table.HasCheckConstraint("CK_IbsCbsClassifications_Reductions",
                "\"IbsReduction\" >= 0 AND \"IbsReduction\" <= 100 AND \"CbsReduction\" >= 0 AND \"CbsReduction\" <= 100");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Indicators).HasColumnType("jsonb").HasDefaultValueSql("'{}'").IsRequired();

        builder.Property(x => x.CstCode).HasMaxLength(IbsCbsCst.CodeLength).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(IbsCbsClassification.CodeLength).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(500).IsRequired();

        // text: the official descriptions quote whole articles of the law.
        builder.Property(x => x.Description).IsRequired();
        builder.Property(x => x.RateType).HasMaxLength(100);
        builder.Property(x => x.IbsReduction).HasPrecision(7, 4).HasDefaultValue(0m).IsRequired();
        builder.Property(x => x.CbsReduction).HasPrecision(7, 4).HasDefaultValue(0m).IsRequired();
        builder.Property(x => x.LegalReference).HasMaxLength(500);
        builder.Property(x => x.EffectiveStart).IsRequired();

        builder.HasOne<IbsCbsCst>()
            .WithMany()
            .HasForeignKey(x => x.CstCode)
            .HasPrincipalKey(x => x.Code)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.Code, x.EffectiveStart }).IsUnique();
    }
}
