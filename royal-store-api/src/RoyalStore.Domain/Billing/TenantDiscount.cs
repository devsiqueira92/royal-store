using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>
/// A coupon applied to a store's subscription. Carries a copy of what the stacking rule needs (kind, stackable,
/// Stripe id), so the rule never depends on the coupon being edited later.
/// </summary>
public sealed class TenantDiscount : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid TenantSubscriptionId { get; private set; }
    public Guid CouponId { get; private set; }
    public string CouponCode { get; private set; } = string.Empty;
    public string StripeCouponId { get; private set; } = string.Empty;
    public CouponKind Kind { get; private set; }
    public bool IsStackable { get; private set; }
    public DiscountStatus Status { get; private set; }
    public DateTimeOffset GrantedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    /// <summary>Pending or active: what the provider subscription should carry.</summary>
    public bool IsInForce => Status != DiscountStatus.Ended;

    private TenantDiscount() : base(Guid.NewGuid()) { }

    internal TenantDiscount(Guid tenantId, Guid subscriptionId, Coupon coupon, DateTimeOffset now) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        TenantSubscriptionId = subscriptionId;
        CouponId = coupon.Id;
        CouponCode = coupon.Code;
        StripeCouponId = coupon.StripeCouponId!;
        Kind = coupon.Kind;
        IsStackable = coupon.IsStackable;
        Status = DiscountStatus.Pending;
        GrantedAt = now;
    }

    internal void Confirm() => Status = DiscountStatus.Active;

    internal void End(DateTimeOffset at)
    {
        Status = DiscountStatus.Ended;
        EndedAt = at;
    }
}
