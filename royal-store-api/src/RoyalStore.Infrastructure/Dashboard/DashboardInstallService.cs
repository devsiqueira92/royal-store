using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Abstractions.Data;

namespace RoyalStore.Infrastructure.Dashboard;

/// <summary>Sales dashboard (069). Discovered through IInstallService (Constitution VI).</summary>
public sealed class DashboardInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ISalesDashboardReader, SalesDashboardReader>();
        services.AddScoped<ISetupChecklistReader, SetupChecklistReader>();
        services.AddScoped<IPurchasesDashboardReader, PurchasesDashboardReader>();
    }
}
