using System.Net.Mail;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Billing;

/// <summary>
/// A store's subscription: the core plan plus its integration add-ons and discounts, mirrored from Stripe.
/// One per tenant. The provider is the source of truth for money; this aggregate holds what the platform needs
/// to decide what a store may use, and changes only from provider answers and confirmed events.
/// </summary>
public sealed class TenantSubscription : Entity, IAuditableEntity
{
    public const int ProviderIdMaxLength = 255;
    public const int EmailMaxLength = 254;
    public const int ErrorMaxLength = 500;

    private readonly List<TenantSubscriptionAddon> _addons = [];
    private readonly List<TenantDiscount> _discounts = [];
    private readonly List<TenantSubscriptionEvent> _history = [];

    public Guid TenantId { get; private set; }
    public Guid PlanId { get; private set; }
    public string PlanCode { get; private set; } = string.Empty;
    public string StripePriceId { get; private set; } = string.Empty;
    public int TrialDays { get; private set; }

    /// <summary>Where the provider sends invoices. Personal data: stored encrypted.</summary>
    public string BillingEmail { get; private set; } = string.Empty;

    /// <summary>Stripe customer (<c>cus_…</c>). Bound to this tenant only.</summary>
    public string? StripeCustomerId { get; private set; }

    /// <summary>Stripe subscription (<c>sub_…</c>). Bound to this tenant only.</summary>
    public string? StripeSubscriptionId { get; private set; }

    public SubscriptionStatus Status { get; private set; }
    public DateTimeOffset? TrialEndsAt { get; private set; }
    public DateTimeOffset? CurrentPeriodEndsAt { get; private set; }
    public bool CancelAtPeriodEnd { get; private set; }
    public DateTimeOffset? LastPaymentAt { get; private set; }
    public DateTimeOffset? LastPaymentFailedAt { get; private set; }

    /// <summary>
    /// When the store fell behind on payment (entered <see cref="SubscriptionStatus.PastDue"/> or
    /// <see cref="SubscriptionStatus.Unpaid"/>); null while it is in good standing. Starts the grace period.
    /// </summary>
    public DateTimeOffset? PastDueSince { get; private set; }

    /// <summary>When the last provider state applied happened: older events arriving late are ignored.</summary>
    public DateTimeOffset? ProviderStateAt { get; private set; }

    public int ProvisioningAttempts { get; private set; }
    public string? LastProvisioningError { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    public IReadOnlyList<TenantSubscriptionAddon> Addons => _addons.AsReadOnly();
    public IReadOnlyList<TenantDiscount> Discounts => _discounts.AsReadOnly();

    /// <summary>
    /// Changes recorded since the aggregate was loaded (append-only; never loaded back, saved with the aggregate).
    /// The full history is read from its own table.
    /// </summary>
    public IReadOnlyList<TenantSubscriptionEvent> History => _history.AsReadOnly();

    /// <summary>Stripe coupons the provider subscription should carry.</summary>
    public IReadOnlyList<string> CouponIdsInForce =>
        _discounts.Where(d => d.IsInForce).Select(d => d.StripeCouponId).Distinct().ToList();

    /// <summary>The store may change add-ons and discounts: the provider subscription exists and is alive.</summary>
    public bool IsChangeable =>
        StripeSubscriptionId is not null
        && Status is SubscriptionStatus.Trialing or SubscriptionStatus.Active or SubscriptionStatus.PastDue;

    private TenantSubscription() : base(Guid.NewGuid()) { }

    /// <summary>
    /// What the store may do with the platform, given its status. Static so it can be decided from a projection,
    /// without loading the aggregate.
    /// <list type="bullet">
    /// <item>Pending, trialing or active: everything.</item>
    /// <item>Past due or unpaid: everything, with a warning, for <paramref name="gracePeriod"/> from
    /// <paramref name="pastDueSince"/>; read-only after it.</item>
    /// <item>Canceled, incomplete or paused: read-only.</item>
    /// </list>
    /// </summary>
    public static SubscriptionAccess AccessFor(SubscriptionStatus status, DateTimeOffset? pastDueSince,
        DateTimeOffset now, TimeSpan gracePeriod) => status switch
    {
        SubscriptionStatus.PendingProvisioning or SubscriptionStatus.Trialing or SubscriptionStatus.Active
            => SubscriptionAccess.Full,
        SubscriptionStatus.PastDue or SubscriptionStatus.Unpaid
            => now < (pastDueSince ?? now) + gracePeriod ? SubscriptionAccess.Warning : SubscriptionAccess.ReadOnly,
        _ => SubscriptionAccess.ReadOnly,
    };

    public SubscriptionAccess AccessAt(DateTimeOffset now, TimeSpan gracePeriod) =>
        AccessFor(Status, PastDueSince, now, gracePeriod);

    public static Result<TenantSubscription> Enroll(Guid tenantId, SubscriptionPlan plan, string billingEmail)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("subscription.tenant_required", "Tenant identifier is required.");

        if (!plan.IsActive)
            return Error.Validation("subscription.plan_inactive", "The plan is not available.");

        var email = billingEmail?.Trim().ToLowerInvariant() ?? string.Empty;
        if (email.Length is 0 or > EmailMaxLength || !MailAddress.TryCreate(email, out _))
            return Error.Validation("subscription.invalid_email", "Billing e-mail is invalid.");

        return new TenantSubscription
        {
            TenantId = tenantId,
            PlanId = plan.Id,
            PlanCode = plan.Code,
            StripePriceId = plan.StripePriceId,
            TrialDays = plan.TrialDays,
            BillingEmail = email,
            Status = SubscriptionStatus.PendingProvisioning,
        };
    }

