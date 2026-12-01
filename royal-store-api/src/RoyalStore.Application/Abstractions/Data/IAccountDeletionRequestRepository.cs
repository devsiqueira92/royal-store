using RoyalStore.Domain.Accounts;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>
/// Deletion requests are system records (no tenant query filter) — see
/// <see cref="AccountDeletionRequest"/>. Lookups are therefore always by id, user or tenant.
/// </summary>
public interface IAccountDeletionRequestRepository
{
    Task AddAsync(AccountDeletionRequest request, CancellationToken ct = default);
    Task<AccountDeletionRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    /// <summary>Every deletion request the user made (data export).</summary>
    Task<IReadOnlyList<AccountDeletionRequest>> GetByUserAsync(string userId, CancellationToken ct = default);

    /// <summary>The pending request that locks <paramref name="userId"/> out, if any — their own, or
    /// a whole-store request of their tenant.</summary>
    Task<AccountDeletionRequest?> GetPendingBlockingAsync(string userId, Guid tenantId, CancellationToken ct = default);

    /// <summary>Pending requests whose grace period ended, oldest first, across every tenant.</summary>
    Task<IReadOnlyList<AccountDeletionRequest>> GetDueAsync(DateTimeOffset now, int limit, CancellationToken ct = default);
}
