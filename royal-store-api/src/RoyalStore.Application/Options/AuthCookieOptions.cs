using System.ComponentModel.DataAnnotations;

namespace RoyalStore.Application.Options;

public sealed class AuthCookieOptions
{
    // __Host- prefix: the browser only accepts the cookie when it is Secure, Path=/ and has no
    // Domain, so a sibling subdomain can never plant or overwrite it.
    [Required]
    public string CookieName { get; init; } = "__Host-access_token";

    // Lax: the SPA (axius-store.com.br) and the API (api.axius-store.com.br) are the same site, so the
    // cookie still travels on the SPA's requests but not on ones started by other sites (CSRF).
    // None only for a frontend on another site; Strict also works for a same-site SPA.
    [Required]
    [RegularExpression("^(Lax|Strict|None)$")]
    public string SameSite { get; init; } = "Lax";
}
