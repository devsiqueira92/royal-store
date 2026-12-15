using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Sales.Queries.GetCashShiftMovements;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class CashShiftRepository : ICashShiftRepository
{
    private readonly RoyalStoreContext _context;

    public CashShiftRepository(RoyalStoreContext context)
    {
        _context = context;
    }

    public async Task AddAsync(CashShift cashShift, CancellationToken ct = default) =>
        await _context.CashShifts.AddAsync(cashShift, ct);

    public async Task<CashShift?> GetOpenByUserIdAsync(string userId, CancellationToken ct = default) =>
        await _context.CashShifts
            .Include(s => s.Movements)
            .FirstOrDefaultAsync(s => s.UserId == userId && s.ClosedAt == null, ct);

    public async Task<CashShift?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.CashShifts
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    // Straight on CashMovements by CashShiftId (indexed) rather than through the shift's collection: EF
    // pages a collection projection with a ROW_NUMBER over every movement of the store. A non-empty page
    // proves the shift exists (same tenant filter, FK to the shift), so the existence check only runs to
    // tell a missing shift from an empty one or the end of the list.
    // Keyset as in the sales list: a row-value comparison ("MovedAt", "Id") < (@movedAt, @id) matching the
    // ORDER BY. MovedAt is "timestamp with time zone", and Npgsql only writes a Kind=Utc DateTime.
    public async Task<IReadOnlyList<CashMovement>?> GetMovementsPageAsync(
        Guid shiftId, CashMovementsCursor? after, int take, CancellationToken ct = default)
    {
        var query = _context.CashMovements
            .AsNoTracking()
            .Where(m => m.CashShiftId == shiftId);

        if (after is not null)
        {
            var afterMovedAt = DateTime.SpecifyKind(after.MovedAt, DateTimeKind.Utc);
            var afterId = after.Id;
            query = query.Where(m => EF.Functions.LessThan(
                ValueTuple.Create(m.MovedAt, m.Id), ValueTuple.Create(afterMovedAt, afterId)));
        }

        var page = await query
            .OrderByDescending(m => m.MovedAt)
            .ThenByDescending(m => m.Id)
            .Take(take)
            .ToListAsync(ct);

        if (page.Count == 0 && !await _context.CashShifts.AnyAsync(s => s.Id == shiftId, ct))
            return null;

        return page;
    }

    public async Task<CashShift?> GetByIdForUpdateAsync(Guid id, CancellationToken ct = default) =>
        await _context.CashShifts
            .Include(s => s.Movements)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    // One statement: operator name and movement totals are correlated subqueries, so a user with
    // several Seller rows can't duplicate a shift. The UserId != null guard stops EF's C# null
    // semantics from matching an operator-less shift to a Seller without a user. Supplements/withdrawals
    // use the same In/Out predicates as CashShift.SumSupplements/SumWithdrawals; Sale entries count
    // only as movements.
    public async Task<IReadOnlyList<CashShiftWithMovementTotals>> GetAllWithMovementTotalsAsync(CancellationToken ct = default) =>
        await _context.CashShifts
            .AsNoTracking()
            .OrderByDescending(s => s.OpenedAt)
            .ThenBy(s => s.Id)
            .Select(s => new CashShiftWithMovementTotals(
                s.Id,
                s.UserId,
                _context.Profiles.Where(p => p.UserId == s.UserId).Select(p => p.FullName).FirstOrDefault()
                    ?? _context.Users.Where(u => u.Id == s.UserId).Select(u => u.UserName).FirstOrDefault(),
                s.StartingCash,
                s.OpenedAt,
                s.ClosedAt,
                s.Status,
                s.Movements.Where(m => m.Type == MovementType.In).Sum(m => m.Amount),
                s.Movements.Where(m => m.Type == MovementType.Out).Sum(m => m.Amount),
                s.Movements.Count))
            .ToListAsync(ct);

    // One statement, same rules as GetAllWithMovementTotalsAsync: operator name (profile full name, else
    // login name) as correlated subqueries, and supplement/withdrawal totals summed by the database with
    // the In/Out predicates of CashShift.SumSupplements/SumWithdrawals, so the movements are never loaded.
    // UserId is checked first, so an operator-less shift never matches a user-less profile.
    public async Task<CashShiftDetailsRow?> GetDetailsByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.CashShifts
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new CashShiftDetailsRow(
                s.Id,
                s.UserId,
                s.UserId == null
                    ? null
                    : _context.Profiles.Where(p => p.UserId == s.UserId).Select(p => p.FullName).FirstOrDefault()
                      ?? _context.Users.Where(u => u.Id == s.UserId).Select(u => u.UserName).FirstOrDefault(),
                s.StartingCash,
                s.OpenedAt,
                s.ClosedAt,
                s.Status,
                s.ValidatedAt,
                s.ExpectedEndingCash,
                s.ActualEndingCash,
                s.ClosingNote,
                s.Movements.Where(m => m.Type == MovementType.In).Sum(m => m.Amount),
                s.Movements.Where(m => m.Type == MovementType.Out).Sum(m => m.Amount)))
            .FirstOrDefaultAsync(ct);

    // OpenedAt is "timestamp with time zone", and Npgsql only writes a Kind=Utc DateTime.
    public async Task<IReadOnlyList<CashShift>> GetOpenOpenedBeforeAsync(DateTime openedBefore, CancellationToken ct = default)
    {
        var before = DateTime.SpecifyKind(openedBefore, DateTimeKind.Utc);
        return await _context.CashShifts
            .Include(s => s.Movements)
            .Where(s => s.Status == CashShiftStatus.Open && s.OpenedAt < before)
            .ToListAsync(ct);
    }

    // Operator name as in GetDetailsByIdAsync: profile full name, else login name.
    public async Task<IReadOnlyList<PendingValidationShift>> GetPendingValidationAsync(CancellationToken ct = default) =>
        await _context.CashShifts
            .AsNoTracking()
            .Where(s => s.Status == CashShiftStatus.PendingValidation)
            .OrderBy(s => s.OpenedAt)
            .Select(s => new PendingValidationShift(
                s.Id,
                s.UserId,
                s.UserId == null
                    ? null
                    : _context.Profiles.Where(p => p.UserId == s.UserId).Select(p => p.FullName).FirstOrDefault()
                      ?? _context.Users.Where(u => u.Id == s.UserId).Select(u => u.UserName).FirstOrDefault(),
                s.OpenedAt))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PendingValidationShift>> GetPendingValidationByUserIdAsync(
        string userId, CancellationToken ct = default) =>
        await _context.CashShifts
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.Status == CashShiftStatus.PendingValidation)
            .OrderBy(s => s.OpenedAt)
            .Select(s => new PendingValidationShift(s.Id, s.UserId, null, s.OpenedAt))
            .ToListAsync(ct);

    public Task UpdateAsync(CashShift cashShift, CancellationToken ct = default)
    {
        _context.CashShifts.Update(cashShift);
        return Task.CompletedTask;
    }

    public async Task<HashSet<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default) =>
        new HashSet<Guid>(await _context.CashShifts
            .Where(cs => ids.Contains(cs.Id))
            .Select(cs => cs.Id)
            .ToListAsync(ct));

    // Explicit Add: a movement with a preset Guid key discovered only through CashShift.Movements
    // would be tracked as Modified by DetectChanges and issue an UPDATE for a row that doesn't exist.
    public async Task AddMovementAsync(CashMovement movement, CancellationToken ct = default) =>
        await _context.CashMovements.AddAsync(movement, ct);
}
