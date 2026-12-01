using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class UserSecurityEventRepository(RoyalStoreContext context) : IUserSecurityEventRepository
{
    public async Task AddAsync(UserSecurityEvent securityEvent, CancellationToken ct = default) =>
        await context.UserSecurityEvents.AddAsync(securityEvent, ct);

    public async Task<IReadOnlyList<UserSecurityEvent>> GetRecentByUserAsync(
        string userId, int limit, CancellationToken ct = default) =>
        await context.UserSecurityEvents
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.OccurredAt)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<UserSecurityEvent>> GetAllByUserAsync(string userId, CancellationToken ct = default) =>
        await context.UserSecurityEvents
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.OccurredAt)
            .ToListAsync(ct);
}