    // ── Provisioning ────────────────────────────────────────────────────────────

    public Result LinkCustomer(string customerId)
    {
        if (StripeCustomerId is not null && StripeCustomerId != customerId)
            return Result.Failure(Error.Conflict("subscription.customer_already_linked",
                "The store is already linked to another provider customer."));

        StripeCustomerId = customerId;
        return Result.Success();
    }

    public Result CompleteProvisioning(ProviderSubscriptionSnapshot snapshot)
    {
        if (Status != SubscriptionStatus.PendingProvisioning)
            return Result.Failure(Error.Conflict("subscription.already_provisioned", "The subscription already exists."));

        if (snapshot.CustomerId != StripeCustomerId)
            return Result.Failure(Error.Conflict("subscription.customer_mismatch",
                "The provider subscription belongs to another customer."));

        StripeSubscriptionId = snapshot.SubscriptionId;
        LastProvisioningError = null;
        Apply(snapshot);
        return Result.Success();
    }

    public void RecordProvisioningFailure(string error)
    {
        ProvisioningAttempts++;
        LastProvisioningError = error.Length > ErrorMaxLength ? error[..ErrorMaxLength] : error;
    }

    // ── Discounts ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Adds a coupon, if it may be combined with the discounts in force: a non-stackable campaign is refused while a
    /// lifetime discount is in force (the lifetime one is never lost by accident), one campaign at a time, and never
    /// the same coupon twice.
    /// </summary>
    public Result<TenantDiscount> GrantDiscount(Coupon coupon, DateTimeOffset now)
    {
        if (coupon.StripeCouponId is null || !coupon.IsActive)
            return Error.Validation("coupon.not_available", "This coupon is not available.");

        var inForce = _discounts.Where(d => d.IsInForce).ToList();

        if (inForce.Any(d => d.CouponId == coupon.Id))
            return Error.Conflict("coupon.already_applied", "This coupon is already applied.");

        if (coupon.Kind == CouponKind.Lifetime && inForce.Any(d => d.Kind == CouponKind.Lifetime))
            return Error.Conflict("coupon.lifetime_already_applied", "The store already has a lifetime discount.");

        if (coupon.Kind == CouponKind.Campaign)
        {
            if (inForce.Any(d => d.Kind == CouponKind.Campaign))
                return Error.Conflict("coupon.campaign_already_applied",
                    "A campaign discount is already applied. Wait for it to end.");

            if (!coupon.IsStackable && inForce.Any(d => d.Kind == CouponKind.Lifetime))
                return Error.Conflict("coupon.not_stackable",
                    "This campaign cannot be combined with the store's lifetime discount.");
        }

        // A lifetime discount granted after a non-stackable campaign: the campaign keeps its place.
        if (coupon.Kind == CouponKind.Lifetime && inForce.Any(d => d.Kind == CouponKind.Campaign && !d.IsStackable))
            return Error.Conflict("coupon.not_stackable",
                "The campaign in force cannot be combined with a lifetime discount.");

        var discount = new TenantDiscount(TenantId, Id, coupon, now);
        _discounts.Add(discount);
        return discount;
    }

    // ── Add-ons ─────────────────────────────────────────────────────────────────

    public Result<TenantSubscriptionAddon> RequestAddon(IntegrationAddon addon, DateTimeOffset now)
    {
        if (!IsChangeable)
            return Error.Validation("subscription.not_changeable", "The subscription cannot be changed now.");

        if (!addon.IsActive)
            return Error.Validation("addon.not_available", "This integration is not available.");

        var existing = _addons.SingleOrDefault(a => a.AddonId == addon.Id && a.Status != AddonStatus.Removed);

        // A request whose provider answer never got saved (crash, timeout): asking again retries it with the same
        // request id, so the provider's idempotency returns the item it may already have created.
        if (existing is { Status: AddonStatus.PendingActivation, StripeSubscriptionItemId: null })
            return existing;

        if (existing is not null)
            return Error.Conflict("addon.already_requested", "This integration is already on the subscription.");

        var item = new TenantSubscriptionAddon(TenantId, Id, addon, now);
        _addons.Add(item);
        return item;
    }

