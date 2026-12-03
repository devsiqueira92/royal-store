using RoyalStore.Domain.Payments;
namespace RoyalStore.Application.Dashboard.DTOs;

/// <summary>
/// The store's sales results for <see cref="Month"/> next to <see cref="CompareMonth"/>.
/// <para>
/// While <see cref="Month"/> is still running, both periods are cut at the same day of the month
/// (<see cref="CutOffDay"/>) for the KPI and breakdown comparisons, so a half-finished month is never
/// measured against a whole one. <see cref="Daily"/> still carries the full comparison month.
/// </para>
/// </summary>
public sealed record SalesDashboardResponse(
    string Month,
    string CompareMonth,
    string TimeZone,
    bool IsMonthInProgress,
    int CutOffDay,
    DashboardKpis Current,
    DashboardKpis Previous,
    IReadOnlyList<DailyRevenuePoint> Daily,
    IReadOnlyList<HourlySalesPoint> ByHour,
    IReadOnlyList<PaymentMethodBreakdown> ByPaymentMethod,
    IReadOnlyList<CategoryBreakdown> ByCategory,
    IReadOnlyList<TopProductRow> TopProducts,
    IReadOnlyList<StockAlertRow> StockAlerts);

/// <summary>
/// <paramref name="Revenue"/> is what customers paid (sale totals). <paramref name="GrossProfit"/> is
/// what the store receives of it, after payment fees, less the cost of the goods sold, as captured on each
/// sale line. <paramref name="MarginPercentage"/> is that profit over the revenue.
/// <paramref name="PaymentFees"/> is everything withheld from the sales by payment fees, and
/// <paramref name="PaymentFeesPassedOn"/> what customers paid on top to cover them.
/// </summary>
public sealed record DashboardKpis(
    decimal Revenue,
    int SalesCount,
    decimal AverageTicket,
    decimal ItemsSold,
    decimal PaymentFees,
    decimal PaymentFeesPassedOn,
    decimal GrossProfit,
    decimal MarginPercentage,
    decimal Discounts,
    int IdentifiedCustomers);

/// <summary>Null where the day does not exist in that month, or has not happened yet.</summary>
public sealed record DailyRevenuePoint(int Day, decimal? Revenue, decimal? CompareRevenue);

/// <summary>Store-local hour of day (0–23) for <c>Month</c>.</summary>
public sealed record HourlySalesPoint(int Hour, int SalesCount, decimal Revenue);

/// <summary><paramref name="PaymentMethod"/> is the enum (a number in JSON; clients translate it).
/// <paramref name="FiscalType"/> is the camelCase fiscal payment kind (e.g. <c>pixDynamic</c>).</summary>
public sealed record PaymentMethodBreakdown(
    Guid PaymentId,
    PaymentMethodType PaymentMethod,
    string FiscalType,
    decimal Amount,
    decimal CompareAmount,
    int Count,
    decimal SharePercentage);

/// <summary>Line revenue (before sale-level discounts) and units per product category.</summary>
public sealed record CategoryBreakdown(
    Guid? CategoryId,
    string Name,
    string? Color,
    decimal Revenue,
    decimal CompareRevenue,
    decimal ItemsSold,
    decimal CompareItemsSold,
    decimal SharePercentage);

public sealed record TopProductRow(Guid ProductId, string Name, decimal Quantity, decimal Revenue);

/// <summary><paramref name="Status"/> is <c>outOfStock</c> or <c>lowStock</c>.</summary>
public sealed record StockAlertRow(
    Guid VariantId,
    Guid ProductId,
    string ProductName,
    string? VariantLabel,
    decimal Quantity,
    decimal MinQuantity,
    string Status);
