namespace RoyalStore.Application.Products.DTOs;

/// <summary>
/// How a product's average cost moved (074 phase 4), oldest point first. <paramref name="AverageCost"/>
/// is the cost today; manual edits made before the first purchase leave no point.
/// </summary>
public sealed record ProductCostHistoryResponse(
    Guid ProductId,
    decimal AverageCost,
    bool CostFromPurchases,
    IReadOnlyList<CostHistoryPoint> Points);

/// <summary>
/// One event that set the average: an opening balance, a received purchase or its cancellation, all lines
/// of the product folded together. <paramref name="Kind"/> uses the stock-movement type names
/// (<c>opening-balance</c>, <c>purchase-entry</c>, <c>purchase-cancellation</c>).
/// <paramref name="Quantity"/> is negative for a cancellation; <paramref name="UnitCost"/> is the
/// quantity-weighted unit cost of the lines.
/// </summary>
public sealed record CostHistoryPoint(
    DateTimeOffset OccurredAt,
    string Kind,
    Guid? SourceId,
    int? PurchaseNumber,
    decimal Quantity,
    decimal UnitCost,
    decimal AverageCostBefore,
    decimal AverageCostAfter);
