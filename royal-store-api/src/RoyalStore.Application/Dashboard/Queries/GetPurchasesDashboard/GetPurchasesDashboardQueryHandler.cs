using System.Globalization;
using MediatR;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Dashboard.Queries.GetPurchasesDashboard;

/// <summary>
/// Reads both months flat (purchases, lines) and shapes everything in memory, so the KPIs and the
/// breakdowns always come from the same rows. Month rules match the sales dashboard.
/// </summary>
public sealed class GetPurchasesDashboardQueryHandler(
    IPurchasesDashboardReader reader,
    TimeProvider timeProvider,
    ILogger<GetPurchasesDashboardQueryHandler> logger)
    : IRequestHandler<GetPurchasesDashboardQuery, Result<PurchasesDashboardResponse>>
{
    private const int TopSuppliersCount = 5;
    private const int TopProductsCount = 5;
    private const int CostDecimals = 4;

    public async Task<Result<PurchasesDashboardResponse>> Handle(
        GetPurchasesDashboardQuery query, CancellationToken cancellationToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(query.TimeZone ?? GetPurchasesDashboardQuery.DefaultTimeZone);

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone).DateTime);
        var thisMonth = FirstOfMonth(today);

        var month = query.Month is { } m ? FirstOfMonth(m) : thisMonth;
        var compareMonth = query.CompareMonth is { } c ? FirstOfMonth(c) : month.AddMonths(-1);

        if (month > thisMonth)
            return Error.Validation("dashboard.month_in_future", "The month shown cannot be in the future.");

        if (compareMonth == month)
            return Error.Validation("dashboard.compare_month_same", "The comparison month must differ from the month shown.");

        var inProgress = month == thisMonth;
        var cutOffDay = inProgress ? today.Day : DateTime.DaysInMonth(month.Year, month.Month);

        var current = await ReadPeriodAsync(month, cancellationToken);
        var previous = (await ReadPeriodAsync(compareMonth, cancellationToken)).UpToDay(cutOffDay);
        var stock = await reader.GetStockOnHandAsync(cancellationToken);

        var response = new PurchasesDashboardResponse(
            Month: Format(month),
            CompareMonth: Format(compareMonth),
            IsMonthInProgress: inProgress,
            CutOffDay: cutOffDay,
            Current: Kpis(current),
            Previous: Kpis(previous),
            BySupplier: BySupplier(current, previous),
            TopProducts: TopProducts(current),
            Inventory: Inventory(stock));

        logger.LogInformation(
            "Purchases dashboard built for {Month} vs {CompareMonth}: {Purchases} purchases, {ComparePurchases} compared.",
            response.Month, response.CompareMonth, response.Current.PurchaseCount, response.Previous.PurchaseCount);

        return response;
    }

    private async Task<Period> ReadPeriodAsync(DateOnly month, CancellationToken ct)
    {
        var to = month.AddMonths(1);
        var purchases = await reader.GetReceivedPurchasesAsync(month, to, ct);
        var items = await reader.GetReceivedItemsAsync(month, to, ct);
        return new Period(purchases, items);
    }

    private static PurchaseKpis Kpis(Period period)
    {
        var total = period.Purchases.Sum(period.TotalOf);
        var count = period.Purchases.Count;

        return new PurchaseKpis(
            Total: total,
            PurchaseCount: count,
            AveragePurchase: count == 0 ? 0m : Money(total / count),
            ItemsQuantity: period.Items.Sum(i => i.Quantity),
            Freight: period.Purchases.Sum(p => p.Freight),
            Discount: period.Purchases.Sum(p => p.Discount),
            SupplierCount: period.Purchases
                .Where(p => p.SupplierId is not null)
                .Select(p => p.SupplierId)
                .Distinct()
                .Count());
    }

    private static List<SupplierPurchaseBreakdown> BySupplier(Period current, Period previous)
    {
        var total = current.Purchases.Sum(current.TotalOf);
        var currentBy = Totals(current);
        var previousBy = Totals(previous);

        // Guid.Empty stands for "no supplier": a dictionary key cannot be null.
        var names = current.Purchases.Concat(previous.Purchases)
            .GroupBy(p => p.SupplierId ?? Guid.Empty)
            .ToDictionary(g => g.Key, g => g.First().SupplierName);

        return [.. currentBy.Keys
            .Select(key =>
            {
                var (amount, count) = currentBy[key];
                return new SupplierPurchaseBreakdown(
                    key == Guid.Empty ? null : key,
                    key == Guid.Empty ? null : names.GetValueOrDefault(key),
                    amount,
                    previousBy.GetValueOrDefault(key).Total,
                    count,
                    Percentage(amount, total));
            })
            .OrderByDescending(s => s.Total)
            .ThenByDescending(s => s.CompareTotal)
            .Take(TopSuppliersCount)];

        static Dictionary<Guid, (decimal Total, int Count)> Totals(Period period) => period.Purchases
            .GroupBy(p => p.SupplierId ?? Guid.Empty)
            .ToDictionary(g => g.Key, g => (g.Sum(period.TotalOf), g.Count()));
    }

    private static List<TopPurchasedProductRow> TopProducts(Period period) =>
    [
        .. period.Items
            .GroupBy(i => i.ProductId)
            .Select(g =>
            {
                var quantity = g.Sum(i => i.Quantity);
                var landed = quantity == 0
                    ? 0m
                    : Math.Round(g.Sum(i => i.Quantity * i.LandedUnitCost) / quantity, CostDecimals, MidpointRounding.AwayFromZero);
                return new TopPurchasedProductRow(g.Key, g.First().ProductName, quantity, g.Sum(LineTotal), landed);
            })
            .OrderByDescending(p => p.Total)
            .ThenByDescending(p => p.Quantity)
            .Take(TopProductsCount),
    ];

    private static InventoryValueSummary Inventory(IReadOnlyList<DashboardStockValueRow> stock) => new(
        Value: Money(stock.Sum(s => s.Quantity * s.AverageCost)),
        Units: stock.Sum(s => s.Quantity),
        Products: stock.Count);

    private static decimal LineTotal(DashboardPurchaseItemRow item) => Money(item.Quantity * item.UnitCost);

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static decimal Percentage(decimal part, decimal whole) =>
        whole == 0 ? 0m : Math.Round(part / whole * 100m, 1, MidpointRounding.AwayFromZero);

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private static string Format(DateOnly month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    private sealed class Period(IReadOnlyList<DashboardPurchaseRow> purchases, IReadOnlyList<DashboardPurchaseItemRow> items)
    {
        private readonly Dictionary<Guid, decimal> _subtotals = items
            .GroupBy(i => i.PurchaseId)
            .ToDictionary(g => g.Key, g => g.Sum(LineTotal));

        public IReadOnlyList<DashboardPurchaseRow> Purchases { get; } = purchases;
        public IReadOnlyList<DashboardPurchaseItemRow> Items { get; } = items;

        /// <summary>Items + freight − discount, as the purchase itself computes it.</summary>
        public decimal TotalOf(DashboardPurchaseRow purchase) =>
            _subtotals.GetValueOrDefault(purchase.Id) + purchase.Freight - purchase.Discount;

        /// <summary>The same period with only the purchases dated up to (and including) <paramref name="day"/>.</summary>
        public Period UpToDay(int day)
        {
            var kept = Purchases.Where(p => p.PurchaseDate.Day <= day).ToList();
            var ids = kept.Select(p => p.Id).ToHashSet();
            return new Period(kept, [.. Items.Where(i => ids.Contains(i.PurchaseId))]);
        }
    }
}
