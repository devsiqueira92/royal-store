using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Billing;

namespace RoyalStore.Infrastructure.Seed;

/// <summary>
/// Records the basic plan (R$ 129,90/month, the default), the founder coupon (40% off, forever) and the fiscal issuing
/// add-on (R$ 39,90/month) locally when missing, by code. Nothing is created or changed at Stripe: all are made in the
/// Stripe dashboard and only linked here by id (<c>Billing:Catalog:BasicPlan:StripePriceId</c>,
/// <c>Billing:Catalog:FounderCoupon:StripeCouponId</c>, <c>Billing:Catalog:FiscalAddon:StripePriceId</c>).
/// With Stripe and an empty id the row is skipped, logged; with the mock a fake id is used. Existing rows never change.
/// </summary>
public static class BillingCatalogSeeder
{
    private const string MockPriceId = "price_mock_basic";
    private const string MockCouponId = "coupon_mock_founder";
    private const string MockFiscalAddonPriceId = "price_mock_fiscal_nfe";

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<BillingCatalogOptions>>();

        try
        {
            var options = services.GetRequiredService<IOptions<BillingOptions>>().Value;
            var catalog = services.GetRequiredService<IBillingCatalogRepository>();
            var unitOfWork = services.GetRequiredService<IUnitOfWork>();

            await SeedBasicPlanAsync(options, catalog, logger);
            await SeedFounderCouponAsync(options, catalog, logger);
            await SeedFiscalAddonAsync(options, catalog, logger);
            await unitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Never block startup: registration works without a catalog, and the next start tries again.
            logger.LogError(ex, "Failed to seed the billing catalog.");
        }
    }

    private static async Task SeedBasicPlanAsync(BillingOptions options, IBillingCatalogRepository catalog, ILogger logger)
    {
        var plan = options.Catalog.BasicPlan;
        if (await catalog.PlanCodeExistsAsync(plan.Code.Trim().ToUpperInvariant()))
            return;

        var priceId = ProviderId(options, plan.StripePriceId, MockPriceId);
        if (priceId is null)
        {
            logger.LogWarning(
                "Billing catalog: plan {PlanCode} not created, Billing:Catalog:BasicPlan:StripePriceId is empty.", plan.Code);
            return;
        }

        var isDefault = await catalog.GetDefaultPlanAsync() is null;
        var created = SubscriptionPlan.Create(plan.Code, plan.Name, priceId, plan.AmountInCents, plan.TrialDays, isDefault);
        if (created.IsFailure)
        {
            logger.LogWarning("Billing catalog: plan {PlanCode} not created: {Error}.", plan.Code, created.Error.Code);
            return;
        }

        await catalog.AddPlanAsync(created.Value);
        logger.LogInformation("Billing catalog: plan {PlanCode} recorded (default={IsDefault}).", plan.Code, isDefault);
    }

    private static async Task SeedFounderCouponAsync(BillingOptions options, IBillingCatalogRepository catalog,
        ILogger logger)
    {
        var code = options.FounderCouponCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || await catalog.GetCouponByCodeAsync(code) is not null)
            return;

        var settings = options.Catalog.FounderCoupon;
        var couponId = ProviderId(options, settings.StripeCouponId, MockCouponId);
        if (couponId is null)
        {
            logger.LogWarning(
                "Billing catalog: founder coupon {CouponCode} not created, Billing:Catalog:FounderCoupon:StripeCouponId is empty.",
                code);
            return;
        }

        var created = Coupon.Create(code, settings.Name, CouponKind.Lifetime, settings.PercentOff, null,
            CouponDuration.Forever, null, isStackable: false, validFrom: null, validUntil: null);
        if (created.IsFailure)
        {
            logger.LogWarning("Billing catalog: founder coupon {CouponCode} not created: {Error}.", code, created.Error.Code);
            return;
        }

        var coupon = created.Value;
        coupon.LinkStripeCoupon(couponId);
        await catalog.AddCouponAsync(coupon);
        logger.LogInformation("Billing catalog: founder coupon {CouponCode} recorded ({PercentOff}% forever).",
            code, settings.PercentOff);
    }

    private static async Task SeedFiscalAddonAsync(BillingOptions options, IBillingCatalogRepository catalog,
        ILogger logger)
    {
        if (await catalog.AddonCodeExistsAsync(AddonCodes.FiscalIssuing))
            return;

        var settings = options.Catalog.FiscalAddon;
        var priceId = ProviderId(options, settings.StripePriceId, MockFiscalAddonPriceId);
        if (priceId is null)
        {
            logger.LogWarning(
                "Billing catalog: add-on {AddonCode} not created, Billing:Catalog:FiscalAddon:StripePriceId is empty.",
                AddonCodes.FiscalIssuing);
            return;
        }

        var created = IntegrationAddon.Create(AddonCodes.FiscalIssuing, settings.Name, settings.Description, priceId,
            settings.AmountInCents);
        if (created.IsFailure)
        {
            logger.LogWarning("Billing catalog: add-on {AddonCode} not created: {Error}.", AddonCodes.FiscalIssuing,
                created.Error.Code);
            return;
        }

        await catalog.AddAddonAsync(created.Value);
        logger.LogInformation("Billing catalog: add-on {AddonCode} recorded.", AddonCodes.FiscalIssuing);
    }

    /// <summary>The configured provider id; the mock id when not on Stripe; null when Stripe has none configured.</summary>
    private static string? ProviderId(BillingOptions options, string configured, string mockId)
    {
        if (!string.IsNullOrWhiteSpace(configured))
            return configured.Trim();
        return string.Equals(options.Provider, "Stripe", StringComparison.OrdinalIgnoreCase) ? null : mockId;
    }
}
