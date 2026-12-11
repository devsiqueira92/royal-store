using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Billing;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Application.Billing.Subscriptions.Commands;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Tenants;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Billing;

/// <summary>Founder slots and the backfill of stores that predate billing (SQLite, real repositories).</summary>
public sealed class FounderBillingTests : IDisposable
{
    private readonly RoyalStoreDatabase _db = new();
    private readonly FakeBillingGateway _gateway = new();

    public void Dispose() => _db.Dispose();

    private sealed record Store(Guid TenantId) : ITenantContext;

    private sealed class Contact : ITenantBillingContactReader
    {
        public Task<string?> GetBillingEmailAsync(Guid tenantId, CancellationToken ct = default) =>
            Task.FromResult<string?>("owner@store.test");
    }

    private sealed class NoAudit : IBillingAuditLog
    {
        public void Record(Guid tenantId, string action, string detail, string? source = null) { }
    }

    private static Coupon Founder()
    {
        var coupon = Coupon.Create("FOUNDER", "Founder", CouponKind.Lifetime, 40m, null, CouponDuration.Forever, null,
            false, null, null).Value;
        coupon.LinkStripeCoupon("co_founder");
        return coupon;
    }

    /// <summary>Catalog (basic plan R$ 129,90 + founder coupon) and one existing store, created now.</summary>
    private async Task<(Guid Tenant, SubscriptionPlan Plan)> SeedAsync()
    {
        var plan = SubscriptionPlan.Create("BASIC", "Básico", "price_basic", 12_990, 14, isDefault: true).Value;
        var tenant = Tenant.Create("Loja Antiga", "11222333000181", DocumentType.CNPJ).Value;

        await using var platform = _db.Context(Guid.Empty);
        platform.SubscriptionPlans.Add(plan);
        platform.Coupons.Add(Founder());
        platform.Tenants.Add(tenant);
        await platform.SaveChangesAsync();
        return (tenant.Id, plan);
    }

    private async Task EnsureAsync(Guid tenant, int founderSlots = 20)
    {
        await using var context = _db.Context(tenant);
        var options = Options.Create(new BillingOptions { FounderSlots = founderSlots });
        var subscriptions = new TenantSubscriptionRepository(context);
        var enrollment = new TenantBillingEnrollment(new BillingCatalogRepository(context), subscriptions,
            options, NullLogger<TenantBillingEnrollment>.Instance);

        var handler = new EnsureTenantBillingCommandHandler(subscriptions, new TenantRepository(context), new Contact(),
            enrollment, _gateway, new NoAudit(), context, new Store(tenant), TimeProvider.System);

        var result = await handler.Handle(new EnsureTenantBillingCommand(), CancellationToken.None);
        Assert.True(result.IsSuccess, result.IsSuccess ? null : result.Error.Code);
    }

    private async Task<TenantSubscription?> SubscriptionOfAsync(Guid tenant)
    {
        await using var context = _db.Context(tenant);
        return await new TenantSubscriptionRepository(context).GetCurrentAsync();
    }

    /// <summary>Another store, enrolled with the founder discount: it takes a slot.</summary>
    private async Task SeedFounderStoreAsync(SubscriptionPlan plan)
    {
        var other = Tenant.Create("Outra Loja", "11444777000161", DocumentType.CNPJ).Value;
        await using (var platform = _db.Context(Guid.Empty))
        {
            platform.Tenants.Add(other);
            await platform.SaveChangesAsync();
        }

        await using var context = _db.Context(other.Id);
        var founder = await context.Coupons.SingleAsync();
        var subscription = TenantSubscription.Enroll(other.Id, plan, "other@store.test").Value;
        subscription.GrantDiscount(founder, DateTimeOffset.UtcNow);
        context.TenantSubscriptions.Add(subscription);
        context.Entry(plan).State = EntityState.Unchanged;
        await context.SaveChangesAsync();
    }

