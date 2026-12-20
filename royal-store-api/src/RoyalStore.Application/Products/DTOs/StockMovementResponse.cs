using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Inventory;

namespace RoyalStore.Application.Products.DTOs;

/// <param name="Type">opening-balance, purchase-entry, purchase-cancellation, sale-exit or adjustment.</param>
/// <param name="VariantLabel">Null when the variant was removed since.</param>
/// <param name="SourceId">The purchase or sale behind the movement, if any.</param>
/// <param name="PurchaseNumber">The number of the purchase behind a purchase entry or cancellation.</param>
public sealed record StockMovementResponse(
    Guid Id,
    Guid VariantId,
    string? VariantLabel,
    string Type,
    decimal Quantity,
    decimal UnitCost,
    decimal? VariantStockAfter,
    decimal AverageCostBefore,
    decimal AverageCostAfter,
    Guid? SourceId,
    int? PurchaseNumber,
    string? Reason,
    DateTimeOffset OccurredAt,
    string CreatedBy)
{
    public static StockMovementResponse From(StockMovementRow row, string? variantLabel) =>
        new(row.Id, row.VariantId, variantLabel, ToName(row.Type), row.Quantity, row.UnitCost,
            row.VariantStockAfter, row.AverageCostBefore, row.AverageCostAfter, row.SourceId, row.PurchaseNumber,
            row.Reason, row.OccurredAt, row.CreatedBy);

    public static string ToName(StockMovementType type) => type switch
    {
        StockMovementType.OpeningBalance => "opening-balance",
        StockMovementType.PurchaseEntry => "purchase-entry",
        StockMovementType.PurchaseCancellation => "purchase-cancellation",
        StockMovementType.SaleExit => "sale-exit",
        StockMovementType.Adjustment => "adjustment",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };
}
