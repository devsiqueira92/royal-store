using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products.Queries.GetProductStockMovements;
using RoyalStore.Domain.Inventory;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class StockMovementRepository(RoyalStoreContext context) : IStockMovementRepository
{
    public async Task AddRangeAsync(IEnumerable<StockMovement> movements, CancellationToken ct = default) =>
        await context.StockMovements.AddRangeAsync(movements, ct);

    public async Task<IReadOnlyList<StockMovement>> GetBySourceAsync(
        Guid sourceId, StockMovementType type, CancellationToken ct = default) =>
        await context.StockMovements
            .AsNoTracking()
            .Where(m => m.SourceId == sourceId && m.Type == type)
            .OrderBy(m => m.OccurredAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<StockMovementRow>> GetCostHistoryAsync(
        Guid productId, int take, CancellationToken ct = default) =>
        await (
                from m in context.StockMovements.AsNoTracking()
                join p in context.Purchases on m.SourceId equals (Guid?)p.Id into purchases
                from p in purchases.DefaultIfEmpty()
                where m.ProductId == productId
                      && (m.Type == StockMovementType.OpeningBalance
                          || m.Type == StockMovementType.PurchaseEntry
                          || m.Type == StockMovementType.PurchaseCancellation)
                orderby m.OccurredAt descending, m.Id descending
                select new StockMovementRow(
                    m.Id, m.VariantId, m.Type, m.Quantity, m.UnitCost, m.VariantStockAfter,
                    m.AverageCostBefore, m.AverageCostAfter, m.SourceId, p != null ? p.Number : null,
                    m.Reason, m.OccurredAt, m.CreatedBy))
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<StockMovementRow>> GetProductPageAsync(
        Guid productId, StockMovementsCursor? after, int take, CancellationToken ct = default)
    {
        var query = context.StockMovements
            .AsNoTracking()
            .Where(m => m.ProductId == productId);

        if (after is not null)
        {
            var afterOccurredAt = after.OccurredAt.ToUniversalTime();
            var afterId = after.Id;
            query = query.Where(m => EF.Functions.LessThan(
                ValueTuple.Create(m.OccurredAt, m.Id), ValueTuple.Create(afterOccurredAt, afterId)));
        }

        // The purchase number names the origin of a purchase entry or cancellation on screen.
        return await (
                from m in query
                join p in context.Purchases on m.SourceId equals (Guid?)p.Id into purchases
                from p in purchases.DefaultIfEmpty()
                orderby m.OccurredAt descending, m.Id descending
                select new StockMovementRow(
                    m.Id, m.VariantId, m.Type, m.Quantity, m.UnitCost, m.VariantStockAfter,
                    m.AverageCostBefore, m.AverageCostAfter, m.SourceId, p != null ? p.Number : null,
                    m.Reason, m.OccurredAt, m.CreatedBy))
            .Take(take)
            .ToListAsync(ct);
    }
}
