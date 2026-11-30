using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Authentication;

/// <summary>
/// Rejects a JWT whose session was ended (logout, "end other sessions", account deletion) before
/// the token itself expires. Called from JwtBearer's OnTokenValidated, so it runs on every
/// authenticated request — answers are cached briefly, which bounds the extra queries to one per
/// session per <see cref="CacheFor"/> and the revocation delay to the same window.
/// </summary>
internal sealed class SessionRevocationChecker(RoyalStoreContext context, IMemoryCache cache)
{
    public static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(30);

    public async Task<bool> IsRevokedAsync(Guid sessionId, CancellationToken ct)
    {
        if (cache.TryGetValue(CacheKey(sessionId), out bool revoked))
            return revoked;

        // Runs while the principal is being built, before the tenant context is readable, so it
        // looks the session up by its globally unique primary key alone.
        var session = await context.UserSessions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.Id == sessionId)
            .Select(s => new { s.RevokedAt })
            .FirstOrDefaultAsync(ct);

        // An unknown sid means the row was purged with its account: treat it as ended.
        revoked = session is null || session.RevokedAt is not null;
        cache.Set(CacheKey(sessionId), revoked, CacheFor);
        return revoked;
    }

    private static string CacheKey(Guid sessionId) => $"session-revoked:{sessionId}";
}
