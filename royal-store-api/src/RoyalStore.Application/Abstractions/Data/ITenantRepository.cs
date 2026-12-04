using RoyalStore.Domain.Tenants;

namespace RoyalStore.Application.Abstractions.Data;

public interface ITenantRepository
{
    Task<bool> ExistsAsync(string document, CancellationToken ct = default);
    Task AddAsync(Tenant tenant, CancellationToken ct = default);
    Task<Tenant?> FindByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Every tenant id in the system, for a background worker to iterate. Tenants carry no global query
    /// filter, so this crosses tenants by design and needs no filter bypass.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetAllIdsAsync(CancellationToken ct = default);
}