    public Result AttachAddonItem(Guid addonItemId, string subscriptionItemId)
    {
        var item = _addons.SingleOrDefault(a => a.Id == addonItemId);
        if (item is null)
            return Result.Failure(Error.NotFound("addon.not_found", "Integration not found on the subscription."));

        item.AttachItem(subscriptionItemId);
        return Result.Success();
    }

    public Result<TenantSubscriptionAddon> RequestAddonRemoval(string addonCode)
    {
        if (!IsChangeable)
            return Error.Validation("subscription.not_changeable", "The subscription cannot be changed now.");

        var item = _addons.SingleOrDefault(a =>
            a.AddonCode == addonCode && a.Status is AddonStatus.Active or AddonStatus.PendingActivation);
        if (item is null)
            return Error.NotFound("addon.not_found", "Integration not found on the subscription.");

        if (item.StripeSubscriptionItemId is null)
            return Error.Conflict("addon.not_confirmed", "The integration is still being added. Try again shortly.");

        item.RequestRemoval();
        return item;
    }

    /// <summary>Drops an add-on whose provider call failed before any item existed.</summary>
    public void DiscardAddonRequest(Guid addonItemId) =>
        _addons.RemoveAll(a => a.Id == addonItemId && a.StripeSubscriptionItemId is null);

    /// <summary>
    /// The store asks to stop at the end of the paid period (true) or changes its mind (false). Recorded at once so
    /// the panel reflects it; the provider's snapshot confirms it.
    /// </summary>
    public Result SetCancelAtPeriodEnd(bool cancel, DateTimeOffset now)
    {
        if (!IsChangeable)
            return Result.Failure(Error.Validation("subscription.not_changeable", "The subscription cannot be changed now."));

        if (CancelAtPeriodEnd == cancel)
            return Result.Failure(Error.Validation(cancel ? "subscription.already_canceling" : "subscription.not_canceling",
                cancel ? "The subscription already ends at the period end." : "The subscription is not set to end."));

        CancelAtPeriodEnd = cancel;
        Track(cancel ? SubscriptionEventTypes.CancellationScheduled : SubscriptionEventTypes.CancellationWithdrawn,
            SubscriptionEventSource.Store, now, detail: $"periodEndsAt={CurrentPeriodEndsAt:O}");
        return Result.Success();
    }

    public bool HasUsableAddon(string addonCode) => _addons.Any(a => a.AddonCode == addonCode && a.IsUsable);

    // ── Provider state ──────────────────────────────────────────────────────────

    /// <summary>
    /// Applies what the provider reports. Add-ons and discounts are confirmed only here: an item present on a live
    /// subscription activates its add-on; one gone removes it. A snapshot older than the last applied is ignored.
    /// </summary>
    public IReadOnlyList<SubscriptionChange> Apply(ProviderSubscriptionSnapshot snapshot)
    {
        var changes = new List<SubscriptionChange>();

        if (snapshot.SubscriptionId != StripeSubscriptionId || snapshot.CustomerId != StripeCustomerId)
            return changes;

        if (ProviderStateAt is not null && snapshot.OccurredAt < ProviderStateAt)
            return changes;

        ProviderStateAt = snapshot.OccurredAt;

        var at = snapshot.OccurredAt;
        const SubscriptionEventSource provider = SubscriptionEventSource.Provider;

        if (Status != snapshot.Status)
        {
            changes.Add(new SubscriptionChange("subscription.status_changed", $"{Status} -> {snapshot.Status}"));
            Track(SubscriptionEventTypes.StatusChanged, provider, at, Status, snapshot.Status);
        }

        // Scheduled or withdrawn outside the app (Customer Portal, Dashboard); the app's own requests set it first.
        if (CancelAtPeriodEnd != snapshot.CancelAtPeriodEnd)
            Track(snapshot.CancelAtPeriodEnd
                    ? SubscriptionEventTypes.CancellationScheduled
                    : SubscriptionEventTypes.CancellationWithdrawn,
                provider, at, detail: $"periodEndsAt={snapshot.CurrentPeriodEndsAt:O}");

        SetStatus(snapshot.Status, at);
        TrialEndsAt = snapshot.TrialEndsAt;
        CurrentPeriodEndsAt = snapshot.CurrentPeriodEndsAt;
        CancelAtPeriodEnd = snapshot.CancelAtPeriodEnd;

        var live = snapshot.Status is SubscriptionStatus.Trialing or SubscriptionStatus.Active;

        foreach (var addon in _addons.Where(a => a.Status != AddonStatus.Removed))
        {
            var present = addon.StripeSubscriptionItemId is not null && snapshot.ItemIds.Contains(addon.StripeSubscriptionItemId);

            if (addon.Status == AddonStatus.PendingActivation && present && live)
            {
                addon.Activate(at);
                changes.Add(new SubscriptionChange("addon.activated", addon.AddonCode));
                Track(SubscriptionEventTypes.AddonActivated, provider, at, detail: addon.AddonCode);
            }
            else if (addon.Status != AddonStatus.PendingActivation && !present)
            {
                addon.Remove(at);
                changes.Add(new SubscriptionChange("addon.removed", addon.AddonCode));
                Track(SubscriptionEventTypes.AddonRemoved, provider, at, detail: addon.AddonCode);
            }
        }

        foreach (var discount in _discounts.Where(d => d.IsInForce))
        {
            var present = snapshot.CouponIds.Contains(discount.StripeCouponId);

            if (discount.Status == DiscountStatus.Pending && present)
            {
                discount.Confirm();
                changes.Add(new SubscriptionChange("discount.applied", discount.CouponCode));
                Track(SubscriptionEventTypes.DiscountApplied, provider, at, detail: discount.CouponCode);
            }
            else if (discount.Status == DiscountStatus.Active && !present)
            {
                discount.End(at);
                changes.Add(new SubscriptionChange("discount.ended", discount.CouponCode));
                Track(SubscriptionEventTypes.DiscountEnded, provider, at, detail: discount.CouponCode);
            }
        }

        if (snapshot.Status == SubscriptionStatus.Canceled)
        {
            foreach (var addon in _addons.Where(a => a.Status != AddonStatus.Removed))
            {
                addon.Remove(at);
                Track(SubscriptionEventTypes.AddonRemoved, provider, at, detail: addon.AddonCode);
            }
        }

        return changes;
    }

