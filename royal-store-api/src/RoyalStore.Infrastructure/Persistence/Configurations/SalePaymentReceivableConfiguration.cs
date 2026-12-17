using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Expenses;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

public sealed class SalePaymentReceivableConfiguration : IEntityTypeConfiguration<SalePaymentReceivable>
{
    public void Configure(EntityTypeBuilder<SalePaymentReceivable> builder)
    {
        builder.ToTable("SalePaymentReceivables");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.Installment).IsRequired();
        builder.Property(e => e.DueDate).IsRequired();
        builder.Property(e => e.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(e => e.FeeAmount).HasPrecision(18, 2).IsRequired();
        builder.Ignore(e => e.NetAmount);
        builder.Property(e => e.Status).HasConversion<int>().IsRequired();
        builder.Property(e => e.Guaranteed).IsRequired();
        builder.Property(e => e.ReceivedAmount).HasPrecision(18, 2);
        builder.Property(e => e.Notes).HasMaxLength(SalePaymentReceivable.NotesMaxLength);

        // Accounts are never deleted while money points at them: deactivated instead.
        builder.HasOne<FinancialAccount>()
            .WithMany()
            .HasForeignKey(e => e.FinancialAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        // Two receipts of the same installment at once: the second one fails instead of overwriting.
        builder.Property(e => e.Version).IsRequired().IsConcurrencyToken();

        builder.HasIndex(e => new { e.SalePaymentId, e.Installment }).IsUnique();

        // What is still to be received, by date: the store's accounts receivable.
        builder.HasIndex(e => new { e.TenantId, e.Status, e.DueDate });
    }
}
