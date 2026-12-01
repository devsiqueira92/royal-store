using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Abstractions.Data;

public interface IUserSessionRepository
{
    Task AddAsync(UserSession session, CancellationToken ct = default);
    Task<UserSession?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>The user's sessions that are neither revoked nor expired, most recent first.</summary>
    /// <summary>Every session of the user, revoked and expired ones included (data export).</summary>
    Task<IReadOnlyList<UserSession>> GetAllByUserAsync(string userId, CancellationToken ct = default);
    Task<IReadOnlyList<UserSession>> GetActiveByUserAsync(string userId, DateTimeOffset now, CancellationToken ct = default);

    /// <summary>Every active session of the current tenant (query filter scoped).</summary>
    Task<IReadOnlyList<UserSession>> GetActiveInTenantAsync(DateTimeOffset now, CancellationToken ct = default);

    /// <summary>Distinct browser + OS pairs the user ever signed in from. Looked up by user id
    /// alone, so it also works during login, before any tenant context exists.</summary>
    Task<IReadOnlyList<(string Browser, string Os)>> GetKnownDevicesAsync(string userId, CancellationToken ct = default);
}
