using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Domain.Customers;
using RoyalStore.Domain.Suppliers;
using RoyalStore.Infrastructure.Persistence.Encryption;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();

        builder.Property(s => s.Name)
            .HasMaxLength(150)
            .IsRequired();

        // The document accepts a CPF too (DocumentValidator), so a sole-trader supplier's is PII:
        // encrypted, with uniqueness on its blind index. Phone and the street-level address fields
        // likewise; zip code, neighborhood, city and state stay plaintext (as on CustomerAddress).
        builder.Property(s => s.Cnpj).IsEncrypted();
        // Alphanumeric: a CNPJ may hold letters (IN RFB 2.229/2024).
        builder.HasBlindIndex(nameof(Supplier.Cnpj), BlindIndexKind.Alphanumeric);

        builder.Property(s => s.Phone).IsEncrypted();

        builder.Property(s => s.ZipCode).HasMaxLength(PostalAddress.ZipCodeLength);
        builder.Property(s => s.Street).IsEncrypted();
        builder.Property(s => s.Number).IsEncrypted();
        builder.Property(s => s.Neighborhood).HasMaxLength(PostalAddress.NeighborhoodMaxLength);
        builder.Property(s => s.City).HasMaxLength(PostalAddress.CityMaxLength);
        builder.Property(s => s.State).HasMaxLength(PostalAddress.StateLength);
        builder.Property(s => s.Complement).IsEncrypted();

        builder.Property(s => s.IsActive).IsRequired();

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();
        builder.Property(s => s.UpdatedBy).HasMaxLength(450).IsRequired();

        var cnpjHash = BlindIndex.PropertyName(nameof(Supplier.Cnpj));
        builder.HasIndex(nameof(Supplier.TenantId), cnpjHash)
            .IsUnique()
            .HasFilter($"\"{cnpjHash}\" IS NOT NULL");

        builder.HasIndex(s => s.TenantId);
    }
}
