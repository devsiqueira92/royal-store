using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Billing.Webhooks;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;
using RoyalStore.Infrastructure.Persistence;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Services;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Billing;

/// <summary>The webhook handler on the real model (SQLite): idempotency, tenant isolation, confirmation.</summary>
public sealed class BillingWebhookTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    private readonly RoyalStoreDatabase _db = new();
    private readonly Guid _storeA = Guid.NewGuid();
    private readonly Guid _storeB = Guid.NewGuid();
    private readonly RecordingAudit _audit = new();
    private readonly FakeBillingGateway _gateway = new();
    private readonly RecordingAccess _access = new();

    public void Dispose() => _db.Dispose();

    private sealed class RecordingAudit : IBillingAuditLog
    {
        public List<(Guid Tenant, string Action)> Entries { get; } = [];
        public void Record(Guid tenantId, string action, string detail, string? source = null) => Entries.Add((tenantId, action));
    }

    private sealed class RecordingAccess : ISubscriptionAccessService
    {
        public List<Guid> Invalidated { get; } = [];
        public Task<SubscriptionAccessInfo> GetCurrentAsync(CancellationToken ct = default) =>
            Task.FromResult(SubscriptionAccessInfo.Unrestricted);
        public void Invalidate(Guid tenantId) => Invalidated.Add(tenantId);
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Store A: trialing on sub_A with WHATSAPP requested as si_wa. Store B: trialing on sub_B.</summary>
    private async Task SeedAsync()
    {
        var plan = BillingDomainTests.Plan();
        var addon = BillingDomainTests.Addon();

        await using (var platform = _db.Context(Guid.Empty))
        {
            platform.SubscriptionPlans.Add(plan);
            platform.IntegrationAddons.Add(addon);
            await platform.SaveChangesAsync();
        }

        foreach (var (tenant, suffix) in new[] { (_storeA, "A"), (_storeB, "B") })
        {
            await using var context = _db.Context(tenant);
            var subscription = TenantSubscription.Enroll(tenant, plan, "admin@store.test").Value;
            subscription.LinkCustomer($"cus_{suffix}");
            subscription.CompleteProvisioning(new ProviderSubscriptionSnapshot($"sub_{suffix}", $"cus_{suffix}",
                SubscriptionStatus.Trialing, Now.AddDays(14), Now.AddDays(14), false, ["si_base"], [], tenant, Now));

            if (tenant == _storeA)
            {
                var item = subscription.RequestAddon(addon, Now).Value;
                subscription.AttachAddonItem(item.Id, "si_wa");
            }

            context.TenantSubscriptions.Add(subscription);
            context.Entry(plan).State = EntityState.Unchanged;
            context.Entry(addon).State = EntityState.Unchanged;
            await context.SaveChangesAsync();
        }
    }

    /// <summary>One webhook request: its own context, with the tenant only an ambient scope can give (as in production).</summary>
    private async Task<WebhookEventOutcome?> ProcessAsync(BillingWebhookEvent evt)
    {
        await using var context = _db.Context(new AmbientTenantContext(new HttpContextAccessor()));
        var handler = new ProcessBillingWebhookCommandHandler(
            new StripeWebhookEventRepository(context),
            new TenantSubscriptionRepository(context),
            new TenantScope(),
            _gateway,
            _audit,
            _access,
            context,
            new FixedTime(),
            NullLogger<ProcessBillingWebhookCommandHandler>.Instance);

        var result = await handler.Handle(new ProcessBillingWebhookCommand(evt), CancellationToken.None);
        Assert.True(result.IsSuccess, result.IsSuccess ? null : result.Error.Code);
        return result.Value;
    }

    private static BillingWebhookEvent Updated(string eventId, string subscription, string customer, Guid? claimedTenant,
        params string[] items) =>
        new(eventId, BillingWebhookEventTypes.SubscriptionUpdated, Now.AddMinutes(1),
            new ProviderSubscriptionSnapshot(subscription, customer, SubscriptionStatus.Trialing, Now.AddDays(14),
                Now.AddDays(14), false, items, [], claimedTenant, Now.AddMinutes(1)),
            null);

    private async Task<TenantSubscription> SubscriptionOfAsync(Guid tenant)
    {
        await using var context = _db.Context(tenant);
        return await new TenantSubscriptionRepository(context).GetCurrentAsync() ?? throw new InvalidOperationException();
    }

    private async Task<int> HandledEventsAsync()
    {
        await using var context = _db.Context(Guid.Empty);
        return await context.StripeWebhookEvents.CountAsync();
    }

    [Fact]
    public async Task Confirmed_item_activates_the_addon_once_even_when_redelivered()
    {
        await SeedAsync();
        var evt = Updated("evt_1", "sub_A", "cus_A", _storeA, "si_base", "si_wa");

        Assert.Equal(WebhookEventOutcome.Processed, await ProcessAsync(evt));
        Assert.Null(await ProcessAsync(evt));

        Assert.True((await SubscriptionOfAsync(_storeA)).HasUsableAddon("WHATSAPP"));
        Assert.Single(_audit.Entries, e => e.Action == "addon.activated");
        Assert.Equal(1, await HandledEventsAsync());
    }

    [Fact]
    public async Task Provider_changes_are_saved_to_the_history_once()
    {
        await SeedAsync();
        var evt = Updated("evt_h", "sub_A", "cus_A", _storeA, "si_base", "si_wa");

        await ProcessAsync(evt);
        await ProcessAsync(evt);

        await using var context = _db.Context(_storeA);
        var history = await context.TenantSubscriptionEvents
            .Where(e => e.Type == SubscriptionEventTypes.AddonActivated).ToListAsync();
        var entry = Assert.Single(history);
        Assert.Equal(_storeA, entry.TenantId);
        Assert.Equal(SubscriptionEventSource.Provider, entry.Source);
        Assert.Equal("WHATSAPP", entry.Detail);

        // Tenant filter: the other store sees none of it.
        await using var other = _db.Context(_storeB);
        Assert.False(await other.TenantSubscriptionEvents.AnyAsync(e => e.Type == SubscriptionEventTypes.AddonActivated));
    }

    [Fact]
    public async Task Event_claiming_another_store_is_rejected_and_changes_nothing()
    {
        await SeedAsync();

        var outcome = await ProcessAsync(Updated("evt_2", "sub_A", "cus_A", _storeB, "si_base", "si_wa"));

        Assert.Equal(WebhookEventOutcome.Rejected, outcome);
        Assert.False((await SubscriptionOfAsync(_storeA)).HasUsableAddon("WHATSAPP"));
    }

    [Fact]
    public async Task Subscription_and_customer_of_different_stores_match_no_store()
    {
        await SeedAsync();

        var outcome = await ProcessAsync(Updated("evt_3", "sub_A", "cus_B", null, "si_base", "si_wa"));

        Assert.Equal(WebhookEventOutcome.Ignored, outcome);
        Assert.False((await SubscriptionOfAsync(_storeA)).HasUsableAddon("WHATSAPP"));
    }

    [Fact]
    public async Task Unknown_customer_is_ignored()
    {
        await SeedAsync();

        Assert.Equal(WebhookEventOutcome.Ignored,
            await ProcessAsync(Updated("evt_4", "sub_X", "cus_X", null, "si_base")));
    }

    [Fact]
    public async Task Failed_payment_puts_only_its_store_past_due()
    {
        await SeedAsync();
        var evt = new BillingWebhookEvent("evt_5", BillingWebhookEventTypes.InvoicePaymentFailed, Now.AddMinutes(1), null,
            new ProviderInvoiceEvent("in_1", "cus_B", "sub_B", 14_990, _storeB));

        Assert.Equal(WebhookEventOutcome.Processed, await ProcessAsync(evt));

        var storeB = await SubscriptionOfAsync(_storeB);
        Assert.Equal(SubscriptionStatus.PastDue, storeB.Status);
        Assert.Equal(Now.AddMinutes(1), storeB.PastDueSince);
        Assert.Equal(SubscriptionStatus.Trialing, (await SubscriptionOfAsync(_storeA)).Status);

        // Its cached access is dropped once the change is committed.
        Assert.Equal([_storeB], _access.Invalidated);
    }

    private static ProviderSubscriptionSnapshot Fresh(string subscription, string customer, Guid tenant,
        SubscriptionStatus status, DateTimeOffset readAt, params string[] items) =>
        new(subscription, customer, status, Now.AddDays(14), Now.AddDays(14), false, items, [], tenant, readAt);

    [Fact]
    public async Task Stale_payload_is_replaced_by_the_providers_current_subscription()
    {
        await SeedAsync();
        // The payload still says trialing with the add-on; Stripe now reports it active without it.
        _gateway.Current["sub_A"] = Fresh("sub_A", "cus_A", _storeA, SubscriptionStatus.Active, Now.AddMinutes(5), "si_base");

        await ProcessAsync(Updated("evt_6", "sub_A", "cus_A", _storeA, "si_base", "si_wa"));

        var subscription = await SubscriptionOfAsync(_storeA);
        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
        Assert.False(subscription.HasUsableAddon("WHATSAPP"));
    }

    [Fact]
    public async Task Invoice_event_takes_the_status_from_the_subscription()
    {
        await SeedAsync();
        // A late payment_failed for an invoice already paid: the subscription is active, so it stays active.
        _gateway.Current["sub_B"] = Fresh("sub_B", "cus_B", _storeB, SubscriptionStatus.Active, Now.AddMinutes(5), "si_base");
        var evt = new BillingWebhookEvent("evt_7", BillingWebhookEventTypes.InvoicePaymentFailed, Now.AddMinutes(1), null,
            new ProviderInvoiceEvent("in_1", "cus_B", "sub_B", 14_990, _storeB));

        Assert.Equal(WebhookEventOutcome.Processed, await ProcessAsync(evt));

        Assert.Equal(SubscriptionStatus.Active, (await SubscriptionOfAsync(_storeB)).Status);
    }

    [Fact]
    public async Task Provider_unreachable_fails_the_event_so_stripe_retries()
    {
        await SeedAsync();
        _gateway.FailReads = Error.Unexpected("billing.provider_unavailable", "down");

        await using var context = _db.Context(new AmbientTenantContext(new HttpContextAccessor()));
        var handler = new ProcessBillingWebhookCommandHandler(new StripeWebhookEventRepository(context),
            new TenantSubscriptionRepository(context), new TenantScope(), _gateway, _audit, _access, context, new FixedTime(),
            NullLogger<ProcessBillingWebhookCommandHandler>.Instance);

        var result = await handler.Handle(
            new ProcessBillingWebhookCommand(Updated("evt_8", "sub_A", "cus_A", _storeA, "si_base")), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(0, await HandledEventsAsync());
    }

    [Fact]
    public async Task Saved_payment_method_becomes_the_default_once()
    {
        await SeedAsync();
        var evt = new BillingWebhookEvent("evt_9", BillingWebhookEventTypes.CheckoutSessionCompleted, Now.AddMinutes(1),
            null, null, Checkout: new ProviderCheckoutEvent("cs_1", "setup", "cus_A", "seti_1", _storeA));

        Assert.Equal(WebhookEventOutcome.Processed, await ProcessAsync(evt));
        Assert.Null(await ProcessAsync(evt));

        Assert.Equal([("cus_A", "sub_A", "seti_1")], _gateway.PaymentMethodsUsed);
        Assert.Single(_audit.Entries, e => e.Action == "payment_method.saved");
    }

    [Fact]
    public async Task Payment_checkout_is_not_a_saved_payment_method()
    {
        await SeedAsync();
        var evt = new BillingWebhookEvent("evt_10", BillingWebhookEventTypes.CheckoutSessionCompleted, Now.AddMinutes(1),
            null, null, Checkout: new ProviderCheckoutEvent("cs_2", "payment", "cus_A", null, _storeA));

        Assert.Equal(WebhookEventOutcome.Ignored, await ProcessAsync(evt));
        Assert.Empty(_gateway.PaymentMethodsUsed);
    }

    [Fact]
    public async Task Refund_is_recorded_for_its_store()
    {
        await SeedAsync();
        var evt = new BillingWebhookEvent("evt_11", BillingWebhookEventTypes.ChargeRefunded, Now.AddMinutes(1),
            null, null, Refund: new ProviderRefundEvent("ch_1", "cus_B", 7_794));

        Assert.Equal(WebhookEventOutcome.Processed, await ProcessAsync(evt));

        Assert.Contains(_audit.Entries, e => e.Tenant == _storeB && e.Action == BillingWebhookEventTypes.ChargeRefunded);
    }
}
