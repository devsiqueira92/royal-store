using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Domain.Customers;
using RoyalStore.Infrastructure.Persistence.Encryption;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        // The contact consent (071) is all-or-nothing: a date without its version, or the opposite, proves nothing.
        builder.ToTable("Customers", table => table.HasCheckConstraint("CK_Customers_ContactConsent_Complete",
            "(\"ContactAcceptedAt\" IS NULL) = (\"ContactTermsVersion\" IS NULL)"));

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();

        builder.Property(e => e.Name)
            .HasMaxLength(150)
            .IsRequired();

        // PII, encrypted at rest (text columns; the domain enforces the plaintext limits). Document
        // is normalised to digits (CPF 11 / CNPJ 14) and optional; lookups and the per-tenant
        // uniqueness rule go through its blind index, never the ciphertext.
        builder.Property(e => e.Document).IsEncrypted();
        // Alphanumeric: a CNPJ may hold letters (IN RFB 2.229/2024).
        builder.HasBlindIndex(nameof(Customer.Document), BlindIndexKind.Alphanumeric);

        // Blind-indexed (digits only) so the checkout can find a customer by phone; not unique —
        // relatives often share one.
        builder.Property(e => e.Phone).IsEncrypted();
        builder.HasBlindIndex(nameof(Customer.Phone), BlindIndexKind.Digits);

        builder.Property(e => e.BirthDate).IsEncrypted();

        builder.Property(e => e.ContactAcceptedAt);
        builder.Property(e => e.ContactTermsVersion);

        builder.Property(e => e.LoyaltyTierId)
            .IsRequired();

        builder.Property(e => e.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(e => e.UpdatedAt).IsRequired();
        builder.Property(e => e.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasIndex(e => e.TenantId);
        builder.HasIndex(nameof(Customer.TenantId), BlindIndex.PropertyName(nameof(Customer.Document))).IsUnique();
        builder.HasIndex(nameof(Customer.TenantId), BlindIndex.PropertyName(nameof(Customer.Phone)));

        // Bumped by every address and contact consent change; protects the one-default rule (045 research
        // Decision 4) and the consent history across concurrent requests.
        builder.Property(e => e.Version)
            .IsRequired()
            .IsConcurrencyToken();

        // Cascade is never actually exercised — customers are deactivated, not deleted — it just
        // states that addresses and consent entries are owned by their customer.
        builder.HasMany(e => e.Addresses)
            .WithOne()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.ContactConsentHistory)
            .WithOne()
            .HasForeignKey(c => c.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        // The collections are exposed read-only, so EF must write through the backing fields.
        builder.Navigation(e => e.Addresses).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(e => e.ContactConsentHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        // A tier in use can't be deleted (FR-014, enforced by ILoyaltyTierUsageChecker) — Restrict
        // makes that explicit rather than relying on the usage check alone.
        builder.HasOne(e => e.LoyaltyTier)
            .WithMany()
            .HasForeignKey(e => e.LoyaltyTierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
