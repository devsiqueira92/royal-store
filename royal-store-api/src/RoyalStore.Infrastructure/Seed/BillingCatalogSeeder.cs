using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Billing.Catalog.Commands;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Billing;

namespace RoyalStore.Infrastructure.Seed;

/// <summary>
/// Creates the basic plan (R$ 129,90/month, the default) and the founder coupon (40% off, forever) when missing, by
/// code, through the same commands as the SuperAdmin endpoints. Existing rows are never changed. With Stripe the
/// coupon is created there too; the plan needs <c>Billing:Catalog:BasicPlan:StripePriceId</c> (a price made in the
/// Stripe dashboard) and is skipped, logged, without it.
/// </summary>
public static class BillingCatalogSeeder
{
    private const string MockPriceId = "price_mock_basic";

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<BillingCatalogOptions>>();

        try
        {
            var options = services.GetRequiredService<IOptions<BillingOptions>>().Value;
            var catalog = services.GetRequiredService<IBillingCatalogRepository>();
            var mediator = services.GetRequiredService<IMediator>();

            await SeedBasicPlanAsync(options, catalog, mediator, logger);
            await SeedFounderCouponAsync(options, catalog, mediator, logger);
        }
        catch (Exception ex)
        {
            // Never block startup: registration works without a catalog, and the next start tries again.
            logger.LogError(ex, "Failed to seed the billing catalog.");
        }
    }

    private static async Task SeedBasicPlanAsync(BillingOptions options, IBillingCatalogRepository catalog,
        IMediator mediator, ILogger logger)
    {
        var plan = options.Catalog.BasicPlan;
        if (await catalog.PlanCodeExistsAsync(plan.Code.Trim().ToUpperInvariant()))
            return;

        var priceId = plan.StripePriceId;
        if (string.IsNullOrWhiteSpace(priceId))
        {
            if (string.Equals(options.Provider, "Stripe", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning(
                    "Billing catalog: plan {PlanCode} not created, Billing:Catalog:BasicPlan:StripePriceId is empty.",
                    plan.Code);
                return;
            }
            priceId = MockPriceId;
        }

        var isDefault = await catalog.GetDefaultPlanAsync() is null;
        var result = await mediator.Send(new CreateSubscriptionPlanCommand(
            plan.Code, plan.Name, priceId, plan.AmountInCents, plan.TrialDays, isDefault));

        if (result.IsSuccess)
            logger.LogInformation("Billing catalog: plan {PlanCode} created (default={IsDefault}).", plan.Code, isDefault);
        else
            logger.LogWarning("Billing catalog: plan {PlanCode} not created: {Error}.", plan.Code, result.Error.Code);
    }

    private static async Task SeedFounderCouponAsync(BillingOptions options, IBillingCatalogRepository catalog,
        IMediator mediator, ILogger logger)
    {
        var code = options.FounderCouponCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || await catalog.GetCouponByCodeAsync(code) is not null)
            return;

        var coupon = options.Catalog.FounderCoupon;
        var result = await mediator.Send(new CreateCouponCommand(
            code, coupon.Name, CouponKind.Lifetime, coupon.PercentOff, null, CouponDuration.Forever, null,
            IsStackable: false, ValidFrom: null, ValidUntil: null));

        if (result.IsSuccess)
            logger.LogInformation("Billing catalog: founder coupon {CouponCode} created ({PercentOff}% forever).",
                code, coupon.PercentOff);
        else
            logger.LogWarning("Billing catalog: founder coupon {CouponCode} not created: {Error}.", code, result.Error.Code);
    }
}
