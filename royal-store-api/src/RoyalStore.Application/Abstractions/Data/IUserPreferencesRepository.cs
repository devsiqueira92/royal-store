using RoyalStore.Domain.Accounts;

namespace RoyalStore.Application.Abstractions.Data;

public interface IUserPreferencesRepository
{
    Task<UserPreferences?> GetByUserIdAsync(string userId, CancellationToken ct = default);
    Task AddAsync(UserPreferences preferences, CancellationToken ct = default);
}
