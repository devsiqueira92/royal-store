using RoyalStore.Domain.Billing;

namespace RoyalStore.Infrastructure.Tests.Billing;

public sealed class BillingDomainTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    internal static SubscriptionPlan Plan() =>
        SubscriptionPlan.Create("CORE", "Core", "price_core", 14_990, 14, isDefault: true).Value;

    internal static Coupon Lifetime(string code = "PIONEER")
    {
        var coupon = Coupon.Create(code, "Pioneer", CouponKind.Lifetime, 20m, null, CouponDuration.Forever, null,
            false, null, null).Value;
        coupon.LinkStripeCoupon($"co_{code}");
        return coupon;
    }

    internal static Coupon Campaign(string code, bool stackable, int months = 3)
    {
        var coupon = Coupon.Create(code, code, CouponKind.Campaign, 30m, null, CouponDuration.Repeating, months,
            stackable, null, null).Value;
        coupon.LinkStripeCoupon($"co_{code}");
        return coupon;
    }

    internal static IntegrationAddon Addon(string code = "WHATSAPP") =>
        IntegrationAddon.Create(code, code, null, $"price_{code.ToLowerInvariant()}", 4_990).Value;

    /// <summary>Provisioned and trialing, with the base item <c>si_base</c>.</summary>
    internal static TenantSubscription Provisioned(Guid? tenantId = null, string customer = "cus_1", string sub = "sub_1")
    {
        var subscription = TenantSubscription.Enroll(tenantId ?? Tenant, Plan(), "admin@store.test").Value;
        subscription.LinkCustomer(customer);
        subscription.CompleteProvisioning(Snapshot(subscription, Now, ["si_base"], []));
        return subscription;
    }

    internal static ProviderSubscriptionSnapshot Snapshot(TenantSubscription subscription, DateTimeOffset at,
        string[] items, string[] coupons, SubscriptionStatus status = SubscriptionStatus.Trialing,
        string? subscriptionId = null) =>
        new(subscriptionId ?? subscription.StripeSubscriptionId ?? "sub_1", subscription.StripeCustomerId!, status,
            Now.AddDays(14), Now.AddDays(14), false, items, coupons, subscription.TenantId, at);

    // ── Cancellation ──

    [Fact]
    public void Cancellation_is_scheduled_then_withdrawn()
    {
        var subscription = Provisioned();

        Assert.True(subscription.SetCancelAtPeriodEnd(true, Now).IsSuccess);
        Assert.True(subscription.CancelAtPeriodEnd);
        Assert.Equal("subscription.already_canceling", subscription.SetCancelAtPeriodEnd(true, Now).Error.Code);

        Assert.True(subscription.SetCancelAtPeriodEnd(false, Now).IsSuccess);
        Assert.False(subscription.CancelAtPeriodEnd);
        Assert.Equal("subscription.not_canceling", subscription.SetCancelAtPeriodEnd(false, Now).Error.Code);
    }

    [Fact]
    public void History_records_status_changes_cancellation_and_payments()
    {
        var subscription = Provisioned();
        subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), ["si_base"], [], SubscriptionStatus.Active));
        subscription.SetCancelAtPeriodEnd(true, Now.AddMinutes(2));
        subscription.RecordPaymentFailed(Now.AddMinutes(3), 12_990);

        var status = subscription.History.Where(e => e.Type == SubscriptionEventTypes.StatusChanged).ToList();
        Assert.Contains(status, e => e.FromStatus == SubscriptionStatus.PendingProvisioning && e.ToStatus == SubscriptionStatus.Trialing);
        Assert.Contains(status, e => e.FromStatus == SubscriptionStatus.Trialing && e.ToStatus == SubscriptionStatus.Active);
        Assert.Contains(status, e => e.FromStatus == SubscriptionStatus.Active && e.ToStatus == SubscriptionStatus.PastDue);

        var cancel = Assert.Single(subscription.History, e => e.Type == SubscriptionEventTypes.CancellationScheduled);
        Assert.Equal(SubscriptionEventSource.Store, cancel.Source);
        Assert.Single(subscription.History, e => e.Type == SubscriptionEventTypes.PaymentFailed);
    }

    [Fact]
    public void Cancellation_made_outside_the_app_is_recorded_from_the_provider()
    {
        var subscription = Provisioned();
        subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), ["si_base"], []) with { CancelAtPeriodEnd = true });

        var cancel = Assert.Single(subscription.History, e => e.Type == SubscriptionEventTypes.CancellationScheduled);
        Assert.Equal(SubscriptionEventSource.Provider, cancel.Source);
    }

    [Fact]
    public void Ended_subscription_cannot_be_canceled()
    {
        var subscription = Provisioned();
        subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), ["si_base"], [], SubscriptionStatus.Canceled));

        Assert.Equal("subscription.not_changeable", subscription.SetCancelAtPeriodEnd(true, Now).Error.Code);
    }

    [Fact]
    public void Unprovisioned_subscription_cannot_be_canceled()
    {
        var subscription = TenantSubscription.Enroll(Tenant, Plan(), "admin@store.test").Value;

        Assert.Equal("subscription.not_changeable", subscription.SetCancelAtPeriodEnd(true, Now).Error.Code);
    }

    // ── Coupons ──

    [Fact]
    public void Lifetime_coupon_must_last_forever()
    {
        var result = Coupon.Create("X", "X", CouponKind.Lifetime, 10m, null, CouponDuration.Repeating, 3, false, null, null);

        Assert.Equal("coupon.lifetime_must_be_forever", result.Error.Code);
    }

    [Fact]
    public void Campaign_coupon_cannot_last_forever()
    {
        var result = Coupon.Create("X", "X", CouponKind.Campaign, 10m, null, CouponDuration.Forever, null, true, null, null);

        Assert.Equal("coupon.campaign_cannot_be_forever", result.Error.Code);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(10, 500L)]
    public void Coupon_takes_exactly_one_discount(int? percent, long? amount)
    {
        var result = Coupon.Create("X", "X", CouponKind.Campaign, percent, amount, CouponDuration.Once, null, true, null, null);

        Assert.Equal("coupon.discount_required", result.Error.Code);
    }

    [Fact]
    public void Lifetime_coupon_is_not_redeemable_by_code()
    {
        Assert.Equal("coupon.not_redeemable", Lifetime().EnsureRedeemable(Now).Error.Code);
    }

    [Fact]
    public void Campaign_outside_its_window_is_not_redeemable()
    {
        var coupon = Coupon.Create("BF", "BF", CouponKind.Campaign, 30m, null, CouponDuration.Once, null, true,
            Now.AddDays(-10), Now.AddDays(-1)).Value;
        coupon.LinkStripeCoupon("co_bf");

        Assert.Equal("coupon.expired", coupon.EnsureRedeemable(Now).Error.Code);
    }

    // ── Stacking ──

    [Fact]
    public void Non_stackable_campaign_is_refused_over_a_lifetime_discount()
    {
        var subscription = Provisioned();
        subscription.GrantDiscount(Lifetime(), Now);

        var result = subscription.GrantDiscount(Campaign("BF", stackable: false), Now);

        Assert.Equal("coupon.not_stackable", result.Error.Code);
        Assert.Equal(["co_PIONEER"], subscription.CouponIdsInForce);
    }

    [Fact]
    public void Stackable_campaign_adds_to_the_lifetime_discount()
    {
        var subscription = Provisioned();
        subscription.GrantDiscount(Lifetime(), Now);

        var result = subscription.GrantDiscount(Campaign("BF", stackable: true), Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(["co_PIONEER", "co_BF"], subscription.CouponIdsInForce);
    }

    [Fact]
    public void One_campaign_at_a_time()
    {
        var subscription = Provisioned();
        subscription.GrantDiscount(Campaign("BF", stackable: true), Now);

        Assert.Equal("coupon.campaign_already_applied",
            subscription.GrantDiscount(Campaign("XMAS", stackable: true), Now).Error.Code);
    }

    [Fact]
    public void Ended_campaign_frees_the_place_for_another()
    {
        var subscription = Provisioned();
        subscription.GrantDiscount(Campaign("BF", stackable: true), Now);
        subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), ["si_base"], ["co_BF"]));
        subscription.Apply(Snapshot(subscription, Now.AddMonths(3), ["si_base"], []));

        Assert.True(subscription.GrantDiscount(Campaign("XMAS", stackable: true), Now.AddMonths(3)).IsSuccess);
    }

    // ── Add-ons: enabled only on provider confirmation ──

    [Fact]
    public void Addon_is_active_only_once_the_provider_reports_its_item()
    {
        var subscription = Provisioned();
        var addon = subscription.RequestAddon(Addon(), Now).Value;
        subscription.AttachAddonItem(addon.Id, "si_wa");

        Assert.False(subscription.HasUsableAddon("WHATSAPP"));

        var changes = subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), ["si_base", "si_wa"], []));

        Assert.True(subscription.HasUsableAddon("WHATSAPP"));
        Assert.Contains(changes, c => c.Action == "addon.activated");
    }

    [Fact]
    public void Addon_stays_usable_until_the_provider_confirms_its_removal()
    {
        var subscription = Provisioned();
        var addon = subscription.RequestAddon(Addon(), Now).Value;
        subscription.AttachAddonItem(addon.Id, "si_wa");
        subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), ["si_base", "si_wa"], []));

        subscription.RequestAddonRemoval("WHATSAPP");
        Assert.True(subscription.HasUsableAddon("WHATSAPP"));

        subscription.Apply(Snapshot(subscription, Now.AddMinutes(2), ["si_base"], []));
        Assert.False(subscription.HasUsableAddon("WHATSAPP"));
    }

    [Fact]
    public void Addon_is_not_activated_on_a_subscription_that_is_not_live()
    {
        var subscription = Provisioned();
        var addon = subscription.RequestAddon(Addon(), Now).Value;
        subscription.AttachAddonItem(addon.Id, "si_wa");

        subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), ["si_base", "si_wa"], [], SubscriptionStatus.PastDue));

        Assert.False(subscription.HasUsableAddon("WHATSAPP"));
    }

    [Fact]
    public void Requesting_an_unconfirmed_addon_again_retries_the_same_request()
    {
        var subscription = Provisioned();
        var addon = Addon();
        var first = subscription.RequestAddon(addon, Now).Value;

        var again = subscription.RequestAddon(addon, Now.AddMinutes(1));

        Assert.Same(first, again.Value);
    }

    // ── Provider state ──

    [Fact]
    public void Older_snapshot_arriving_late_is_ignored()
    {
        var subscription = Provisioned();
        subscription.Apply(Snapshot(subscription, Now.AddMinutes(10), ["si_base"], [], SubscriptionStatus.Active));

        subscription.Apply(Snapshot(subscription, Now.AddMinutes(5), ["si_base"], [], SubscriptionStatus.PastDue));

        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
    }

    [Fact]
    public void Snapshot_of_another_subscription_changes_nothing()
    {
        var subscription = Provisioned();

        var changes = subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), [], [],
            SubscriptionStatus.Canceled, subscriptionId: "sub_other"));

        Assert.Empty(changes);
        Assert.Equal(SubscriptionStatus.Trialing, subscription.Status);
    }

    [Fact]
    public void Failed_then_paid_invoice_moves_past_due_and_back()
    {
        var subscription = Provisioned();
        subscription.Apply(Snapshot(subscription, Now.AddMinutes(1), ["si_base"], [], SubscriptionStatus.Active));

        subscription.RecordPaymentFailed(Now.AddMinutes(2), 14_990);
        Assert.Equal(SubscriptionStatus.PastDue, subscription.Status);

        subscription.RecordPaymentSucceeded(Now.AddMinutes(3), 14_990);
        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
    }

    [Fact]
    public void Provisioning_refuses_a_subscription_of_another_customer()
    {
        var subscription = TenantSubscription.Enroll(Tenant, Plan(), "admin@store.test").Value;
        subscription.LinkCustomer("cus_1");

        var snapshot = new ProviderSubscriptionSnapshot("sub_1", "cus_other", SubscriptionStatus.Trialing,
            null, null, false, [], [], Tenant, Now);

        Assert.Equal("subscription.customer_mismatch", subscription.CompleteProvisioning(snapshot).Error.Code);
    }
}
