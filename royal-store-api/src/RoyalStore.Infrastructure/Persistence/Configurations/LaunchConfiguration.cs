using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Domain.Launch;
using RoyalStore.Infrastructure.Persistence.Encryption;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class LaunchVisitConfiguration : IEntityTypeConfiguration<LaunchVisit>
{
    public void Configure(EntityTypeBuilder<LaunchVisit> builder)
    {
        builder.ToTable("LaunchVisits");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();
        builder.Property(v => v.VisitedAt).IsRequired();
    }
}

public sealed class LaunchSignupConfiguration : IEntityTypeConfiguration<LaunchSignup>
{
    public void Configure(EntityTypeBuilder<LaunchSignup> builder)
    {
        builder.ToTable("LaunchSignups", t => t.HasCheckConstraint(
            "CK_LaunchSignups_Contact", "\"Email\" IS NOT NULL OR \"Phone\" IS NOT NULL"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.StoreName).HasMaxLength(LaunchSignup.StoreNameMaxLength).IsRequired();
        builder.Property(s => s.TermsVersion).IsRequired();
        builder.Property(s => s.AcceptedAt).IsRequired();

        // Contacts are PII: encrypted, with uniqueness on their blind indexes.
        builder.Property(s => s.Email).IsEncrypted();
        builder.HasBlindIndex(nameof(LaunchSignup.Email), BlindIndexKind.Email);
        builder.Property(s => s.Phone).IsEncrypted();
        builder.HasBlindIndex(nameof(LaunchSignup.Phone), BlindIndexKind.Digits);

        foreach (var contact in (string[])[nameof(LaunchSignup.Email), nameof(LaunchSignup.Phone)])
        {
            var hash = BlindIndex.PropertyName(contact);
            builder.HasIndex(hash).IsUnique().HasFilter($"\"{hash}\" IS NOT NULL");
        }

        builder.HasIndex(s => new { s.AcceptedAt, s.Id });
    }
}
