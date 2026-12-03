using System.Globalization;
using MediatR;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Dashboard.Queries.GetSalesDashboard;

/// <summary>
/// Reads both months flat (sales, lines, payments) and shapes everything in memory: no GroupBy is
/// sent to the provider, and every figure is derived from the same three row sets, so the KPIs and
/// the breakdowns can never disagree with each other.
/// </summary>
public sealed class GetSalesDashboardQueryHandler(
    ISalesDashboardReader reader,
    TimeProvider timeProvider,
    ILogger<GetSalesDashboardQueryHandler> logger)
    : IRequestHandler<GetSalesDashboardQuery, Result<SalesDashboardResponse>>
{
    private const int TopProductsCount = 5;
    private const int StockAlertsCount = 6;
    private const string Uncategorized = "—";

    public async Task<Result<SalesDashboardResponse>> Handle(
        GetSalesDashboardQuery query, CancellationToken cancellationToken)
    {
        var zoneId = query.TimeZone ?? GetSalesDashboardQuery.DefaultTimeZone;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone).DateTime);
        var thisMonth = FirstOfMonth(today);

        var month = query.Month is { } m ? FirstOfMonth(m) : thisMonth;
        var compareMonth = query.CompareMonth is { } c ? FirstOfMonth(c) : month.AddMonths(-1);

        if (month > thisMonth)
            return Error.Validation("dashboard.month_in_future", "The month shown cannot be in the future.");

        if (compareMonth == month)
            return Error.Validation("dashboard.compare_month_same", "The comparison month must differ from the month shown.");

        var inProgress = month == thisMonth;
        var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
        var cutOffDay = inProgress ? today.Day : daysInMonth;

        var current = await ReadPeriodAsync(month, zone, cancellationToken);
        var previous = await ReadPeriodAsync(compareMonth, zone, cancellationToken);
        var categories = await reader.GetCategoriesAsync(cancellationToken);
        var stock = await reader.GetStockAlertsAsync(StockAlertsCount, cancellationToken);

        // Like for like: while the month runs, the comparison stops at the same day of the month.
        var previousCut = previous.UpToDay(cutOffDay);

        var response = new SalesDashboardResponse(
            Month: Format(month),
            CompareMonth: Format(compareMonth),
            TimeZone: zoneId,
            IsMonthInProgress: inProgress,
            CutOffDay: cutOffDay,
            Current: Kpis(current),
            Previous: Kpis(previousCut),
            Daily: Daily(current, previous, month, compareMonth, inProgress ? today.Day : daysInMonth),
            ByHour: ByHour(current),
            ByPaymentMethod: ByPaymentMethod(current, previousCut),
            ByCategory: ByCategory(current, previousCut, categories),
            TopProducts: TopProducts(current),
            StockAlerts: [.. stock.Select(ToStockAlert)]);

        logger.LogInformation(
            "Sales dashboard built for {Month} vs {CompareMonth} ({TimeZone}): {Sales} sales, {CompareSales} compared.",
            response.Month, response.CompareMonth, zoneId, response.Current.SalesCount, response.Previous.SalesCount);

        return response;
    }

    private async Task<Period> ReadPeriodAsync(DateOnly month, TimeZoneInfo zone, CancellationToken ct)
    {
        var fromUtc = ToUtc(month, zone);
        var toUtc = ToUtc(month.AddMonths(1), zone);

        var sales = await reader.GetSalesAsync(fromUtc, toUtc, ct);
        var items = await reader.GetItemsAsync(fromUtc, toUtc, ct);
        var payments = await reader.GetPaymentsAsync(fromUtc, toUtc, ct);

        var localSales = sales
            .Select(s => new LocalSale(s, TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(s.SoldAtUtc, DateTimeKind.Utc), zone)))
            .ToList();

        return new Period(localSales, items, payments);
    }

    private static DashboardKpis Kpis(Period period)
    {
        var revenue = period.Sales.Sum(s => s.Row.TotalAmount);
        var count = period.Sales.Count;
        var cost = period.Items.Sum(i => i.CostPrice * i.Quantity);
        var received = period.Sales.Sum(s => s.Row.ReceivedAmount);
        var grossProfit = received - cost;

        return new DashboardKpis(
            Revenue: revenue,
            SalesCount: count,
            AverageTicket: count == 0 ? 0m : Math.Round(revenue / count, 2, MidpointRounding.AwayFromZero),
            ItemsSold: period.Items.Sum(i => i.Quantity),
            PaymentFees: revenue - received,
            PaymentFeesPassedOn: period.Sales.Sum(s => s.Row.PaymentSurcharge),
            GrossProfit: grossProfit,
            MarginPercentage: Percentage(grossProfit, revenue),
            Discounts: period.Sales.Sum(s => s.Row.Discounts),
            IdentifiedCustomers: period.Sales
                .Where(s => s.Row.CustomerId is not null)
                .Select(s => s.Row.CustomerId)
                .Distinct()
                .Count());
    }

    private static List<DailyRevenuePoint> Daily(
        Period current, Period previous, DateOnly month, DateOnly compareMonth, int lastCurrentDay)
    {
        var currentByDay = current.Sales.GroupBy(s => s.Local.Day).ToDictionary(g => g.Key, g => g.Sum(s => s.Row.TotalAmount));
        var previousByDay = previous.Sales.GroupBy(s => s.Local.Day).ToDictionary(g => g.Key, g => g.Sum(s => s.Row.TotalAmount));

        var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
        var daysInCompare = DateTime.DaysInMonth(compareMonth.Year, compareMonth.Month);

        return [.. Enumerable.Range(1, Math.Max(daysInMonth, daysInCompare))
            .Select(day => new DailyRevenuePoint(
                day,
                day <= lastCurrentDay ? currentByDay.GetValueOrDefault(day) : null,
                day <= daysInCompare ? previousByDay.GetValueOrDefault(day) : null))];
    }

    private static List<HourlySalesPoint> ByHour(Period period)
    {
        var byHour = period.Sales
            .GroupBy(s => s.Local.Hour)
            .ToDictionary(g => g.Key, g => (Count: g.Count(), Revenue: g.Sum(s => s.Row.TotalAmount)));

        return [.. Enumerable.Range(0, 24).Select(hour =>
        {
            var (count, revenue) = byHour.GetValueOrDefault(hour);
            return new HourlySalesPoint(hour, count, revenue);
        })];
    }

    private static List<PaymentMethodBreakdown> ByPaymentMethod(Period current, Period previous)
    {
        var total = current.Payments.Sum(p => p.Amount);
        var compareByMethod = previous.Payments
            .GroupBy(p => p.PaymentId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var names = current.Payments.Concat(previous.Payments)
            .GroupBy(p => p.PaymentId)
            .ToDictionary(g => g.Key, g => g.First());

        var currentByMethod = current.Payments
            .GroupBy(p => p.PaymentId)
            .ToDictionary(g => g.Key, g => (Amount: g.Sum(p => p.Amount), Count: g.Select(p => p.SaleId).Distinct().Count()));

        return [.. names.Keys
            .Select(id =>
            {
                var (amount, count) = currentByMethod.GetValueOrDefault(id);
                var method = names[id];
                return new PaymentMethodBreakdown(
                    id,
                    method.Method,
                    FiscalTypeName(method.FiscalCode),
                    amount,
                    compareByMethod.GetValueOrDefault(id),
                    count,
                    Percentage(amount, total));
            })
            .OrderByDescending(p => p.Amount)
            .ThenByDescending(p => p.CompareAmount)];
    }

    private static List<CategoryBreakdown> ByCategory(
        Period current, Period previous, IReadOnlyList<DashboardCategoryRow> categories)
    {
        var categoryById = categories.ToDictionary(c => c.Id);
        var total = current.Items.Sum(i => i.TotalPrice);

        var currentBy = Totals(current.Items);
        var previousBy = Totals(previous.Items);

        return [.. currentBy.Keys.Union(previousBy.Keys)
            .Select(key =>
            {
                var (revenue, items) = currentBy.GetValueOrDefault(key);
                var (compareRevenue, compareItems) = previousBy.GetValueOrDefault(key);
                var category = categoryById.GetValueOrDefault(key);

                return new CategoryBreakdown(
                    category?.Id,
                    category?.Name ?? Uncategorized,
                    category?.Color,
                    revenue,
                    compareRevenue,
                    items,
                    compareItems,
                    Percentage(revenue, total));
            })
            .OrderByDescending(c => c.Revenue)
            .ThenByDescending(c => c.CompareRevenue)];

        // A product whose category no longer resolves is reported as uncategorized (Guid.Empty key,
        // since a dictionary key cannot be null), not dropped.
        Dictionary<Guid, (decimal Revenue, decimal Items)> Totals(IEnumerable<DashboardItemRow> rows) => rows
            .GroupBy(i => i.CategoryId is { } id && categoryById.ContainsKey(id) ? id : Guid.Empty)
            .ToDictionary(g => g.Key, g => (g.Sum(i => i.TotalPrice), g.Sum(i => i.Quantity)));
    }

    private static List<TopProductRow> TopProducts(Period period) =>
    [
        .. period.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new TopProductRow(g.Key, g.First().ProductName, g.Sum(i => i.Quantity), g.Sum(i => i.TotalPrice)))
            .OrderByDescending(p => p.Revenue)
            .ThenByDescending(p => p.Quantity)
            .Take(TopProductsCount),
    ];

    private static StockAlertRow ToStockAlert(DashboardStockAlertRow row) => new(
        row.VariantId,
        row.ProductId,
        row.ProductName,
        string.IsNullOrWhiteSpace(row.VariantLabel) ? null : row.VariantLabel,
        row.Quantity,
        row.MinQuantity,
        row.Quantity <= 0 ? "outOfStock" : "lowStock");

    private static string FiscalTypeName(string code) =>
        int.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        && Enum.IsDefined(typeof(FiscalPaymentType), value)
            ? ApiNames.Of((FiscalPaymentType)value)
            : ApiNames.Of(FiscalPaymentType.Other);

    private static decimal Percentage(decimal part, decimal whole) =>
        whole == 0 ? 0m : Math.Round(part / whole * 100m, 1, MidpointRounding.AwayFromZero);

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private static string Format(DateOnly month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    private static DateTime ToUtc(DateOnly localDay, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeToUtc(localDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), zone);

    private sealed record LocalSale(DashboardSaleRow Row, DateTime Local);

    private sealed record Period(
        IReadOnlyList<LocalSale> Sales,
        IReadOnlyList<DashboardItemRow> Items,
        IReadOnlyList<DashboardPaymentRow> Payments)
    {
        /// <summary>The same period with only the sales made up to (and including) <paramref name="day"/>.</summary>
        public Period UpToDay(int day)
        {
            var kept = Sales.Where(s => s.Local.Day <= day).ToList();
            var ids = kept.Select(s => s.Row.Id).ToHashSet();

            return new Period(
                kept,
                [.. Items.Where(i => ids.Contains(i.SaleId))],
                [.. Payments.Where(p => ids.Contains(p.SaleId))]);
        }
    }
}