    [Theory]
    [InlineData(null, true)]   // no activation date: provision right away
    [InlineData(1, false)]     // billing starts tomorrow: nothing is provisioned yet
    [InlineData(-1, true)]     // started yesterday
    public void Billing_is_active_only_from_the_activation_date(int? activationInDays, bool active)
    {
        var now = DateTimeOffset.UtcNow;
        var options = new BillingOptions
        {
            ActivationDate = activationInDays is null ? null : now.AddDays(activationInDays.Value),
        };
        Assert.Equal(active, options.IsBillingActive(now));
    }

    [Fact]
    public void A_null_date_in_the_settings_clears_the_one_from_the_base_file()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Billing:ActivationDate"] = "2027-01-25T00:00:00-03:00",
            })
            .AddJsonStream(new MemoryStream("""{ "Billing": { "ActivationDate": null } }"""u8.ToArray()))
            .Build();

        var options = configuration.GetSection(BillingOptions.Section).Get<BillingOptions>()!;

        Assert.Null(options.ActivationDate);
    }

    [Fact]
    public async Task Existing_store_is_enrolled_as_founder_while_slots_remain()
    {
        var (tenant, plan) = await SeedAsync();
        await SeedFounderStoreAsync(plan);

        await EnsureAsync(tenant, founderSlots: 2);

        var subscription = await SubscriptionOfAsync(tenant);
        Assert.NotNull(subscription);
        Assert.Equal("BASIC", subscription.PlanCode);
        Assert.Equal(SubscriptionStatus.PendingProvisioning, subscription.Status);
        Assert.Equal("owner@store.test", subscription.BillingEmail);
        var discount = Assert.Single(subscription.Discounts);
        Assert.Equal(("FOUNDER", CouponKind.Lifetime), (discount.CouponCode, discount.Kind));
        Assert.Equal(["co_founder"], subscription.CouponIdsInForce);
    }

    [Fact]
    public async Task Store_enrolled_once_the_slots_are_taken_pays_the_basic_plan()
    {
        var (tenant, plan) = await SeedAsync();
        await SeedFounderStoreAsync(plan);

        await EnsureAsync(tenant, founderSlots: 1);

        var subscription = await SubscriptionOfAsync(tenant);
        Assert.NotNull(subscription);
        Assert.Empty(subscription.Discounts);
    }

    [Fact]
    public async Task Running_again_changes_nothing()
    {
        var (tenant, _) = await SeedAsync();

        await EnsureAsync(tenant);
        await EnsureAsync(tenant);

        await using var context = _db.Context(tenant);
        Assert.Equal(1, await context.TenantSubscriptions.CountAsync());
        Assert.Equal(1, await context.Set<TenantDiscount>().CountAsync());
    }

    [Fact]
    public async Task Provisioned_store_without_the_discount_gets_it_at_the_provider()
    {
        var (tenant, plan) = await SeedAsync();
        await using (var context = _db.Context(tenant))
        {
            var subscription = TenantSubscription.Enroll(tenant, plan, "owner@store.test").Value;
            subscription.LinkCustomer("cus_1");
            subscription.CompleteProvisioning(new ProviderSubscriptionSnapshot("sub_1", "cus_1",
                SubscriptionStatus.Trialing, DateTimeOffset.UtcNow.AddDays(14), DateTimeOffset.UtcNow.AddDays(14),
                false, ["si_base"], [], tenant, DateTimeOffset.UtcNow));
            context.TenantSubscriptions.Add(subscription);
            context.Entry(plan).State = EntityState.Unchanged;
            await context.SaveChangesAsync();
        }

        await EnsureAsync(tenant);

        var (applied, coupons) = Assert.Single(_gateway.Applied);
        Assert.Equal("sub_1", applied);
        Assert.Equal(["co_founder"], coupons);
        var saved = await SubscriptionOfAsync(tenant);
        Assert.Equal("FOUNDER", Assert.Single(saved!.Discounts).CouponCode);
    }

    [Fact]
    public async Task Founder_who_canceled_never_gets_the_discount_again()
    {
        var (tenant, plan) = await SeedAsync();
        await using (var context = _db.Context(tenant))
        {
            var founder = await context.Coupons.SingleAsync();
            var subscription = TenantSubscription.Enroll(tenant, plan, "owner@store.test").Value;
            subscription.GrantDiscount(founder, DateTimeOffset.UtcNow);
            subscription.LinkCustomer("cus_1");
            var now = DateTimeOffset.UtcNow;
            subscription.CompleteProvisioning(new ProviderSubscriptionSnapshot("sub_1", "cus_1",
                SubscriptionStatus.Active, null, now.AddDays(30), false, ["si_base"], ["co_founder"], tenant, now));
            subscription.Apply(new ProviderSubscriptionSnapshot("sub_1", "cus_1",
                SubscriptionStatus.Canceled, null, now.AddDays(30), false, [], [], tenant, now.AddMinutes(1)));
            context.TenantSubscriptions.Add(subscription);
            context.Entry(plan).State = EntityState.Unchanged;
            await context.SaveChangesAsync();
        }

        await EnsureAsync(tenant);

        Assert.Empty(_gateway.Applied);
        var discount = Assert.Single((await SubscriptionOfAsync(tenant))!.Discounts);
        Assert.Equal(DiscountStatus.Ended, discount.Status);
    }

    [Fact]
    public void Founder_pays_60_percent_of_the_basic_plan()
    {
        var plan = SubscriptionPlan.Create("BASIC", "Básico", "price_basic", 12_990, 14, isDefault: true).Value;
        var founder = Founder();
        var subscription = TenantSubscription.Enroll(Guid.NewGuid(), plan, "owner@store.test").Value;
        subscription.GrantDiscount(founder, DateTimeOffset.UtcNow);

        var response = SubscriptionResponse.From(subscription, plan, new Dictionary<Guid, Coupon> { [founder.Id] = founder });

        Assert.True(response.IsFounder);
        Assert.Equal(12_990, response.MonthlyAmountInCents);
        Assert.Equal(7_794, response.DiscountedMonthlyAmountInCents);
        Assert.Equal(40m, Assert.Single(response.Discounts).PercentOff);
    }

    [Fact]
    public void Founder_discount_leaves_add_ons_at_full_price()
    {
        var plan = SubscriptionPlan.Create("BASIC", "Básico", "price_basic", 12_990, 14, isDefault: true).Value;
        var addon = IntegrationAddon.Create("LOYALTY", "Fidelidade", "Pontos", "price_loyalty", 3_000).Value;
        var founder = Founder();
        var subscription = TenantSubscription.Enroll(Guid.NewGuid(), plan, "owner@store.test").Value;
        subscription.GrantDiscount(founder, DateTimeOffset.UtcNow);
        subscription.LinkCustomer("cus_1");
        var now = DateTimeOffset.UtcNow;
        subscription.CompleteProvisioning(new ProviderSubscriptionSnapshot("sub_1", "cus_1",
            SubscriptionStatus.Active, null, now.AddDays(30), false, ["si_base"], ["co_founder"], null, now));
        var item = subscription.RequestAddon(addon, now).Value;
        subscription.AttachAddonItem(item.Id, "si_loyalty");
        subscription.Apply(new ProviderSubscriptionSnapshot("sub_1", "cus_1",
            SubscriptionStatus.Active, null, now.AddDays(30), false, ["si_base", "si_loyalty"], ["co_founder"], null,
            now.AddMinutes(1)));

        var response = SubscriptionResponse.From(subscription, plan, new Dictionary<Guid, Coupon> { [founder.Id] = founder });

        Assert.Equal(15_990, response.MonthlyAmountInCents);
        Assert.Equal(7_794 + 3_000, response.DiscountedMonthlyAmountInCents);
    }
}
