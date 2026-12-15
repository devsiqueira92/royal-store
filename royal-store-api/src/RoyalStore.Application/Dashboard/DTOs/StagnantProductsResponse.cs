namespace RoyalStore.Application.Dashboard.DTOs;

/// <summary>
/// Products with stock on hand and no sale in the last <see cref="Days"/> days. <see cref="Items"/> holds
/// the ones tying up the most money (stock at cost); <see cref="TotalCount"/> and
/// <see cref="TotalStockValue"/> cover all of them.
/// </summary>
public sealed record StagnantProductsResponse(
    int Days,
    int TotalCount,
    decimal TotalStockValue,
    IReadOnlyList<StagnantProductRow> Items);

/// <summary>
/// <paramref name="LastSoldAt"/> is null when the product was never sold; <paramref name="DaysWithoutSale"/>
/// then counts from the day it was created.
/// </summary>
public sealed record StagnantProductRow(
    Guid ProductId,
    string ProductName,
    decimal StockQuantity,
    decimal StockValue,
    DateTime? LastSoldAt,
    int DaysWithoutSale);
