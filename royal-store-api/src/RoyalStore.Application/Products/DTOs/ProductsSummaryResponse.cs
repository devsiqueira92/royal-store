using RoyalStore.Application.Abstractions.Data;

namespace RoyalStore.Application.Products.DTOs;

public record ProductsSummaryResponse(
    decimal StockValue,
    decimal StockCost,
    decimal TotalQuantity,
    int Result,
    int CategoryCount,
    int InStockCount,
    int LowStockCount,
    int OutOfStockCount,
    int PartialStockCount,
    int StagnantCount)
{
    public static ProductsSummaryResponse From(ProductsSummary summary) =>
        new(summary.StockValue, summary.StockCost, summary.TotalQuantity, summary.Result, summary.CategoryCount,
            summary.InStockCount, summary.LowStockCount, summary.OutOfStockCount,
            summary.PartialStockCount, summary.StagnantCount);
}
