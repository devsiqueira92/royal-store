namespace RoyalStore.Application.Abstractions.Data;

/// <summary>
/// Store-wide product figures. <see cref="StockValue"/> and <see cref="StockCost"/> value the same
/// units on hand, at the default-list sale price and at the product cost.
/// The stock-status counts follow the same rule as the list's
/// <c>stockStatus</c> filter (a product that does not track stock counts as in stock).
/// </summary>
public sealed record ProductsSummary(
    decimal StockValue,
    decimal StockCost,
    decimal TotalQuantity,
    int Result,
    int CategoryCount = 0,
    int InStockCount = 0,
    int LowStockCount = 0,
    int OutOfStockCount = 0,
    int PartialStockCount = 0,
    int StagnantCount = 0);
