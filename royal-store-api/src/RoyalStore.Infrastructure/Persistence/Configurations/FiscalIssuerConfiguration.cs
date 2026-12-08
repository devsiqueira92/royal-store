using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Infrastructure.Persistence.Encryption;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class FiscalIssuerConfiguration : IEntityTypeConfiguration<FiscalIssuer>
{
    public void Configure(EntityTypeBuilder<FiscalIssuer> builder)
    {
        builder.ToTable("FiscalIssuers");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.LegalName).HasMaxLength(FiscalIssuer.LegalNameMaxLength).IsRequired();
        builder.Property(i => i.TradeName).HasMaxLength(FiscalIssuer.TradeNameMaxLength).IsRequired();
        builder.Property(i => i.Cnpj).HasMaxLength(CnpjValidator.Length).IsRequired();
        builder.Property(i => i.StateRegistration).HasMaxLength(FiscalIssuer.StateRegistrationMaxLength).IsRequired();
        builder.Property(i => i.TaxRegime).HasConversion<int>().IsRequired();
        builder.Property(i => i.Environment).HasConversion<int>().IsRequired();
        builder.Property(i => i.NfceSeries).IsRequired();
        builder.Property(i => i.ProviderCompanyId).HasMaxLength(FiscalIssuer.ProviderIdMaxLength);

        // The tokens let anyone issue documents in the store's name: encrypted at rest.
        builder.Property(i => i.ProductionToken).IsEncrypted();
        builder.Property(i => i.HomologationToken).IsEncrypted();

        builder.Ignore(i => i.CanIssue);
        builder.Ignore(i => i.ActiveToken);

        // Printed on every NFC-e: public by nature, stored in plaintext.
        builder.OwnsOne(i => i.Address, address =>
        {
            address.Property(a => a.ZipCode).HasColumnName("AddressZipCode").HasMaxLength(BillingAddress.ZipCodeLength).IsRequired();
            address.Property(a => a.Street).HasColumnName("AddressStreet").HasMaxLength(BillingAddress.StreetMaxLength).IsRequired();
            address.Property(a => a.Number).HasColumnName("AddressNumber").HasMaxLength(BillingAddress.NumberMaxLength).IsRequired();
            address.Property(a => a.Complement).HasColumnName("AddressComplement").HasMaxLength(BillingAddress.ComplementMaxLength);
            address.Property(a => a.District).HasColumnName("AddressDistrict").HasMaxLength(BillingAddress.DistrictMaxLength).IsRequired();
            address.Property(a => a.City).HasColumnName("AddressCity").HasMaxLength(BillingAddress.CityMaxLength).IsRequired();
            address.Property(a => a.State).HasColumnName("AddressState").HasMaxLength(BillingAddress.StateLength).IsRequired();
        });
        builder.Navigation(i => i.Address).IsRequired();

        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(i => i.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(i => i.UpdatedAt).IsRequired();
        builder.Property(i => i.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasIndex(i => i.TenantId).IsUnique();
    }
}
