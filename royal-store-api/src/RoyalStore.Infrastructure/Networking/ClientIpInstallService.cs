using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RoyalStore.Application.Abstractions;

namespace RoyalStore.Infrastructure.Networking;

/// <summary>
/// Behind Cloudflare, Connection.RemoteIpAddress is an edge/Azure front-end address, so every
/// per-IP rate limit (login, signup, launch) would be shared by all users. Cloudflare sends the
/// visitor's address in CF-Connecting-IP; UseForwardedHeaders copies it into RemoteIpAddress, so
/// rate limiting, session devices and logs all see the real client without further changes.
/// The header is only trustworthy when the origin accepts traffic from Cloudflare alone
/// (App Service access restrictions): otherwise a direct caller could forge it.
/// </summary>
public sealed class ClientIpInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue("ClientIp:TrustCloudflareHeader", false))
            return;

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            options.ForwardedForHeaderName = "CF-Connecting-IP";
            options.ForwardLimit = 1;
            // The immediate peer is Azure's front end, whose addresses are not fixed: trust is
            // enforced at the network edge (access restrictions) instead of a proxy list here.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }
}
