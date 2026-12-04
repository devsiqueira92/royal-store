using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Customers;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

/// <summary>Insert-only: a trigger of the ContactConsent migration refuses to change a row. Deletes stay allowed,
/// because the erasure of a store (068) takes everything.</summary>
public sealed class ContactConsentEntryConfiguration : IEntityTypeConfiguration<ContactConsentEntry>
{
    public void Configure(EntityTypeBuilder<ContactConsentEntry> builder)
    {
        builder.ToTable("ContactConsentEntries");

        builder.HasKey(e => e.Id);

        // The entity generates its own id. Without this, an entry added to a tracked customer is mistaken for an
        // existing row and updated instead of inserted.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.CustomerId).IsRequired();
        builder.Property(e => e.Action).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.TermsVersion).IsRequired();
        builder.Property(e => e.OccurredAt).IsRequired();

        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(e => e.UpdatedAt).IsRequired();
        builder.Property(e => e.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasIndex(e => e.TenantId);

        // The relationship to Customer is configured on the Customer side (CustomerConfiguration).
    }
}
