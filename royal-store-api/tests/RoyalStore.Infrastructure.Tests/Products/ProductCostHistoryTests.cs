using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products.Queries.GetProductCostHistory;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Inventory;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Products;

/// <summary>074 phase 4: a product's cost history folds each purchase's lines into one point.</summary>
public sealed class ProductCostHistoryTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Each_purchase_is_one_point_with_the_average_before_and_after_it()
    {
        var product = NewProduct();
        var purchase = Guid.NewGuid();
        var cancelled = Guid.NewGuid();

        // Newest first, as the repository returns them; the two lines of a purchase come in any order.
        StockMovementRow[] rows =
        [
            Row(StockMovementType.PurchaseCancellation, -4m, 130m, 115m, 100m, Start.AddDays(3), cancelled, 8),
            Row(StockMovementType.PurchaseEntry, 4m, 130m, 100m, 115m, Start.AddDays(2), cancelled, 8),
            Row(StockMovementType.PurchaseEntry, 5m, 120m, 110m, 112m, Start.AddDays(1), purchase, 7),
            Row(StockMovementType.PurchaseEntry, 10m, 120m, 100m, 110m, Start.AddDays(1), purchase, 7),
            Row(StockMovementType.OpeningBalance, 10m, 100m, 100m, 100m, Start, null, null),
        ];

        var result = await Handler(product, rows).Handle(new GetProductCostHistoryQuery(product.Id), CancellationToken.None);

        var history = result.Value;
        Assert.Equal(100m, history.AverageCost);
        Assert.Equal(4, history.Points.Count);
        Assert.Equal(["opening-balance", "purchase-entry", "purchase-entry", "purchase-cancellation"],
            history.Points.Select(p => p.Kind));

        var received = history.Points[1];
        Assert.Equal(7, received.PurchaseNumber);
        Assert.Equal(15m, received.Quantity);
        Assert.Equal(120m, received.UnitCost);
        Assert.Equal(100m, received.AverageCostBefore);
        Assert.Equal(112m, received.AverageCostAfter);

        var reversal = history.Points[3];
        Assert.Equal(-4m, reversal.Quantity);
        Assert.Equal(115m, reversal.AverageCostBefore);
        Assert.Equal(100m, reversal.AverageCostAfter);
    }

    [Fact]
    public async Task An_unknown_product_is_not_found()
    {
        var handler = new GetProductCostHistoryQueryHandler(
            Fake<IProductRepository>(("GetByIdAsync", _ => Task.FromResult<Product?>(null))),
            Fake<IStockMovementRepository>());

        var result = await handler.Handle(new GetProductCostHistoryQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal("product.not_found", result.Error.Code);
    }

    private static GetProductCostHistoryQueryHandler Handler(Product product, StockMovementRow[] rows) => new(
        Fake<IProductRepository>(("GetByIdAsync", _ => Task.FromResult<Product?>(product))),
        Fake<IStockMovementRepository>(("GetCostHistoryAsync", _ => Task.FromResult<IReadOnlyList<StockMovementRow>>(rows))));

    private static StockMovementRow Row(StockMovementType type, decimal quantity, decimal unitCost, decimal before,
        decimal after, DateTimeOffset at, Guid? sourceId, int? number) =>
        new(Guid.NewGuid(), Guid.NewGuid(), type, quantity, unitCost, null, before, after, sourceId, number, null, at, "test");

    private static Product NewProduct()
    {
        var priceList = PriceList.Create(TenantId, "Varejo").Value;
        Assert.True(priceList.MarkAsDefault(productsWithoutPrice: 0).IsSuccess);

        return Product.CreateProduct(
            TenantId, Guid.NewGuid(), "Camiseta", "CAM-01", true,
            [new ProductPriceInput(priceList.Id, 200m, null)], [priceList],
            100m, null, "UN", "61091000", null, "0",
            null, null, null, null, null,
            null, overrideTaxProfile: false, null, null, null, null, null).Value;
    }
}
