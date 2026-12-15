using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Abstractions.Data;

namespace RoyalStore.Infrastructure.Customers;

/// <summary>Customer purchase history and RFM. Discovered through IInstallService (Constitution VI).</summary>
public sealed class CustomersInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICustomerPurchaseReader, CustomerPurchaseReader>();
    }
}
