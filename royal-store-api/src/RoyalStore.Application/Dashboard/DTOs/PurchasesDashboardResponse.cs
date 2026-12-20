namespace RoyalStore.Application.Dashboard.DTOs;

/// <summary>
/// Received purchases of <see cref="Month"/> next to <see cref="CompareMonth"/> (074 phase 4). While
/// <see cref="Month"/> runs, the comparison is cut at <see cref="CutOffDay"/> (like for like).
/// <see cref="Inventory"/> is today's stock valued at the average cost, whatever the months.
/// </summary>
public sealed record PurchasesDashboardResponse(
    string Month,
    string CompareMonth,
    bool IsMonthInProgress,
    int CutOffDay,
    PurchaseKpis Current,
    PurchaseKpis Previous,
    IReadOnlyList<SupplierPurchaseBreakdown> BySupplier,
    IReadOnlyList<TopPurchasedProductRow> TopProducts,
    InventoryValueSummary Inventory);

/// <summary><paramref name="Total"/> = items + freight − discount, summed over the received purchases.</summary>
public sealed record PurchaseKpis(
    decimal Total,
    int PurchaseCount,
    decimal AveragePurchase,
    decimal ItemsQuantity,
    decimal Freight,
    decimal Discount,
    int SupplierCount);

/// <summary>Null <paramref name="SupplierId"/>: purchases without a supplier.</summary>
public sealed record SupplierPurchaseBreakdown(
    Guid? SupplierId,
    string? SupplierName,
    decimal Total,
    decimal CompareTotal,
    int PurchaseCount,
    decimal SharePercentage);

/// <summary><paramref name="Total"/> is the line value (before freight and discount);
/// <paramref name="AverageLandedCost"/> weighs each line's landed unit cost by its quantity.</summary>
public sealed record TopPurchasedProductRow(
    Guid ProductId,
    string Name,
    decimal Quantity,
    decimal Total,
    decimal AverageLandedCost);

public sealed record InventoryValueSummary(decimal Value, decimal Units, int Products);
