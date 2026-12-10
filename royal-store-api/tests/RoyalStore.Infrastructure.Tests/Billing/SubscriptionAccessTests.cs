using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Billing;
using RoyalStore.Infrastructure.Billing;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Billing;

/// <summary>A store behind on payment keeps full use for the grace period, then becomes read-only until it pays.</summary>
public sealed class SubscriptionAccessTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2027, 2, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Grace = TimeSpan.FromDays(7);

    private readonly RoyalStoreDatabase _db = new();
    private readonly Guid _tenant = Guid.NewGuid();

    public void Dispose() => _db.Dispose();

    private sealed record Store(Guid TenantId) : ITenantContext;

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    // ── Rules ──

    [Theory]
    [InlineData(SubscriptionStatus.PendingProvisioning, SubscriptionAccess.Full)]
    [InlineData(SubscriptionStatus.Trialing, SubscriptionAccess.Full)]
    [InlineData(SubscriptionStatus.Active, SubscriptionAccess.Full)]
    [InlineData(SubscriptionStatus.Canceled, SubscriptionAccess.ReadOnly)]
    [InlineData(SubscriptionStatus.Incomplete, SubscriptionAccess.ReadOnly)]
    [InlineData(SubscriptionStatus.Paused, SubscriptionAccess.ReadOnly)]
    public void Access_follows_the_status(SubscriptionStatus status, SubscriptionAccess expected) =>
        Assert.Equal(expected, TenantSubscription.AccessFor(status, null, Now, Grace));

    [Theory]
    [InlineData(SubscriptionStatus.PastDue, 0, SubscriptionAccess.Warning)]
    [InlineData(SubscriptionStatus.PastDue, 6, SubscriptionAccess.Warning)]
    [InlineData(SubscriptionStatus.PastDue, 7, SubscriptionAccess.ReadOnly)]
    [InlineData(SubscriptionStatus.Unpaid, 3, SubscriptionAccess.Warning)]
    [InlineData(SubscriptionStatus.Unpaid, 20, SubscriptionAccess.ReadOnly)]
    public void Overdue_store_is_warned_during_the_grace_period_then_read_only(
        SubscriptionStatus status, int daysBehind, SubscriptionAccess expected) =>
        Assert.Equal(expected, TenantSubscription.AccessFor(status, Now.AddDays(-daysBehind), Now, Grace));

    [Fact]
    public void Grace_period_counts_from_the_first_failure_and_ends_with_payment()
    {
        var subscription = BillingDomainTests.Provisioned();
        var failedAt = Now.AddDays(-10);

        subscription.RecordPaymentFailed(failedAt, 12_990);
        Assert.Equal(failedAt, subscription.PastDueSince);

        // Later retries and the move to unpaid keep the original date.
        subscription.RecordPaymentFailed(failedAt.AddDays(3), 12_990);
        subscription.Apply(BillingDomainTests.Snapshot(subscription, failedAt.AddDays(4), ["si_base"], [],
            SubscriptionStatus.Unpaid));
        Assert.Equal(failedAt, subscription.PastDueSince);
        Assert.Equal(SubscriptionAccess.ReadOnly, subscription.AccessAt(Now, Grace));

        subscription.RecordPaymentSucceeded(Now, 12_990);
        Assert.Null(subscription.PastDueSince);
        Assert.Equal(SubscriptionAccess.Full, subscription.AccessAt(Now, Grace));
    }

    // ── Service ──

    private async Task SeedOverdueAsync(DateTimeOffset failedAt)
    {
        var plan = BillingDomainTests.Plan();
        await using (var platform = _db.Context(Guid.Empty))
        {
            platform.SubscriptionPlans.Add(plan);
            await platform.SaveChangesAsync();
        }

        await using var context = _db.Context(_tenant);
        var subscription = TenantSubscription.Enroll(_tenant, plan, "admin@store.test").Value;
        subscription.LinkCustomer("cus_1");
        subscription.CompleteProvisioning(BillingDomainTests.Snapshot(subscription, failedAt.AddDays(-30), ["si_base"], [],
            SubscriptionStatus.Active, "sub_1"));
        subscription.RecordPaymentFailed(failedAt, 12_990);
        context.TenantSubscriptions.Add(subscription);
        context.Entry(plan).State = Microsoft.EntityFrameworkCore.EntityState.Unchanged;
        await context.SaveChangesAsync();
    }

    private async Task<SubscriptionAccessInfo> AccessAsync(IMemoryCache cache, TimeProvider time,
        DateTimeOffset? activationDate = null)
    {
        await using var context = _db.Context(_tenant);
        var service = new SubscriptionAccessService(new Store(_tenant), new TenantSubscriptionRepository(context), cache,
            Options.Create(new BillingOptions { ActivationDate = activationDate }), time);
        return await service.GetCurrentAsync();
    }

    [Fact]
    public async Task Store_past_its_grace_period_is_read_only_with_the_dates_to_show()
    {
        var failedAt = Now.AddDays(-8);
        await SeedOverdueAsync(failedAt);

        var info = await AccessAsync(new MemoryCache(new MemoryCacheOptions()), new FixedTime(Now));

        Assert.Equal(SubscriptionAccess.ReadOnly, info.Access);
        Assert.Equal(SubscriptionStatus.PastDue, info.Status);
        Assert.Equal(failedAt, info.PastDueSince);
        Assert.Equal(failedAt.AddDays(7), info.ReadOnlyFrom);
    }

    [Fact]
    public async Task Nobody_is_restricted_before_billing_starts()
    {
        await SeedOverdueAsync(Now.AddDays(-30));

        var info = await AccessAsync(new MemoryCache(new MemoryCacheOptions()), new FixedTime(Now), Now.AddDays(1));

        Assert.Equal(SubscriptionAccess.Full, info.Access);
    }

    [Fact]
    public async Task Store_without_a_subscription_is_never_locked_out()
    {
        var info = await AccessAsync(new MemoryCache(new MemoryCacheOptions()), new FixedTime(Now));

        Assert.Equal(SubscriptionAccess.Full, info.Access);
    }

    [Fact]
    public async Task Grace_period_ends_even_while_the_status_is_cached()
    {
        await SeedOverdueAsync(Now.AddDays(-6));
        var cache = new MemoryCache(new MemoryCacheOptions());
        var time = new FixedTime(Now);

        Assert.Equal(SubscriptionAccess.Warning, (await AccessAsync(cache, time)).Access);

        time.Now = Now.AddDays(2);
        Assert.Equal(SubscriptionAccess.ReadOnly, (await AccessAsync(cache, time)).Access);
    }

    [Fact]
    public async Task Invalidation_reads_the_new_status()
    {
        await SeedOverdueAsync(Now.AddDays(-10));
        var cache = new MemoryCache(new MemoryCacheOptions());
        var time = new FixedTime(Now);
        Assert.Equal(SubscriptionAccess.ReadOnly, (await AccessAsync(cache, time)).Access);

        await using (var context = _db.Context(_tenant))
        {
            var subscription = (await new TenantSubscriptionRepository(context).GetCurrentAsync())!;
            subscription.RecordPaymentSucceeded(Now, 12_990);
            await context.SaveChangesAsync();
        }

        Assert.Equal(SubscriptionAccess.ReadOnly, (await AccessAsync(cache, time)).Access);

        await using (var context = _db.Context(_tenant))
            new SubscriptionAccessService(new Store(_tenant), new TenantSubscriptionRepository(context), cache,
                Options.Create(new BillingOptions()), time).Invalidate(_tenant);

        Assert.Equal(SubscriptionAccess.Full, (await AccessAsync(cache, time)).Access);
    }
}
