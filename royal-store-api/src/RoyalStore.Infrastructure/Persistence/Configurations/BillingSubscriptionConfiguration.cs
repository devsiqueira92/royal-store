using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoyalStore.Domain.Billing;
using RoyalStore.Infrastructure.Persistence.Encryption;

namespace RoyalStore.Infrastructure.Persistence.Configurations;

internal static class BillingAuditColumns
{
    public static void Map<T>(EntityTypeBuilder<T> builder) where T : class, Domain.Primitives.IAuditableEntity
    {
        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.CreatedBy).HasMaxLength(450).IsRequired();
        builder.Property(e => e.UpdatedAt).IsRequired();
        builder.Property(e => e.UpdatedBy).HasMaxLength(450).IsRequired();
    }
}

public sealed class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.ToTable("SubscriptionPlans");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Code).HasMaxLength(SubscriptionPlan.CodeMaxLength).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(SubscriptionPlan.NameMaxLength).IsRequired();
        builder.Property(p => p.StripePriceId).HasMaxLength(SubscriptionPlan.ProviderIdMaxLength).IsRequired();
        builder.Property(p => p.Currency).HasMaxLength(3).IsRequired();
        BillingAuditColumns.Map(builder);

        builder.HasIndex(p => p.Code).IsUnique();
        // At most one default plan.
        builder.HasIndex(p => p.IsDefault).IsUnique().HasFilter("\"IsDefault\"");
    }
}

public sealed class IntegrationAddonConfiguration : IEntityTypeConfiguration<IntegrationAddon>
{
    public void Configure(EntityTypeBuilder<IntegrationAddon> builder)
    {
        builder.ToTable("IntegrationAddons");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Code).HasMaxLength(IntegrationAddon.CodeMaxLength).IsRequired();
        builder.Property(a => a.Name).HasMaxLength(IntegrationAddon.NameMaxLength).IsRequired();
        builder.Property(a => a.Description).HasMaxLength(IntegrationAddon.DescriptionMaxLength).IsRequired();
        builder.Property(a => a.StripePriceId).HasMaxLength(SubscriptionPlan.ProviderIdMaxLength).IsRequired();
        builder.Property(a => a.Currency).HasMaxLength(3).IsRequired();
        BillingAuditColumns.Map(builder);

        builder.HasIndex(a => a.Code).IsUnique();
    }
}

public sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("Coupons", t => t.HasCheckConstraint("CK_Coupons_OneDiscount",
            "(\"PercentOff\" IS NULL) <> (\"AmountOffInCents\" IS NULL)"));
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Code).HasMaxLength(Coupon.CodeMaxLength).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(Coupon.NameMaxLength).IsRequired();
        builder.Property(c => c.PercentOff).HasPrecision(5, 2);
        builder.Property(c => c.Currency).HasMaxLength(3).IsRequired();
        builder.Property(c => c.StripeCouponId).HasMaxLength(SubscriptionPlan.ProviderIdMaxLength);
        BillingAuditColumns.Map(builder);

        builder.HasIndex(c => c.Code).IsUnique();
    }
}

