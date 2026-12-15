using Microsoft.Extensions.Logging.Abstractions;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Dashboard.Queries.GetSalesDashboard;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Infrastructure.Tests.Dashboard;

/// <summary>Period maths and aggregation of the sales dashboard (069), against an in-memory reader.</summary>
public sealed class GetSalesDashboardQueryHandlerTests
{
    // 2026-11-15 10:00 in São Paulo (UTC-3).
    private static readonly DateTimeOffset Now = new(2026, 11, 15, 13, 0, 0, TimeSpan.Zero);

    private static readonly Guid Pix = Guid.NewGuid();
    private static readonly Guid Cash = Guid.NewGuid();
    private static readonly Guid Shirts = Guid.NewGuid();
    private static readonly Guid Shoes = Guid.NewGuid();

    [Fact]
    public async Task Running_month_is_compared_with_the_same_days_of_the_previous_month()
    {
        var reader = new FakeReader();
        reader.Sale(Utc(2026, 11, 2, 15), 100m);
        reader.Sale(Utc(2026, 11, 15, 12), 50m);
        reader.Sale(Utc(2026, 10, 3, 15), 80m);
        reader.Sale(Utc(2026, 10, 20, 15), 200m); // after the cut-off day: daily chart only

        var result = await Handler(reader).Handle(new GetSalesDashboardQuery(), CancellationToken.None);

        var dashboard = result.Value;
        Assert.Equal("2026-11", dashboard.Month);
        Assert.Equal("2026-10", dashboard.CompareMonth);
        Assert.True(dashboard.IsMonthInProgress);
        Assert.Equal(15, dashboard.CutOffDay);
        Assert.Equal(150m, dashboard.Current.Revenue);
        Assert.Equal(2, dashboard.Current.SalesCount);
        Assert.Equal(75m, dashboard.Current.AverageTicket);
        Assert.Equal(80m, dashboard.Previous.Revenue);

        Assert.Equal(31, dashboard.Daily.Count); // October is longer than November
        Assert.Equal(50m, dashboard.Daily[14].Revenue);
        Assert.Null(dashboard.Daily[15].Revenue); // day 16 has not happened yet
        Assert.Equal(200m, dashboard.Daily[19].CompareRevenue);
        Assert.Null(dashboard.Daily[30].Revenue); // there is no 31 November
    }

    [Fact]
    public async Task Months_are_cut_in_the_store_time_zone_not_in_utc()
    {
        var reader = new FakeReader();
        // 01/11 01:30 UTC is still 31/10 22:30 in São Paulo.
        reader.Sale(new DateTime(2026, 11, 1, 1, 30, 0, DateTimeKind.Utc), 40m);

        var result = await Handler(reader).Handle(
            new GetSalesDashboardQuery(new DateOnly(2026, 10, 1), new DateOnly(2026, 9, 1)), CancellationToken.None);

        Assert.Equal(40m, result.Value.Current.Revenue);
        Assert.False(result.Value.IsMonthInProgress);
        Assert.Equal(31, result.Value.CutOffDay);
        Assert.Equal(1, result.Value.ByHour[22].SalesCount);
    }

    [Fact]
    public async Task Breakdowns_split_payments_categories_and_products()
    {
        var reader = new FakeReader();
        var first = reader.Sale(Utc(2026, 11, 5, 15), 150m, discounts: 10m, customer: Guid.NewGuid());
        reader.Item(first, "Camiseta", Shirts, quantity: 2, total: 100m, cost: 20m);
        reader.Item(first, "Tênis", Shoes, quantity: 1, total: 60m, cost: 30m);
        reader.Payment(first, Pix, PaymentMethodType.PixDynamic, "17", 100m);
        reader.Payment(first, Cash, PaymentMethodType.Cash, "01", 50m);

        var second = reader.Sale(Utc(2026, 11, 6, 15), 50m);
        reader.Item(second, "Brinde", categoryId: null, quantity: 1, total: 50m, cost: 10m);
        reader.Payment(second, Pix, PaymentMethodType.PixDynamic, "17", 50m);

        var dashboard = (await Handler(reader).Handle(new GetSalesDashboardQuery(), CancellationToken.None)).Value;

        Assert.Equal(4m, dashboard.Current.ItemsSold);
        Assert.Equal(200m - 80m, dashboard.Current.GrossProfit); // cost = 2×20 + 30 + 10
        Assert.Equal(60m, dashboard.Current.MarginPercentage);
        Assert.Equal(10m, dashboard.Current.Discounts);
        Assert.Equal(1, dashboard.Current.IdentifiedCustomers);

        var pix = dashboard.ByPaymentMethod[0];
        Assert.Equal(PaymentMethodType.PixDynamic, pix.PaymentMethod);
        Assert.Equal("pixDynamic", pix.FiscalType);
        Assert.Equal(150m, pix.Amount);
        Assert.Equal(2, pix.Count);
        Assert.Equal(75m, pix.SharePercentage);
        Assert.Equal("cash", dashboard.ByPaymentMethod[1].FiscalType);

        Assert.Equal(["Camisetas", "Tênis", "—"], dashboard.ByCategory.Select(c => c.Name));
        Assert.Equal(2m, dashboard.ByCategory[0].ItemsSold);
        Assert.Null(dashboard.ByCategory[2].CategoryId);

        Assert.Equal("Camiseta", dashboard.TopProducts[0].Name);
        Assert.Equal(3, dashboard.TopProducts.Count);
    }

