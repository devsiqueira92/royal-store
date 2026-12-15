using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Dashboard.Queries.GetStagnantProducts;

namespace RoyalStore.Infrastructure.Tests.Dashboard;

/// <summary>Ranking, totals and day counts of the stagnant products card, against an in-memory reader.</summary>
public sealed class GetStagnantProductsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Ranks_by_stock_value_and_totals_every_product()
    {
        var reader = new FakeReader(
            Row("Cheap", stock: 10m, cost: 1m, lastSold: Now.UtcDateTime.AddDays(-40)),
            Row("Pricey", stock: 2m, cost: 100m, lastSold: null, created: Now.AddDays(-90)),
            Row("Middle", stock: 5m, cost: 10m, lastSold: Now.UtcDateTime.AddDays(-31)));

        var result = await Handler(reader).Handle(new GetStagnantProductsQuery(Days: 30, Take: 2), CancellationToken.None);

        var response = result.Value;
        Assert.Equal(30, response.Days);
        Assert.Equal(3, response.TotalCount);
        Assert.Equal(260m, response.TotalStockValue);
        Assert.Equal(["Pricey", "Middle"], response.Items.Select(i => i.ProductName));
        Assert.Equal(90, response.Items[0].DaysWithoutSale); // never sold: counted from creation
        Assert.Null(response.Items[0].LastSoldAt);
        Assert.Equal(31, response.Items[1].DaysWithoutSale);
        Assert.Equal(Now.UtcDateTime.AddDays(-30), reader.Since);
    }

    [Fact]
    public async Task Clamps_the_window_to_the_supported_range()
    {
        var reader = new FakeReader();

        var result = await Handler(reader).Handle(new GetStagnantProductsQuery(Days: 1), CancellationToken.None);

        Assert.Equal(GetStagnantProductsQuery.MinDays, result.Value.Days);
        Assert.Equal(0, result.Value.TotalCount);
        Assert.Empty(result.Value.Items);
    }

    private static GetStagnantProductsQueryHandler Handler(FakeReader reader) =>
        new(reader, new FixedTimeProvider(Now));

    private static DashboardStagnantProductRow Row(
        string name, decimal stock, decimal cost, DateTime? lastSold, DateTimeOffset? created = null) =>
        new(Guid.NewGuid(), name, stock, cost, lastSold, created ?? Now.AddDays(-365));

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeReader(params DashboardStagnantProductRow[] rows) : ISalesDashboardReader
    {
        public DateTime? Since { get; private set; }

        public Task<IReadOnlyList<DashboardStagnantProductRow>> GetStagnantProductsAsync(DateTime sinceUtc, CancellationToken ct = default)
        {
            Since = sinceUtc;
            return Task.FromResult<IReadOnlyList<DashboardStagnantProductRow>>(rows);
        }

        public Task<IReadOnlyList<DashboardSaleRow>> GetSalesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<DashboardItemRow>> GetItemsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<DashboardPaymentRow>> GetPaymentsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<DashboardCategoryRow>> GetCategoriesAsync(CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<DashboardStockAlertRow>> GetStockAlertsAsync(int take, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }
}
