using RoyalStore.Application.Sales.Queries.GetCashShiftMovements;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Abstractions.Data;

public interface ICashShiftRepository
{
    Task AddAsync(CashShift cashShift, CancellationToken ct = default);
    Task<CashShift?> GetOpenByUserIdAsync(string userId, CancellationToken ct = default);
    Task<CashShift?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task UpdateAsync(CashShift cashShift, CancellationToken ct = default);
    Task<HashSet<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
    Task AddMovementAsync(CashMovement movement, CancellationToken ct = default);

    /// <summary>One page of a shift's movements, newest first, strictly after <paramref name="after"/>;
    /// <c>null</c> when the shift does not exist in the caller's store.</summary>
    Task<IReadOnlyList<CashMovement>?> GetMovementsPageAsync(
        Guid shiftId, CashMovementsCursor? after, int take, CancellationToken ct = default);

    /// <summary>Tracked, with movements: the shift a close or a movement is about to change.</summary>
    Task<CashShift?> GetByIdForUpdateAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<CashShiftWithMovementTotals>> GetAllWithMovementTotalsAsync(CancellationToken ct = default);
    Task<CashShiftDetailsRow?> GetDetailsByIdAsync(Guid id, CancellationToken ct = default);
}
