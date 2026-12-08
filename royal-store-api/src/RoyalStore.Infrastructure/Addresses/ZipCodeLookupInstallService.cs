using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Abstractions.Addresses;

namespace RoyalStore.Infrastructure.Addresses;

/// <summary>Zip code lookup goes through the API: the browser's credentialed requests can't reach ViaCEP
/// (its CORS answer is a wildcard origin). Base URL in <c>ZipCode:ViaCepUrl</c>.</summary>
public sealed class ZipCodeLookupInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        var baseUrl = configuration["ZipCode:ViaCepUrl"] ?? "https://viacep.com.br/";
        services.AddHttpClient<IZipCodeLookupService, ViaCepZipCodeLookupService>(c =>
        {
            c.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
            c.Timeout = TimeSpan.FromSeconds(10);
        });
    }
}
