using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Abstractions.Accounts;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Options;
using RoyalStore.Infrastructure.Authentication;
using RoyalStore.Infrastructure.Billing;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Services;

namespace RoyalStore.Infrastructure.Accounts;

/// <summary>Account management services (068). Discovered through IInstallService (Constitution VI).</summary>
public sealed class AccountsInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AccountDeletionOptions>()
            .BindConfiguration(AccountDeletionOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMemoryCache();

        services.AddScoped<IClientContext, HttpClientContext>();
        services.AddScoped<SessionRevocationChecker>();

        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IUserSecurityEventRepository, UserSecurityEventRepository>();
        services.AddScoped<IBillingProfileRepository, BillingProfileRepository>();
        services.AddScoped<IUserPreferencesRepository, UserPreferencesRepository>();
        services.AddScoped<IStoreSurveyRepository, StoreSurveyRepository>();
        services.AddScoped<IAccountDeletionRequestRepository, AccountDeletionRequestRepository>();

        // IInvoiceProvider: registered by BillingInstallService (Stripe or mock, per Billing:Provider).

        services.AddScoped<IAccountDataPurger, AccountDataPurger>();
        services.AddHostedService<AccountPurgeWorker>();
    }
}
