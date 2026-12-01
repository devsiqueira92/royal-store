using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class BillingProfileConfiguration : IEntityTypeConfiguration<BillingProfile>
{
    public void Configure(EntityTypeBuilder<BillingProfile> builder)
    {
        builder.ToTable("BillingProfiles");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.LegalName).HasMaxLength(BillingProfile.LegalNameMaxLength).IsRequired();
        builder.Property(p => p.Cnpj).HasMaxLength(CnpjValidator.Length).IsRequired();
        builder.Property(p => p.StateRegistration).HasMaxLength(BillingProfile.StateRegistrationMaxLength).IsRequired();
        builder.Property(p => p.FinanceEmail).HasMaxLength(BillingProfile.FinanceEmailMaxLength).IsRequired();
        builder.Property(p => p.ExternalCustomerId).HasMaxLength(255);

        // Company data printed on invoices — public by nature, so stored in plaintext.
        builder.OwnsOne(p => p.Address, address =>
        {
            address.Property(a => a.ZipCode).HasColumnName("AddressZipCode").HasMaxLength(BillingAddress.ZipCodeLength).IsRequired();
            address.Property(a => a.Street).HasColumnName("AddressStreet").HasMaxLength(BillingAddress.StreetMaxLength).IsRequired();
            address.Property(a => a.Number).HasColumnName("AddressNumber").HasMaxLength(BillingAddress.NumberMaxLength).IsRequired();
            address.Property(a => a.Complement).HasColumnName("AddressComplement").HasMaxLength(BillingAddress.ComplementMaxLength);
            address.Property(a => a.District).HasColumnName("AddressDistrict").HasMaxLength(BillingAddress.DistrictMaxLength).IsRequired();
            address.Property(a => a.City).HasColumnName("AddressCity").HasMaxLength(BillingAddress.CityMaxLength).IsRequired();
            address.Property(a => a.State).HasColumnName("AddressState").HasMaxLength(BillingAddress.StateLength).IsRequired();
        });
        builder.Navigation(p => p.Address).IsRequired();

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();
        builder.Property(p => p.UpdatedBy).HasMaxLength(450).IsRequired();

        // One billing profile per store.
        builder.HasIndex(p => p.TenantId).IsUnique();
    }
}
