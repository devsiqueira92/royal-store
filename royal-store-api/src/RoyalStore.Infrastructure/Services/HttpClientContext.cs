using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Infrastructure.Services;

/// <summary>
/// Device of the current HTTP request. The IP is the connection's remote address — behind a reverse
/// proxy, enable ForwardedHeaders so it reflects the client. Location stays null (no GeoIP source).
/// </summary>
internal sealed class HttpClientContext(IHttpContextAccessor httpContextAccessor) : IClientContext
{
    public ClientDevice Current
    {
        get
        {
            var httpContext = httpContextAccessor.HttpContext;
            if (httpContext is null)
                return ClientDevice.Unknown;

            var (deviceType, browser, os) = UserAgentParser.Parse(httpContext.Request.Headers[HeaderNames.UserAgent]);
            var ip = httpContext.Connection.RemoteIpAddress;
            var ipText = ip is null ? "unknown" : (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString();

            return new ClientDevice(deviceType, browser, os, ipText);
        }
    }
}
