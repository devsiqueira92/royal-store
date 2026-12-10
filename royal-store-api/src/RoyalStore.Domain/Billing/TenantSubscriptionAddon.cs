using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>An integration on a store's subscription: one Stripe subscription item.</summary>
public sealed class TenantSubscriptionAddon : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid TenantSubscriptionId { get; private set; }
    public Guid AddonId { get; private set; }
    public string AddonCode { get; private set; } = string.Empty;
    public string StripePriceId { get; private set; } = string.Empty;
    public long AmountInCents { get; private set; }

    /// <summary>Stripe subscription item (<c>si_…</c>), once the provider created it.</summary>
    public string? StripeSubscriptionItemId { get; private set; }

    public AddonStatus Status { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public DateTimeOffset? ActivatedAt { get; private set; }
    public DateTimeOffset? RemovedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    /// <summary>The store may use the integration: confirmed, and not yet confirmed gone.</summary>
    public bool IsUsable => Status is AddonStatus.Active or AddonStatus.PendingRemoval;

    private TenantSubscriptionAddon() : base(Guid.NewGuid()) { }

    internal TenantSubscriptionAddon(Guid tenantId, Guid subscriptionId, IntegrationAddon addon, DateTimeOffset now)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        TenantSubscriptionId = subscriptionId;
        AddonId = addon.Id;
        AddonCode = addon.Code;
        StripePriceId = addon.StripePriceId;
        AmountInCents = addon.AmountInCents;
        Status = AddonStatus.PendingActivation;
        RequestedAt = now;
    }

    internal void AttachItem(string itemId) => StripeSubscriptionItemId = itemId;

    internal void Activate(DateTimeOffset at)
    {
        Status = AddonStatus.Active;
        ActivatedAt = at;
    }

    internal void RequestRemoval() => Status = AddonStatus.PendingRemoval;

    internal void Remove(DateTimeOffset at)
    {
        Status = AddonStatus.Removed;
        RemovedAt = at;
    }
}