    [Fact]
    public async Task Payment_fees_are_taken_from_the_profit_but_not_from_the_revenue()
    {
        var reader = new FakeReader();
        var storePaysFees = reader.Sale(Utc(2026, 11, 5, 15), 100m, received: 94.50m);
        reader.Item(storePaysFees, "Camiseta", Shirts, quantity: 1, total: 100m, cost: 60m);
        var customerPaysFees = reader.Sale(Utc(2026, 11, 6, 15), 105.79m, received: 100m, surcharge: 5.79m);
        reader.Item(customerPaysFees, "Camiseta", Shirts, quantity: 1, total: 100m, cost: 60m);
        var lastMonth = reader.Sale(Utc(2026, 10, 5, 15), 100m, received: 90m);
        reader.Item(lastMonth, "Camiseta", Shirts, quantity: 1, total: 100m, cost: 60m);

        var dashboard = (await Handler(reader).Handle(new GetSalesDashboardQuery(), CancellationToken.None)).Value;

        Assert.Equal(205.79m, dashboard.Current.Revenue);
        Assert.Equal(34.50m + 40m, dashboard.Current.GrossProfit);
        Assert.Equal(36.2m, dashboard.Current.MarginPercentage); // 74.50 / 205.79
        Assert.Equal(5.50m + 5.79m, dashboard.Current.PaymentFees);
        Assert.Equal(5.79m, dashboard.Current.PaymentFeesPassedOn);
        Assert.Equal(30m, dashboard.Previous.GrossProfit);
        Assert.Equal((10m, 0m), (dashboard.Previous.PaymentFees, dashboard.Previous.PaymentFeesPassedOn));
    }

    [Fact]
    public async Task A_future_month_is_rejected()
    {
        var result = await Handler(new FakeReader()).Handle(
            new GetSalesDashboardQuery(new DateOnly(2026, 12, 1)), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("dashboard.month_in_future", result.Error.Code);
    }

    [Fact]
    public async Task Stock_alerts_flag_empty_variants_as_out_of_stock()
    {
        var reader = new FakeReader();
        reader.StockAlerts.Add(new DashboardStockAlertRow(Guid.NewGuid(), Guid.NewGuid(), "Boné", "", 0m, 3m));
        reader.StockAlerts.Add(new DashboardStockAlertRow(Guid.NewGuid(), Guid.NewGuid(), "Meia", "M", 2m, 5m));

        var dashboard = (await Handler(reader).Handle(new GetSalesDashboardQuery(), CancellationToken.None)).Value;

        Assert.Equal("outOfStock", dashboard.StockAlerts[0].Status);
        Assert.Null(dashboard.StockAlerts[0].VariantLabel);
        Assert.Equal("lowStock", dashboard.StockAlerts[1].Status);
    }

    private static GetSalesDashboardQueryHandler Handler(FakeReader reader) =>
        new(reader, new FixedTimeProvider(Now), NullLogger<GetSalesDashboardQueryHandler>.Instance);

    /// <summary>A São Paulo wall-clock time, as UTC.</summary>
    private static DateTime Utc(int year, int month, int day, int hour) =>
        new DateTime(year, month, day, hour, 0, 0, DateTimeKind.Utc).AddHours(3);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeReader : ISalesDashboardReader
    {
        private readonly List<DashboardSaleRow> _sales = [];
        private readonly List<DashboardItemRow> _items = [];
        private readonly List<DashboardPaymentRow> _payments = [];

        public List<DashboardStockAlertRow> StockAlerts { get; } = [];

        public Guid Sale(DateTime soldAtUtc, decimal total, decimal discounts = 0m, Guid? customer = null,
            decimal? received = null, decimal surcharge = 0m)
        {
            var id = Guid.NewGuid();
            _sales.Add(new DashboardSaleRow(id, soldAtUtc, total, received ?? total, surcharge, discounts, customer));
            return id;
        }

        public void Item(Guid saleId, string name, Guid? categoryId, decimal quantity, decimal total, decimal cost) =>
            _items.Add(new DashboardItemRow(saleId, Guid.NewGuid(), name, categoryId, quantity, total, cost));

        public void Payment(Guid saleId, Guid paymentId, PaymentMethodType method, string code, decimal amount) =>
            _payments.Add(new DashboardPaymentRow(saleId, paymentId, method, code, amount));

        public Task<IReadOnlyList<DashboardSaleRow>> GetSalesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DashboardSaleRow>>([.. _sales.Where(s => s.SoldAtUtc >= fromUtc && s.SoldAtUtc < toUtc)]);

        public Task<IReadOnlyList<DashboardItemRow>> GetItemsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        {
            var ids = InWindow(fromUtc, toUtc);
            return Task.FromResult<IReadOnlyList<DashboardItemRow>>([.. _items.Where(i => ids.Contains(i.SaleId))]);
        }

        public Task<IReadOnlyList<DashboardPaymentRow>> GetPaymentsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        {
            var ids = InWindow(fromUtc, toUtc);
            return Task.FromResult<IReadOnlyList<DashboardPaymentRow>>([.. _payments.Where(p => ids.Contains(p.SaleId))]);
        }

        public Task<IReadOnlyList<DashboardCategoryRow>> GetCategoriesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DashboardCategoryRow>>(
            [
                new DashboardCategoryRow(Shirts, "Camisetas", "#047857"),
                new DashboardCategoryRow(Shoes, "Tênis", null),
            ]);

        public Task<IReadOnlyList<DashboardStockAlertRow>> GetStockAlertsAsync(int take, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DashboardStockAlertRow>>([.. StockAlerts.Take(take)]);

        public Task<IReadOnlyList<DashboardStagnantProductRow>> GetStagnantProductsAsync(DateTime sinceUtc, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DashboardStagnantProductRow>>([]);

        private HashSet<Guid> InWindow(DateTime fromUtc, DateTime toUtc) =>
            [.. _sales.Where(s => s.SoldAtUtc >= fromUtc && s.SoldAtUtc < toUtc).Select(s => s.Id)];
    }
}
