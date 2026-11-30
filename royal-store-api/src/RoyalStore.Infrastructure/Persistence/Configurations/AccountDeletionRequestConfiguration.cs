using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Accounts;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

/// <summary>
/// No foreign keys on purpose: the request must outlive the user and the tenant it erases, as the
/// record that the erasure happened. No query filter either (see RoyalStoreContext).
/// </summary>
public sealed class AccountDeletionRequestConfiguration : IEntityTypeConfiguration<AccountDeletionRequest>
{
    public void Configure(EntityTypeBuilder<AccountDeletionRequest> builder)
    {
        builder.ToTable("AccountDeletionRequests");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.UserId).HasMaxLength(450).IsRequired();
        builder.Property(r => r.Scope).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(r => r.RequestedAt).IsRequired();
        builder.Property(r => r.ScheduledFor).IsRequired();
        builder.Property(r => r.CancelledAt);
        builder.Property(r => r.CompletedAt);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(r => r.UpdatedAt).IsRequired();
        builder.Property(r => r.UpdatedBy).HasMaxLength(450).IsRequired();

        builder.HasIndex(r => new { r.Status, r.ScheduledFor });
        builder.HasIndex(r => new { r.TenantId, r.Status });
        builder.HasIndex(r => new { r.UserId, r.Status });
    }
}
