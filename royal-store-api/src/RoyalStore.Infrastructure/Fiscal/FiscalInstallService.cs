using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Common;
using RoyalStore.Infrastructure.Fiscal.Focus;

namespace RoyalStore.Infrastructure.Fiscal;

/// <summary><c>Features:Fiscal</c> off: nothing is queued and no fiscal worker runs. On, <c>Fiscal:Provider</c>:
/// <c>Focus</c> issues for real (section <c>Fiscal:Focus</c>); anything else, the mocks.</summary>
public sealed class FiscalInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<FeatureOptions>().BindConfiguration(FeatureOptions.Section);
        services.TryAddSingleton(TimeProvider.System);

        if (configuration.GetValue<bool>($"{FeatureOptions.Section}:{nameof(FeatureOptions.Fiscal)}"))
        {
            services.AddSingleton<IFiscalReceiptQueue, FiscalReceiptQueue>();
            services.AddHostedService<FiscalIntegrationWorker>();

            services.AddOptions<FiscalRetryOptions>()
                .BindConfiguration(FiscalRetryOptions.Section)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddHostedService<FiscalRetryWorker>();
        }
        else
        {
            services.AddSingleton<IFiscalReceiptQueue, DisabledFiscalReceiptQueue>();
        }

        if (string.Equals(configuration["Fiscal:Provider"], "Focus", StringComparison.OrdinalIgnoreCase))
        {
            services.AddOptions<FocusNfeOptions>()
                .BindConfiguration(FocusNfeOptions.Section)
                .Validate(o => !string.IsNullOrWhiteSpace(o.AccountToken), "Fiscal:Focus:AccountToken is required.")
                .ValidateOnStart();

            var timeout = TimeSpan.FromSeconds(configuration.GetValue($"{FocusNfeOptions.Section}:TimeoutSeconds", 60));
            services.AddHttpClient<IFiscalApiService, FocusNfeApiService>(c => c.Timeout = timeout);
            services.AddHttpClient<IFiscalProviderRegistry, FocusProviderRegistry>(c => c.Timeout = timeout);
        }
        else
        {
            services.AddScoped<IFiscalApiService, MockFiscalApiService>();
            services.AddScoped<IFiscalProviderRegistry, MockFiscalProviderRegistry>();
        }
    }
}