    public IReadOnlyList<SubscriptionChange> RecordPaymentSucceeded(DateTimeOffset at, long amountInCents)
    {
        LastPaymentAt = at;
        var changes = new List<SubscriptionChange> { new("invoice.paid", $"{amountInCents}") };
        Track(SubscriptionEventTypes.PaymentSucceeded, SubscriptionEventSource.Provider, at,
            detail: $"amountInCents={amountInCents}");

        // The snapshot event usually follows; a paid invoice already means the store is in good standing.
        if (Status is SubscriptionStatus.PastDue or SubscriptionStatus.Unpaid or SubscriptionStatus.Incomplete
            && (ProviderStateAt is null || at >= ProviderStateAt))
        {
            changes.Add(new SubscriptionChange("subscription.status_changed", $"{Status} -> {SubscriptionStatus.Active}"));
            Track(SubscriptionEventTypes.StatusChanged, SubscriptionEventSource.Provider, at, Status,
                SubscriptionStatus.Active, "payment");
            SetStatus(SubscriptionStatus.Active, at);
        }

        return changes;
    }

    public IReadOnlyList<SubscriptionChange> RecordPaymentFailed(DateTimeOffset at, long amountInCents)
    {
        LastPaymentFailedAt = at;
        var changes = new List<SubscriptionChange> { new("invoice.payment_failed", $"{amountInCents}") };
        Track(SubscriptionEventTypes.PaymentFailed, SubscriptionEventSource.Provider, at,
            detail: $"amountInCents={amountInCents}");

        if (Status is SubscriptionStatus.Active or SubscriptionStatus.Trialing
            && (ProviderStateAt is null || at >= ProviderStateAt))
        {
            changes.Add(new SubscriptionChange("subscription.status_changed", $"{Status} -> {SubscriptionStatus.PastDue}"));
            Track(SubscriptionEventTypes.StatusChanged, SubscriptionEventSource.Provider, at, Status,
                SubscriptionStatus.PastDue, "payment");
            SetStatus(SubscriptionStatus.PastDue, at);
        }

        return changes;
    }

    /// <summary>Sets the status and keeps <see cref="PastDueSince"/> in step: set on falling behind, cleared once
    /// the store is no longer behind. Moving between past due and unpaid keeps the original date.</summary>
    private void SetStatus(SubscriptionStatus status, DateTimeOffset at)
    {
        Status = status;

        if (status is SubscriptionStatus.PastDue or SubscriptionStatus.Unpaid)
            PastDueSince ??= at;
        else
            PastDueSince = null;
    }

    private void Track(string type, SubscriptionEventSource source, DateTimeOffset at,
        SubscriptionStatus? from = null, SubscriptionStatus? to = null, string? detail = null) =>
        _history.Add(new TenantSubscriptionEvent(TenantId, Id, type, source, at, from, to, detail));
}
