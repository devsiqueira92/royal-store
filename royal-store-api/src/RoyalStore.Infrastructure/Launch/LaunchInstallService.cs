using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Infrastructure.Persistence.Repositories;

namespace RoyalStore.Infrastructure.Launch;

/// <summary>Public launch page (073). Discovered through IInstallService (Constitution VI).</summary>
public sealed class LaunchInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ILaunchRepository, LaunchRepository>();

        // Per IP and endpoint, so many visits never block a signup. Far above the credential limit: behind the host's
        // proxy every visitor of a campaign can arrive with the same address.
        services.Configure<RateLimiterOptions>(options =>
            options.AddPolicy(RateLimitPolicies.Launch, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    $"{httpContext.Connection.RemoteIpAddress}|{httpContext.Request.Path}",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = configuration.GetValue("LaunchRateLimit:IpPermitLimit", 120),
                        Window = TimeSpan.FromMinutes(configuration.GetValue("LaunchRateLimit:IpWindowMinutes", 1)),
                    })));
    }
}
