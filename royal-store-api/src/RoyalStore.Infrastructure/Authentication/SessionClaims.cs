using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace RoyalStore.Infrastructure.Authentication;

/// <summary>
/// The session id travels as the registered <c>sid</c> claim. The JWT handler's inbound claim mapping
/// may rename it to <see cref="ClaimTypes.Sid"/>, so reads accept both spellings.
/// </summary>
internal static class SessionClaims
{
    public const string Name = JwtRegisteredClaimNames.Sid;

    public static Guid? Read(ClaimsPrincipal? principal)
    {
        var value = principal?.FindFirst(Name)?.Value ?? principal?.FindFirst(ClaimTypes.Sid)?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
