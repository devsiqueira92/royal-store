using Microsoft.Extensions.Logging.Abstractions;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Dashboard.Queries.GetPurchasesDashboard;

namespace RoyalStore.Infrastructure.Tests.Dashboard;

/// <summary>074 phase 4: purchases dashboard period maths and aggregation, against an in-memory reader.</summary>
public sealed class GetPurchasesDashboardQueryHandlerTests
{
    // 2026-12-17 10:00 in São Paulo (UTC-3).
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 13, 0, 0, TimeSpan.Zero);

    private static readonly Guid Acme = Guid.NewGuid();
    private static readonly Guid Shirt = Guid.NewGuid();
    private static readonly Guid Shoe = Guid.NewGuid();

    [Fact]
    public async Task Running_month_is_compared_with_the_same_days_of_the_previous_month()
    {
        var reader = new FakeReader();
        var first = reader.Purchase(new DateOnly(2026, 12, 2), Acme, "Acme", freight: 10m, discount: 5m);
        reader.Item(first, Shirt, "Camiseta", quantity: 10m, unitCost: 20m, landed: 20.5m);
        var second = reader.Purchase(new DateOnly(2026, 12, 17), null, null);
        reader.Item(second, Shoe, "Tênis", quantity: 2m, unitCost: 50m, landed: 50m);
        var older = reader.Purchase(new DateOnly(2026, 11, 3), Acme, "Acme");
        reader.Item(older, Shirt, "Camiseta", quantity: 1m, unitCost: 40m, landed: 40m);
        var late = reader.Purchase(new DateOnly(2026, 11, 20), Acme, "Acme"); // after the cut-off day
        reader.Item(late, Shirt, "Camiseta", quantity: 1m, unitCost: 999m, landed: 999m);

        var dashboard = (await Handler(reader).Handle(new GetPurchasesDashboardQuery(), CancellationToken.None)).Value;

        Assert.Equal("2026-12", dashboard.Month);
        Assert.Equal("2026-11", dashboard.CompareMonth);
        Assert.True(dashboard.IsMonthInProgress);
        Assert.Equal(17, dashboard.CutOffDay);
        Assert.Equal(305m, dashboard.Current.Total); // 200 + 10 − 5, then 100
        Assert.Equal(2, dashboard.Current.PurchaseCount);
        Assert.Equal(152.5m, dashboard.Current.AveragePurchase);
        Assert.Equal(12m, dashboard.Current.ItemsQuantity);
        Assert.Equal(1, dashboard.Current.SupplierCount);
        Assert.Equal(40m, dashboard.Previous.Total);

        var acme = dashboard.BySupplier[0];
        Assert.Equal(Acme, acme.SupplierId);
        Assert.Equal(205m, acme.Total);
        Assert.Equal(40m, acme.CompareTotal);
        Assert.Equal(67.2m, acme.SharePercentage);
        Assert.Null(dashboard.BySupplier[1].SupplierId);

        var shirt = dashboard.TopProducts[0];
        Assert.Equal(Shirt, shirt.ProductId);
        Assert.Equal(200m, shirt.Total);
        Assert.Equal(20.5m, shirt.AverageLandedCost);
    }

    [Fact]
    public async Task Inventory_is_valued_at_the_average_cost_and_a_future_month_is_refused()
    {
        var reader = new FakeReader();
        reader.Stock.Add(new DashboardStockValueRow(Shirt, 10m, 12.5m));
        reader.Stock.Add(new DashboardStockValueRow(Shoe, 3m, 40m));

        var dashboard = (await Handler(reader).Handle(
            new GetPurchasesDashboardQuery(new DateOnly(2026, 10, 1)), CancellationToken.None)).Value;

        Assert.False(dashboard.IsMonthInProgress);
        Assert.Equal(31, dashboard.CutOffDay);
        Assert.Equal(245m, dashboard.Inventory.Value);
        Assert.Equal(13m, dashboard.Inventory.Units);
        Assert.Equal(2, dashboard.Inventory.Products);
        Assert.Equal(0m, dashboard.Current.AveragePurchase);

        var future = await Handler(reader).Handle(
            new GetPurchasesDashboardQuery(new DateOnly(2027, 1, 1)), CancellationToken.None);
        Assert.Equal("dashboard.month_in_future", future.Error.Code);
    }

    private static GetPurchasesDashboardQueryHandler Handler(FakeReader reader) =>
        new(reader, new FixedTimeProvider(Now), NullLogger<GetPurchasesDashboardQueryHandler>.Instance);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeReader : IPurchasesDashboardReader
    {
        private readonly List<DashboardPurchaseRow> _purchases = [];
        private readonly List<DashboardPurchaseItemRow> _items = [];

        public List<DashboardStockValueRow> Stock { get; } = [];

        public Guid Purchase(DateOnly date, Guid? supplierId, string? supplierName, decimal freight = 0m, decimal discount = 0m)
        {
            var id = Guid.NewGuid();
            _purchases.Add(new DashboardPurchaseRow(id, date, supplierId, supplierName, freight, discount));
            return id;
        }

        public void Item(Guid purchaseId, Guid productId, string name, decimal quantity, decimal unitCost, decimal landed) =>
            _items.Add(new DashboardPurchaseItemRow(purchaseId, productId, name, quantity, unitCost, landed));

        public Task<IReadOnlyList<DashboardPurchaseRow>> GetReceivedPurchasesAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DashboardPurchaseRow>>(
                [.. _purchases.Where(p => p.PurchaseDate >= fromDate && p.PurchaseDate < toDate)]);

        public Task<IReadOnlyList<DashboardPurchaseItemRow>> GetReceivedItemsAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct = default)
        {
            var ids = _purchases.Where(p => p.PurchaseDate >= fromDate && p.PurchaseDate < toDate).Select(p => p.Id).ToHashSet();
            return Task.FromResult<IReadOnlyList<DashboardPurchaseItemRow>>([.. _items.Where(i => ids.Contains(i.PurchaseId))]);
        }

        public Task<IReadOnlyList<DashboardStockValueRow>> GetStockOnHandAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DashboardStockValueRow>>(Stock);
    }
}
