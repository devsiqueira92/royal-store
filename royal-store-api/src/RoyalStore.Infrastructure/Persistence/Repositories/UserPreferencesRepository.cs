using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Accounts;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class UserPreferencesRepository(RoyalStoreContext context) : IUserPreferencesRepository
{
    public async Task<UserPreferences?> GetByUserIdAsync(string userId, CancellationToken ct = default) =>
        await context.UserPreferences.FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public async Task AddAsync(UserPreferences preferences, CancellationToken ct = default) =>
        await context.UserPreferences.AddAsync(preferences, ct);
}
