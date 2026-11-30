namespace RoyalStore.Domain.Identity;

/// <summary>
/// Where a request came from, as far as the server can tell: parsed User-Agent plus the caller's IP.
/// Location is null until a GeoIP source exists.
/// </summary>
public sealed record ClientDevice(
    DeviceType DeviceType,
    string Browser,
    string Os,
    string IpAddress,
    string? Location = null)
{
    public const int BrowserMaxLength = 60;
    public const int OsMaxLength = 60;
    public const int IpAddressMaxLength = 45;
    public const int LocationMaxLength = 120;

    public static ClientDevice Unknown { get; } = new(DeviceType.Desktop, "Unknown", "Unknown", "unknown");

    /// <summary>"Chrome · Windows" — how the activity log names a device.</summary>
    public string Label => $"{Browser} · {Os}";

    /// <summary>Same browser on the same OS: the granularity of the "new device" alert.</summary>
    public bool IsSameDeviceAs(string browser, string os) =>
        string.Equals(Browser, browser, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Os, os, StringComparison.OrdinalIgnoreCase);
}
