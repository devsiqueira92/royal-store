using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Abstractions.Data;

public interface IPaymentRepository
{
    Task AddRangeAsync(IEnumerable<Payment> payments, CancellationToken ct = default);

    /// <summary>Tracked, with its fees.</summary>
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Every method of the current tenant, with its fees.</summary>
    Task<IReadOnlyList<Payment>> GetAllAsync(CancellationToken ct = default);

    /// <summary>These methods of the current tenant, untracked, with their fees.</summary>
    Task<IReadOnlyList<Payment>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Whether another method of the tenant, active or not, has this name.</summary>
    Task<bool> ExistsByNormalizedNameAsync(string normalizedName, Guid? excludeId, CancellationToken ct = default);

    /// <summary>Whether any sale was settled with this method.</summary>
    Task<bool> HasSalesAsync(Guid id, CancellationToken ct = default);

    /// <summary>How many active payment methods the current tenant has — used to block a
    /// deactivation that would leave zero (FR-012).</summary>
    Task<int> CountActiveAsync(CancellationToken ct = default);

    Task UpdateAsync(Payment payment, CancellationToken ct = default);

    // No delete method — payment methods can never be removed (FR-004).
}
