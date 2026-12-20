namespace RoyalStore.Application.Abstractions.Data;

/// <summary>
/// Flat, read-only projections the purchases dashboard (074 phase 4) aggregates in memory. Every read
/// is tenant-scoped by the global query filters. Purchases are counted once received, on their
/// purchase date (a calendar date, so no time zone applies), within <c>[from, to)</c>.
/// </summary>
public interface IPurchasesDashboardReader
{
    Task<IReadOnlyList<DashboardPurchaseRow>> GetReceivedPurchasesAsync(DateOnly from, DateOnly to, CancellationToken ct = default);

    Task<IReadOnlyList<DashboardPurchaseItemRow>> GetReceivedItemsAsync(DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>Stock on hand (positive variant quantities) of stock-tracked products, one row per product.</summary>
    Task<IReadOnlyList<DashboardStockValueRow>> GetStockOnHandAsync(CancellationToken ct = default);
}

/// <summary><paramref name="SupplierName"/> is null when the purchase has no supplier.</summary>
public sealed record DashboardPurchaseRow(
    Guid Id,
    DateOnly PurchaseDate,
    Guid? SupplierId,
    string? SupplierName,
    decimal Freight,
    decimal Discount);

/// <summary><paramref name="LandedUnitCost"/> is the unit cost after freight and discount were allocated.</summary>
public sealed record DashboardPurchaseItemRow(
    Guid PurchaseId,
    Guid ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitCost,
    decimal LandedUnitCost);

/// <summary><paramref name="AverageCost"/> is the product's current weighted average cost.</summary>
public sealed record DashboardStockValueRow(Guid ProductId, decimal Quantity, decimal AverageCost);