public sealed class TenantSubscriptionConfiguration : IEntityTypeConfiguration<TenantSubscription>
{
    public void Configure(EntityTypeBuilder<TenantSubscription> builder)
    {
        builder.ToTable("TenantSubscriptions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.PlanCode).HasMaxLength(SubscriptionPlan.CodeMaxLength).IsRequired();
        builder.Property(s => s.StripePriceId).HasMaxLength(TenantSubscription.ProviderIdMaxLength).IsRequired();
        builder.Property(s => s.StripeCustomerId).HasMaxLength(TenantSubscription.ProviderIdMaxLength);
        builder.Property(s => s.StripeSubscriptionId).HasMaxLength(TenantSubscription.ProviderIdMaxLength);
        builder.Property(s => s.LastProvisioningError).HasMaxLength(TenantSubscription.ErrorMaxLength);

        // Personal data (the admin's e-mail): encrypted at rest.
        builder.Property(s => s.BillingEmail).IsEncrypted();

        BillingAuditColumns.Map(builder);

        builder.HasOne<SubscriptionPlan>().WithMany().HasForeignKey(s => s.PlanId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Addons).WithOne().HasForeignKey(a => a.TenantSubscriptionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Addons).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(s => s.Discounts).WithOne().HasForeignKey(d => d.TenantSubscriptionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Discounts).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(s => s.History).WithOne().HasForeignKey(e => e.TenantSubscriptionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.History).UsePropertyAccessMode(PropertyAccessMode.Field);

        // One subscription per store; a provider id belongs to one store only.
        builder.HasIndex(s => s.TenantId).IsUnique();
        builder.HasIndex(s => s.StripeCustomerId).IsUnique().HasFilter("\"StripeCustomerId\" IS NOT NULL");
        builder.HasIndex(s => s.StripeSubscriptionId).IsUnique().HasFilter("\"StripeSubscriptionId\" IS NOT NULL");
        builder.HasIndex(s => s.Status);
    }
}

public sealed class TenantSubscriptionAddonConfiguration : IEntityTypeConfiguration<TenantSubscriptionAddon>
{
    public void Configure(EntityTypeBuilder<TenantSubscriptionAddon> builder)
    {
        builder.ToTable("TenantSubscriptionAddons");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.AddonCode).HasMaxLength(IntegrationAddon.CodeMaxLength).IsRequired();
        builder.Property(a => a.StripePriceId).HasMaxLength(TenantSubscription.ProviderIdMaxLength).IsRequired();
        builder.Property(a => a.StripeSubscriptionItemId).HasMaxLength(TenantSubscription.ProviderIdMaxLength);
        BillingAuditColumns.Map(builder);

        builder.HasOne<IntegrationAddon>().WithMany().HasForeignKey(a => a.AddonId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => a.StripeSubscriptionItemId).IsUnique().HasFilter("\"StripeSubscriptionItemId\" IS NOT NULL");
        builder.HasIndex(a => new { a.TenantId, a.AddonCode });
    }
}

/// <summary>Append-only history; indexed for per-store timelines and for metrics by type and period.</summary>
public sealed class TenantSubscriptionEventConfiguration : IEntityTypeConfiguration<TenantSubscriptionEvent>
{
    public void Configure(EntityTypeBuilder<TenantSubscriptionEvent> builder)
    {
        builder.ToTable("TenantSubscriptionEvents");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.Type).HasMaxLength(TenantSubscriptionEvent.TypeMaxLength).IsRequired();
        builder.Property(e => e.Detail).HasMaxLength(TenantSubscriptionEvent.DetailMaxLength);
        BillingAuditColumns.Map(builder);

        builder.HasIndex(e => new { e.TenantId, e.OccurredAt });
        builder.HasIndex(e => new { e.Type, e.OccurredAt });
    }
}

public sealed class TenantDiscountConfiguration : IEntityTypeConfiguration<TenantDiscount>
{
    public void Configure(EntityTypeBuilder<TenantDiscount> builder)
    {
        builder.ToTable("TenantDiscounts");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.CouponCode).HasMaxLength(Coupon.CodeMaxLength).IsRequired();
        builder.Property(d => d.StripeCouponId).HasMaxLength(TenantSubscription.ProviderIdMaxLength).IsRequired();
        BillingAuditColumns.Map(builder);

        builder.HasOne<Coupon>().WithMany().HasForeignKey(d => d.CouponId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(d => new { d.TenantId, d.Status });
    }
}

public sealed class StripeWebhookEventConfiguration : IEntityTypeConfiguration<StripeWebhookEvent>
{
    public void Configure(EntityTypeBuilder<StripeWebhookEvent> builder)
    {
        builder.ToTable("StripeWebhookEventsProcessed");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.EventId).HasMaxLength(StripeWebhookEvent.EventIdMaxLength).IsRequired();
        builder.Property(e => e.Type).HasMaxLength(StripeWebhookEvent.TypeMaxLength).IsRequired();

        // The idempotency guarantee.
        builder.HasIndex(e => e.EventId).IsUnique();
        builder.HasIndex(e => e.ProcessedAt);
    }
}
