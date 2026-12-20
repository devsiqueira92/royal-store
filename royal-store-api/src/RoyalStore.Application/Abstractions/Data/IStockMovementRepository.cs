using RoyalStore.Application.Products.Queries.GetProductStockMovements;
using RoyalStore.Domain.Inventory;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>One line of a product's stock history, with the purchase number of its origin when it has one.</summary>
public sealed record StockMovementRow(
    Guid Id,
    Guid VariantId,
    StockMovementType Type,
    decimal Quantity,
    decimal UnitCost,
    decimal? VariantStockAfter,
    decimal AverageCostBefore,
    decimal AverageCostAfter,
    Guid? SourceId,
    int? PurchaseNumber,
    string? Reason,
    DateTimeOffset OccurredAt,
    string CreatedBy);

public interface IStockMovementRepository
{
    /// <summary>Append-only (074 FR-017): movements are added, never changed.</summary>
    Task AddRangeAsync(IEnumerable<StockMovement> movements, CancellationToken ct = default);

    /// <summary>The movements of <paramref name="type"/> that <paramref name="sourceId"/> caused. Read-only.</summary>
    Task<IReadOnlyList<StockMovement>> GetBySourceAsync(
        Guid sourceId, StockMovementType type, CancellationToken ct = default);

    /// <summary>
    /// One page of a product's history, newest first (then by id), strictly after <paramref name="after"/>
    /// (null → first page). Read-only.
    /// </summary>
    Task<IReadOnlyList<StockMovementRow>> GetProductPageAsync(
        Guid productId, StockMovementsCursor? after, int take, CancellationToken ct = default);

    /// <summary>
    /// The movements that set a product's average cost (opening balances, purchase entries and their
    /// cancellations), newest first, at most <paramref name="take"/> (074 phase 4). Read-only.
    /// </summary>
    Task<IReadOnlyList<StockMovementRow>> GetCostHistoryAsync(Guid productId, int take, CancellationToken ct = default);
}
