using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Abstractions.Data;

public interface IUserSecurityEventRepository
{
    Task AddAsync(UserSecurityEvent securityEvent, CancellationToken ct = default);
    Task<IReadOnlyList<UserSecurityEvent>> GetRecentByUserAsync(string userId, int limit, CancellationToken ct = default);
}
