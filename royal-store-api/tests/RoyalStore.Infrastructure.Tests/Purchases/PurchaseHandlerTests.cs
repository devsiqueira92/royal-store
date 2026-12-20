using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Purchases.Commands.CancelPurchase;
using RoyalStore.Application.Purchases.Commands.DeletePurchase;
using RoyalStore.Application.Purchases.Commands.ReceivePurchase;
using RoyalStore.Application.Purchases.Commands.UpdatePurchase;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Inventory;
using RoyalStore.Domain.Purchases;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Purchases;

/// <summary>074: receiving and cancelling a purchase move stock and cost through the products, with one
/// movement per item; a draft's items follow the list sent.</summary>
public sealed class PurchaseHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 12, 17);

    private readonly List<StockMovement> _movements = [];
    private readonly List<PurchaseItem> _addedItems = [];
    private readonly List<PurchaseItem> _removedItems = [];
    private bool _removed;

    [Fact]
    public async Task Receiving_moves_stock_and_cost_and_records_one_movement_per_item()
    {
        var product = NewProduct(cost: 100m, ("P", 10m), ("M", 0m));
        var purchase = NewPurchase(freight: 0m, (product, "P", 10m, 120m), (product, "M", 5m, 120m));

        var result = await ReceiveHandler(purchase, product).Handle(
            new ReceivePurchaseCommand(purchase.Id, purchase.Version), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        Assert.Equal("received", result.Value.Status);
        Assert.Equal(20m, Stock(product, "P"));
        Assert.Equal(5m, Stock(product, "M"));
        // 10 at 100, then 10 at 120 → 110; then 5 at 120 over 20 → 112.
        Assert.Equal(112m, product.BaseCostPrice);
        Assert.Equal(2, _movements.Count);
        Assert.All(_movements, m => Assert.Equal(StockMovementType.PurchaseEntry, m.Type));
    }

    [Fact]
    public async Task Receiving_a_stale_purchase_changes_nothing()
    {
        var product = NewProduct(cost: 100m, ("P", 10m));
        var purchase = NewPurchase(freight: 0m, (product, "P", 10m, 120m));

        var result = await ReceiveHandler(purchase, product).Handle(
            new ReceivePurchaseCommand(purchase.Id, purchase.Version - 1), CancellationToken.None);

        Assert.Equal(PurchaseErrors.Stale.Code, result.Error.Code);
        Assert.Equal(PurchaseStatus.Draft, purchase.Status);
        Assert.Equal(100m, product.BaseCostPrice);
    }

    [Fact]
    public async Task Receiving_a_product_deleted_since_is_refused()
    {
        var product = NewProduct(cost: 100m, ("P", 10m));
        var purchase = NewPurchase(freight: 0m, (product, "P", 10m, 120m));

        var result = await ReceiveHandler(purchase).Handle(
            new ReceivePurchaseCommand(purchase.Id, purchase.Version), CancellationToken.None);

        Assert.Equal("purchase.product_missing", result.Error.Code);
        Assert.Empty(_movements);
    }

    [Fact]
    public async Task Cancelling_a_received_purchase_restores_stock_and_cost()
    {
        var product = NewProduct(cost: 100m, ("P", 10m));
        var purchase = NewPurchase(freight: 0m, (product, "P", 10m, 120m));
        Assert.True((await ReceiveHandler(purchase, product).Handle(
            new ReceivePurchaseCommand(purchase.Id, purchase.Version), CancellationToken.None)).IsSuccess);

        var result = await CancelHandler(purchase, product).Handle(
            new CancelPurchaseCommand(purchase.Id, purchase.Version), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        Assert.Equal("cancelled", result.Value.Status);
        Assert.Equal(10m, Stock(product, "P"));
        Assert.Equal(100m, product.BaseCostPrice);
        Assert.Equal(StockMovementType.PurchaseCancellation, _movements[^1].Type);
    }

    [Fact]
    public async Task Cancelling_when_the_units_were_sold_is_refused()
    {
        var product = NewProduct(cost: 100m, ("P", 10m));
        var purchase = NewPurchase(freight: 0m, (product, "P", 10m, 120m));
        Assert.True((await ReceiveHandler(purchase, product).Handle(
            new ReceivePurchaseCommand(purchase.Id, purchase.Version), CancellationToken.None)).IsSuccess);
        Assert.True(product.DecreaseVariantStock(Variant(product, "P"), 15m).IsSuccess);

        var result = await CancelHandler(purchase, product).Handle(
            new CancelPurchaseCommand(purchase.Id, purchase.Version), CancellationToken.None);

        Assert.Equal("purchase.insufficient_stock_to_cancel", result.Error.Code);
        Assert.Equal(PurchaseStatus.Received, purchase.Status);
    }

    [Fact]
    public async Task Cancelling_a_draft_moves_nothing()
    {
        var product = NewProduct(cost: 100m, ("P", 10m));
        var purchase = NewPurchase(freight: 0m, (product, "P", 10m, 120m));

        var result = await CancelHandler(purchase, product).Handle(
            new CancelPurchaseCommand(purchase.Id, purchase.Version), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(_movements);
        Assert.Equal(10m, Stock(product, "P"));
    }

    [Fact]
    public async Task Updating_a_draft_makes_its_items_the_list_sent()
    {
        var product = NewProduct(cost: 100m, ("P", 0m), ("M", 0m), ("G", 0m));
        var purchase = NewPurchase(freight: 0m, (product, "P", 1m, 10m), (product, "M", 1m, 10m));

        var handler = new UpdatePurchaseCommandHandler(
            PurchaseRepository(purchase),
            Fake<IProductRepository>(("GetForPurchaseAsync", _ => Task.FromResult<IReadOnlyList<Product>>([product]))),
            Fake<ISupplierRepository>(),
            Fake<IUnitOfWork>());

        var result = await handler.Handle(new UpdatePurchaseCommand(purchase.Id, purchase.Version, null, Today, null,
            0m, 0m, null,
            [new PurchaseItemInput(Variant(product, "M"), 3m, 12m), new PurchaseItemInput(Variant(product, "G"), 2m, 9m)]),
            CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        Assert.Equal(["G", "M"], purchase.Items.Select(i => Size(product, i.VariantId)).Order());
        Assert.Equal(3m, purchase.Items.Single(i => i.VariantId == Variant(product, "M")).Quantity);
        Assert.Equal(Variant(product, "G"), Assert.Single(_addedItems).VariantId);
        Assert.Equal(Variant(product, "P"), Assert.Single(_removedItems).VariantId);
    }

    [Fact]
    public async Task A_received_purchase_cannot_be_deleted()
    {
        var product = NewProduct(cost: 100m, ("P", 10m));
        var purchase = NewPurchase(freight: 0m, (product, "P", 10m, 120m));
        Assert.True(purchase.Receive(DateTimeOffset.UtcNow).IsSuccess);

        var result = await new DeletePurchaseCommandHandler(PurchaseRepository(purchase), Fake<IUnitOfWork>())
            .Handle(new DeletePurchaseCommand(purchase.Id), CancellationToken.None);

        Assert.Equal("purchase.not_draft", result.Error.Code);
        Assert.False(_removed);
    }

    // ---------------------------------------------------------------- helpers

    private ReceivePurchaseCommandHandler ReceiveHandler(Purchase purchase, params Product[] products) =>
        new(PurchaseRepository(purchase), ProductRepository(products), MovementRepository(),
            Fake<ISupplierRepository>(), Fake<IUnitOfWork>());

    private CancelPurchaseCommandHandler CancelHandler(Purchase purchase, params Product[] products) =>
        new(PurchaseRepository(purchase), ProductRepository(products), MovementRepository(),
            Fake<ISupplierRepository>(), Fake<IUnitOfWork>());

    private IPurchaseRepository PurchaseRepository(Purchase purchase) => Fake<IPurchaseRepository>(
        ("GetByIdAsync", _ => Task.FromResult<Purchase?>(purchase)),
        ("AddItemAsync", a => { _addedItems.Add((PurchaseItem)a[0]!); return Task.CompletedTask; }),
        ("RemoveItem", a => { _removedItems.Add((PurchaseItem)a[0]!); return null; }),
        ("Remove", _ => { _removed = true; return null; }));

    private static IProductRepository ProductRepository(Product[] products) => Fake<IProductRepository>(
        ("GetForStockAsync", _ => Task.FromResult<IReadOnlyList<Product>>(products)));

    private IStockMovementRepository MovementRepository() => Fake<IStockMovementRepository>(
        ("AddRangeAsync", a => { _movements.AddRange((IEnumerable<StockMovement>)a[0]!); return Task.CompletedTask; }),
        ("GetBySourceAsync", a => Task.FromResult<IReadOnlyList<StockMovement>>(
            _movements.Where(m => m.SourceId == (Guid)a[0]! && m.Type == (StockMovementType)a[1]!).ToList())));

    private static Purchase NewPurchase(decimal freight,
        params (Product Product, string Size, decimal Quantity, decimal UnitCost)[] items)
    {
        var purchase = Purchase.Create(TenantId, 1, null, Today, null, freight, 0m, null).Value;
        foreach (var (product, size, quantity, unitCost) in items)
        {
            var variant = product.Variants.Single(v => v.Size == size);
            Assert.True(purchase.AddItem(product.Id, variant.Id,
                new PurchaseItemSnapshot(product.Name, variant.BuildLabel(product), variant.Sku), quantity, unitCost).IsSuccess);
        }

        return purchase;
    }

    private static Guid Variant(Product product, string size) => product.Variants.Single(v => v.Size == size).Id;

    private static string Size(Product product, Guid variantId) => product.Variants.Single(v => v.Id == variantId).Size!;

    private static decimal? Stock(Product product, string size) =>
        product.Variants.Single(v => v.Size == size).StockQuantity;

    private static Product NewProduct(decimal cost, params (string Size, decimal Quantity)[] variants)
    {
        var priceList = PriceList.Create(TenantId, "Varejo").Value;
        Assert.True(priceList.MarkAsDefault(productsWithoutPrice: 0).IsSuccess);

        var product = Product.CreateProduct(
            TenantId, Guid.NewGuid(), "Camiseta", "CAM-01", true,
            [new ProductPriceInput(priceList.Id, 200m, null)], [priceList],
            cost, null, "UN", "61091000", null, "0",
            null, null, null, null, null,
            null, overrideTaxProfile: false, null, null, null, null, null).Value;

        for (var i = 0; i < variants.Length; i++)
            Assert.True(product.AddVariant(TenantId, variants[i].Size, null, null, $"CAM-01-{variants[i].Size}",
                $"789000000000{i}", variants[i].Quantity, 0m).IsSuccess);

        return product;
    }
}
