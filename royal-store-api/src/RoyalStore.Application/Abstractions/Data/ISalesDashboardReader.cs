using RoyalStore.Domain.Payments;
namespace RoyalStore.Application.Abstractions.Data;

/// <summary>
/// Flat, read-only projections the sales dashboard aggregates in memory. Every read is scoped to the
/// current tenant by the global query filters and bounded by a UTC <c>[from, to)</c> window on
/// <c>Sale.SoldAt</c>, so a month costs three narrow queries whatever the catalog size.
/// </summary>
public interface ISalesDashboardReader
{
    Task<IReadOnlyList<DashboardSaleRow>> GetSalesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    Task<IReadOnlyList<DashboardItemRow>> GetItemsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    Task<IReadOnlyList<DashboardPaymentRow>> GetPaymentsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    Task<IReadOnlyList<DashboardCategoryRow>> GetCategoriesAsync(CancellationToken ct = default);

    /// <summary>Tracked-stock variants of active products at or below their minimum, most depleted first.</summary>
    Task<IReadOnlyList<DashboardStockAlertRow>> GetStockAlertsAsync(int take, CancellationToken ct = default);

    /// <summary>
    /// Active, stock-tracked products with units on hand, created before <paramref name="sinceUtc"/>, and
    /// not sold since then (or never sold).
    /// </summary>
    Task<IReadOnlyList<DashboardStagnantProductRow>> GetStagnantProductsAsync(DateTime sinceUtc, CancellationToken ct = default);
}

/// <summary><paramref name="ReceivedAmount"/> is the sale's estimated net amount, or its total on sales made
/// before payment fees were recorded. <paramref name="PaymentSurcharge"/> is the part of the total that
/// passed fees on to the customer. <paramref name="Discounts"/> = manual + loyalty + payment-method
/// discounts.</summary>
public sealed record DashboardSaleRow(
    Guid Id,
    DateTime SoldAtUtc,
    decimal TotalAmount,
    decimal ReceivedAmount,
    decimal PaymentSurcharge,
    decimal Discounts,
    Guid? CustomerId);

/// <summary><paramref name="CategoryId"/> is the product's current category, or the one snapshotted on the sale
/// line once the product is deleted; null only when neither is known.</summary>
public sealed record DashboardItemRow(
    Guid SaleId,
    Guid ProductId,
    string ProductName,
    Guid? CategoryId,
    decimal Quantity,
    decimal TotalPrice,
    decimal CostPrice);

/// <summary><paramref name="FiscalCode"/> is the catalog entry's two-digit fiscal payment code.</summary>
public sealed record DashboardPaymentRow(
    Guid SaleId,
    Guid PaymentId,
    PaymentMethodType Method,
    string FiscalCode,
    decimal Amount);

public sealed record DashboardCategoryRow(Guid Id, string Name, string? Color);

public sealed record DashboardStockAlertRow(
    Guid VariantId,
    Guid ProductId,
    string ProductName,
    string? VariantLabel,
    decimal Quantity,
    decimal MinQuantity);

/// <summary><paramref name="LastSoldAtUtc"/> is null when the product was never sold.</summary>
public sealed record DashboardStagnantProductRow(
    Guid ProductId,
    string ProductName,
    decimal StockQuantity,
    decimal CostPrice,
    DateTime? LastSoldAtUtc,
    DateTimeOffset CreatedAt);
