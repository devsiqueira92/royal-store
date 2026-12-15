using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Options;
using RoyalStore.Infrastructure.Billing.Stripe;
using RoyalStore.Infrastructure.Persistence.Repositories;
using StripeSdk = Stripe;

namespace RoyalStore.Infrastructure.Billing;

/// <summary>
/// Subscription billing. <c>Billing:Provider</c> = <c>Stripe</c> bills for real (section <c>Billing:Stripe</c>,
/// both secrets required at startup); anything else, the in-memory mock.
/// </summary>
public sealed class BillingInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BillingOptions>().BindConfiguration(BillingOptions.Section);
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<IBillingCatalogRepository, BillingCatalogRepository>();
        services.AddScoped<ITenantSubscriptionRepository, TenantSubscriptionRepository>();
        services.AddScoped<IStripeWebhookEventRepository, StripeWebhookEventRepository>();
        services.AddScoped<IBillingAuditLog, BillingAuditLog>();
        services.AddScoped<ITenantBillingContactReader, TenantBillingContactReader>();
        services.AddMemoryCache();
        services.AddScoped<ISubscriptionAccessService, SubscriptionAccessService>();
        services.AddScoped<ITenantAddonAccess, TenantAddonAccess>();

        if (string.Equals(configuration[$"{BillingOptions.Section}:Provider"], "Stripe", StringComparison.OrdinalIgnoreCase))
        {
            services.AddOptions<StripeBillingOptions>()
                .BindConfiguration(StripeBillingOptions.Section)
                .Validate(o => !string.IsNullOrWhiteSpace(o.SecretKey), "Billing:Stripe:SecretKey is required.")
                .Validate(o => o.WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal),
                    "Billing:Stripe:WebhookSecret is required.")
                .Validate(o => o.PublishableKey.StartsWith("pk_", StringComparison.Ordinal),
                    "Billing:Stripe:PublishableKey is required.")
                .ValidateOnStart();

            services.AddSingleton(sp => new StripeSdk.StripeClient(
                sp.GetRequiredService<IOptions<StripeBillingOptions>>().Value.SecretKey));
            services.AddScoped<IBillingGateway, StripeBillingService>();
            services.AddScoped<IInvoiceProvider, StripeInvoiceProvider>();
        }
        else
        {
            services.AddScoped<IBillingGateway, MockBillingGateway>();
            services.AddScoped<IInvoiceProvider, StripeInvoiceProviderMock>();
        }

        services.AddHostedService<BillingProvisioningWorker>();
    }
}
