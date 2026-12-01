using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class UserSessionRepository(RoyalStoreContext context) : IUserSessionRepository
{
    public async Task AddAsync(UserSession session, CancellationToken ct = default) =>
        await context.UserSessions.AddAsync(session, ct);

    public async Task<UserSession?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await context.UserSessions.FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<UserSession>> GetAllByUserAsync(string userId, CancellationToken ct = default) =>
        await context.UserSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<UserSession>> GetActiveByUserAsync(
        string userId, DateTimeOffset now, CancellationToken ct = default) =>
        await context.UserSessions
            .Where(s => s.UserId == userId && s.RevokedAt == null && s.ExpiresAt > now)
            .OrderByDescending(s => s.LastSeenAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<UserSession>> GetActiveInTenantAsync(
        DateTimeOffset now, CancellationToken ct = default) =>
        await context.UserSessions
            .Where(s => s.RevokedAt == null && s.ExpiresAt > now)
            .ToListAsync(ct);

    // UserId is a globally unique FK to AspNetUsers.Id, so ignoring the tenant query filter is safe
    // here — login runs before any tenant context exists (same reasoning as ProfileRepository).
    public async Task<IReadOnlyList<(string Browser, string Os)>> GetKnownDevicesAsync(
        string userId, CancellationToken ct = default)
    {
        var devices = await context.UserSessions
            .IgnoreQueryFilters()
            .Where(s => s.UserId == userId)
            .Select(s => new { s.Browser, s.Os })
            .Distinct()
            .ToListAsync(ct);

        return devices.Select(d => (d.Browser, d.Os)).ToList();
    }
}
