using RoyalStore.Application.Options;

namespace RoyalStore.API.Extensions;

public static class AuthCookieExtensions
{
    public static void SetAuthCookie(
        this HttpResponse response,
        string token,
        DateTimeOffset expiresAt,
        AuthCookieOptions options) =>
        response.Cookies.Append(options.CookieName, token, BuildCookieOptions(options, expiresAt));

    public static void ClearAuthCookie(
        this HttpResponse response,
        AuthCookieOptions options) =>
        response.Cookies.Delete(options.CookieName, BuildCookieOptions(options, expiresAt: null));

    // Secure is unconditional: required by the __Host- prefix and by SameSite=None, so never tie it
    // to IsProduction(). No Domain, also required by __Host-: the cookie stays on the API host.
    private static CookieOptions BuildCookieOptions(AuthCookieOptions options, DateTimeOffset? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = Enum.Parse<SameSiteMode>(options.SameSite),
        Expires = expiresAt,
        Path = "/",
    };
}
