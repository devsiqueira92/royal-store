using RoyalStore.Domain.Identity;

namespace RoyalStore.Infrastructure.Services;

/// <summary>
/// Just enough User-Agent parsing for the sessions list ("Chrome · Windows", desktop/mobile/tablet).
/// Order matters: Edge and Opera also say "Chrome", Chrome also says "Safari", iPadOS may say "Mac".
/// </summary>
internal static class UserAgentParser
{
    public static (DeviceType DeviceType, string Browser, string Os) Parse(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return (DeviceType.Desktop, "Unknown", "Unknown");

        var ua = userAgent;
        return (DeviceOf(ua), BrowserOf(ua), OsOf(ua));
    }

    private static DeviceType DeviceOf(string ua)
    {
        if (Has(ua, "iPad") || Has(ua, "Tablet") || (Has(ua, "Android") && !Has(ua, "Mobile")))
            return DeviceType.Tablet;

        if (Has(ua, "Mobi") || Has(ua, "iPhone") || Has(ua, "Android"))
            return DeviceType.Mobile;

        return DeviceType.Desktop;
    }

    private static string BrowserOf(string ua) =>
        Has(ua, "Edg/") || Has(ua, "EdgA/") || Has(ua, "EdgiOS/") ? "Edge"
        : Has(ua, "OPR/") || Has(ua, "Opera") ? "Opera"
        : Has(ua, "SamsungBrowser/") ? "Samsung Internet"
        : Has(ua, "Firefox/") || Has(ua, "FxiOS/") ? "Firefox"
        : Has(ua, "Chrome/") || Has(ua, "CriOS/") ? "Chrome"
        : Has(ua, "Safari/") ? "Safari"
        : "Unknown";

    private static string OsOf(string ua) =>
        Has(ua, "Windows") ? "Windows"
        : Has(ua, "iPhone") || Has(ua, "iPad") || Has(ua, "iPod") ? "iOS"
        : Has(ua, "Android") ? "Android"
        : Has(ua, "CrOS") ? "ChromeOS"
        : Has(ua, "Mac OS X") || Has(ua, "Macintosh") ? "macOS"
        : Has(ua, "Linux") ? "Linux"
        : "Unknown";

    private static bool Has(string ua, string token) => ua.Contains(token, StringComparison.OrdinalIgnoreCase);
}
