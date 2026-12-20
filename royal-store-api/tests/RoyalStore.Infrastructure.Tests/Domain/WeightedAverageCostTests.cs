using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Inventory;

namespace RoyalStore.Infrastructure.Tests.Domain;

/// <summary>
/// 074: a product's cost is the weighted average of what it holds and what it receives; every stock
/// change yields its movement, and the movements of a variant add up to its stock.
/// </summary>
public sealed class WeightedAverageCostTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid PurchaseId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Receiving_averages_stock_on_hand_with_the_units_bought()
    {
        var product = NewProduct(cost: 100m, ("U", 10m));

        var movement = product.ReceiveStock(Variant(product, "U"), 10m, 120m, PurchaseId, Now);

        Assert.True(movement.IsSuccess);
        Assert.Equal(110m, product.BaseCostPrice);
        Assert.Equal(20m, Stock(product, "U"));
        Assert.Equal(StockMovementType.PurchaseEntry, movement.Value.Type);
        Assert.Equal(10m, movement.Value.Quantity);
        Assert.Equal(20m, movement.Value.VariantStockAfter);
        Assert.Equal(100m, movement.Value.AverageCostBefore);
        Assert.Equal(110m, movement.Value.AverageCostAfter);
        Assert.Equal(PurchaseId, movement.Value.SourceId);
    }

    [Fact]
    public void Receiving_into_empty_stock_takes_the_purchase_cost()
    {
        var product = NewProduct(cost: 100m, ("U", 0m));

        Assert.True(product.ReceiveStock(Variant(product, "U"), 5m, 80m, PurchaseId, Now).IsSuccess);

        Assert.Equal(80m, product.BaseCostPrice);
    }

    [Fact]
    public void The_average_uses_the_stock_of_every_variant()
    {
        var product = NewProduct(cost: 50m, ("P", 4m), ("M", 6m));

        Assert.True(product.ReceiveStock(Variant(product, "P"), 10m, 60m, PurchaseId, Now).IsSuccess);

        Assert.Equal(55m, product.BaseCostPrice);
        Assert.Equal(14m, Stock(product, "P"));
        Assert.Equal(6m, Stock(product, "M"));
    }

    [Fact]
    public void A_product_without_stock_control_takes_the_cost_and_keeps_its_quantities()
    {
        var product = NewProduct(cost: 100m, stockTrack: false, ("U", null));

        var movement = product.ReceiveStock(Variant(product, "U"), 5m, 90m, PurchaseId, Now);

        Assert.True(movement.IsSuccess);
        Assert.Equal(90m, product.BaseCostPrice);
        Assert.Null(Stock(product, "U"));
        Assert.Null(movement.Value.VariantStockAfter);
    }

    [Fact]
    public void The_average_is_kept_with_four_decimals()
    {
        var product = NewProduct(cost: 10m, ("U", 3m));

        Assert.True(product.ReceiveStock(Variant(product, "U"), 4m, 11m, PurchaseId, Now).IsSuccess);

        // (30 + 44) / 7 = 10.571428...
        Assert.Equal(10.5714m, product.BaseCostPrice);
    }

    [Fact]
    public void Receiving_bumps_the_version_for_conflict_protection()
    {
        var product = NewProduct(cost: 10m, ("U", 1m));
        var version = product.Version;

        Assert.True(product.ReceiveStock(Variant(product, "U"), 1m, 10m, PurchaseId, Now).IsSuccess);

        Assert.Equal(version + 1, product.Version);
    }

    [Fact]
    public void Reversing_a_purchase_restores_stock_and_cost()
    {
        var product = NewProduct(cost: 100m, ("U", 10m));
        var entry = product.ReceiveStock(Variant(product, "U"), 10m, 120m, PurchaseId, Now).Value;

        var reversal = product.ReverseStock(Variant(product, "U"), 10m, 120m, entry.AverageCostBefore, PurchaseId, Now);

        Assert.True(reversal.IsSuccess);
        Assert.Equal(100m, product.BaseCostPrice);
        Assert.Equal(10m, Stock(product, "U"));
        Assert.Equal(StockMovementType.PurchaseCancellation, reversal.Value.Type);
        Assert.Equal(-10m, reversal.Value.Quantity);
    }

    [Fact]
    public void Reversing_more_than_the_variant_holds_is_rejected_and_changes_nothing()
    {
        var product = NewProduct(cost: 100m, ("U", 10m));
        var entry = product.ReceiveStock(Variant(product, "U"), 10m, 120m, PurchaseId, Now).Value;
        Assert.True(product.DecreaseVariantStock(Variant(product, "U"), 15m).IsSuccess);

        var reversal = product.ReverseStock(Variant(product, "U"), 10m, 120m, entry.AverageCostBefore, PurchaseId, Now);

        Assert.True(reversal.IsFailure);
        Assert.Equal("product.insufficient_stock_to_reverse", reversal.Error.Code);
        Assert.Equal(5m, Stock(product, "U"));
        Assert.Equal(110m, product.BaseCostPrice);
    }

    [Fact]
    public void Reversing_down_to_no_stock_returns_to_the_cost_before_the_purchase()
    {
        var product = NewProduct(cost: 100m, ("U", 0m));
        var entry = product.ReceiveStock(Variant(product, "U"), 5m, 80m, PurchaseId, Now).Value;

        Assert.True(product.ReverseStock(Variant(product, "U"), 5m, 80m, entry.AverageCostBefore, PurchaseId, Now).IsSuccess);

        Assert.Equal(100m, product.BaseCostPrice);
        Assert.Equal(0m, Stock(product, "U"));
    }

    [Fact]
    public void A_negative_reverse_average_falls_back_to_the_cost_before_the_purchase()
    {
        // 1 unit at 1 + 9 units at 100 = 10 units at 90.1; a count leaves 9.5.
        var product = NewProduct(cost: 1m, ("U", 1m));
        var entry = product.ReceiveStock(Variant(product, "U"), 9m, 100m, PurchaseId, Now).Value;
        Assert.True(product.AdjustVariantStock(Variant(product, "U"), 9.5m, "contagem", Now).IsSuccess);

        // (9.5 × 90.1 − 9 × 100) / 0.5 = −88.1 → falls back to the cost before the entry, 1.
        Assert.True(product.ReverseStock(Variant(product, "U"), 9m, 100m, entry.AverageCostBefore, PurchaseId, Now).IsSuccess);

        Assert.Equal(1m, product.BaseCostPrice);
    }

    [Fact]
    public void A_correction_records_the_difference_at_the_current_cost_and_keeps_the_cost()
    {
        var product = NewProduct(cost: 55m, ("P", 14m));

        var movement = product.AdjustVariantStock(Variant(product, "P"), 12m, "  avaria  ", Now);

        Assert.True(movement.IsSuccess);
        Assert.NotNull(movement.Value);
        Assert.Equal(StockMovementType.Adjustment, movement.Value.Type);
        Assert.Equal(-2m, movement.Value.Quantity);
        Assert.Equal(55m, movement.Value.UnitCost);
        Assert.Equal("avaria", movement.Value.Reason);
        Assert.Equal(12m, Stock(product, "P"));
        Assert.Equal(55m, product.BaseCostPrice);
    }

    [Fact]
    public void A_correction_to_the_same_quantity_records_nothing()
    {
        var product = NewProduct(cost: 55m, ("P", 14m));
        var version = product.Version;

        var movement = product.AdjustVariantStock(Variant(product, "P"), 14m, "contagem", Now);

        Assert.True(movement.IsSuccess);
        Assert.Null(movement.Value);
        Assert.Equal(version, product.Version);
    }

    [Fact]
    public void A_correction_needs_a_reason()
    {
        var product = NewProduct(cost: 55m, ("P", 14m));

        var movement = product.AdjustVariantStock(Variant(product, "P"), 12m, "   ", Now);

        Assert.Equal("stock.adjustment_reason_required", movement.Error.Code);
        Assert.Equal(14m, Stock(product, "P"));
    }

    [Fact]
    public void Movements_add_up_to_the_variant_stock()
    {
        var product = NewProduct(cost: 100m, ("U", 10m));
        var variantId = Variant(product, "U");
        var movements = new List<StockMovement> { product.OpenStockBalance(variantId, Now)! };

        movements.Add(product.ReceiveStock(variantId, 10m, 120m, PurchaseId, Now).Value);
        movements.Add(product.AdjustVariantStock(variantId, 18m, "perda", Now).Value!);
        var second = product.ReceiveStock(variantId, 2m, 90m, Guid.NewGuid(), Now).Value;
        movements.Add(second);
        movements.Add(product.ReverseStock(variantId, 2m, 90m, second.AverageCostBefore, second.SourceId!.Value, Now).Value);

        Assert.Equal(Stock(product, "U"), movements.Sum(m => m.Quantity));
        Assert.Equal(Stock(product, "U"), movements[^1].VariantStockAfter);
    }

    [Fact]
    public void An_opening_balance_is_recorded_only_for_tracked_stock()
    {
        var tracked = NewProduct(cost: 40m, ("M", 5m), ("G", 0m));
        var untracked = NewProduct(cost: 40m, stockTrack: false, ("M", null));

        var opening = tracked.OpenStockBalance(Variant(tracked, "M"), Now);

        Assert.NotNull(opening);
        Assert.Equal(StockMovementType.OpeningBalance, opening.Type);
        Assert.Equal(5m, opening.Quantity);
        Assert.Equal(40m, opening.UnitCost);
        Assert.Null(tracked.OpenStockBalance(Variant(tracked, "G"), Now));
        Assert.Null(untracked.OpenStockBalance(Variant(untracked, "M"), Now));
    }

    [Fact]
    public void Receiving_rejects_an_unknown_variant_and_a_non_positive_quantity()
    {
        var product = NewProduct(cost: 10m, ("U", 1m));

        Assert.Equal("variant.not_found",
            product.ReceiveStock(Guid.NewGuid(), 1m, 10m, PurchaseId, Now).Error.Code);
        Assert.Equal("stock.quantity_invalid",
            product.ReceiveStock(Variant(product, "U"), 0m, 10m, PurchaseId, Now).Error.Code);
        Assert.Equal(10m, product.BaseCostPrice);
    }

    [Fact]
    public void Once_a_purchase_sets_the_cost_a_product_save_keeps_it()
    {
        var product = NewProduct(cost: 100m, ("U", 10m));
        Assert.False(product.CostFromPurchases);
        Assert.True(product.ReceiveStock(Variant(product, "U"), 10m, 120m, PurchaseId, Now).IsSuccess);

        var priceList = LastPriceList!;
        var saved = product.UpdateProductFields(product.CategoryId, "Camiseta", "CAM-01", true,
            [new ProductPriceInput(priceList.Id, 200m, null)], [priceList],
            999m, null, "UN", "61091000", null, "0", null, null, null, null, null,
            null, false, null, null, null, null);

        Assert.True(saved.IsSuccess, saved.IsFailure ? saved.Error.Message : null);
        Assert.True(product.CostFromPurchases);
        Assert.Equal(110m, product.BaseCostPrice);
    }

    [Fact]
    public void A_sale_records_its_exit_at_the_line_cost_and_keeps_the_average()
    {
        var product = NewProduct(cost: 55m, ("P", 14m));
        var saleId = Guid.NewGuid();

        var exit = product.RecordSaleExit(Variant(product, "P"), 3m, 55m, saleId, Now);

        Assert.True(exit.IsSuccess);
        Assert.NotNull(exit.Value);
        Assert.Equal(StockMovementType.SaleExit, exit.Value.Type);
        Assert.Equal(-3m, exit.Value.Quantity);
        Assert.Equal(11m, exit.Value.VariantStockAfter);
        Assert.Equal(saleId, exit.Value.SourceId);
        Assert.Equal(55m, product.BaseCostPrice);
    }

    [Fact]
    public void A_sale_of_an_untracked_product_records_nothing()
    {
        var product = NewProduct(cost: 55m, stockTrack: false, ("U", null));

        var exit = product.RecordSaleExit(Variant(product, "U"), 3m, 55m, Guid.NewGuid(), Now);

        Assert.True(exit.IsSuccess);
        Assert.Null(exit.Value);
    }

    [Fact]
    public void A_sale_without_enough_stock_is_refused()
    {
        var product = NewProduct(cost: 55m, ("P", 2m));

        var exit = product.RecordSaleExit(Variant(product, "P"), 3m, 55m, Guid.NewGuid(), Now);

        Assert.Equal("variant.insufficient_stock", exit.Error.Code);
    }

    [Fact]
    public void A_product_save_records_typed_quantities_as_corrections()
    {
        var product = NewProduct(cost: 40m, ("P", 5m), ("M", 3m));
        var before = product.StockSnapshot();
        Assert.True(product.UpdateVariant(Variant(product, "P"), "P", null, null, "CAM-01-P", "7890000000000",
            8m, 0m).IsSuccess);

        var movements = product.StockChangesSince(before, stockTrackBefore: true, Now);

        var correction = Assert.Single(movements);
        Assert.Equal(StockMovementType.Adjustment, correction.Type);
        Assert.Equal(3m, correction.Quantity);
        Assert.Equal(StockMovement.ProductFormReason, correction.Reason);
    }

    [Fact]
    public void A_new_variant_or_a_product_turning_stock_on_opens_its_balance()
    {
        var product = NewProduct(cost: 40m, ("P", 5m));
        var before = product.StockSnapshot();
        Assert.True(product.AddVariant(TenantId, "G", null, null, "CAM-01-G", "7890000000009", 4m, 0m).IsSuccess);

        var added = product.StockChangesSince(before, stockTrackBefore: true, Now);
        var created = product.StockChangesSince(new Dictionary<Guid, decimal?>(), stockTrackBefore: false, Now);

        var opening = Assert.Single(added);
        Assert.Equal(StockMovementType.OpeningBalance, opening.Type);
        Assert.Equal(4m, opening.Quantity);
        Assert.Equal(2, created.Count);
        Assert.All(created, m => Assert.Equal(StockMovementType.OpeningBalance, m.Type));
    }

    // ---------------------------------------------------------------- helpers

    private static Guid Variant(Product product, string size) => product.Variants.Single(v => v.Size == size).Id;

    private static decimal? Stock(Product product, string size) =>
        product.Variants.Single(v => v.Size == size).StockQuantity;

    private static Product NewProduct(decimal cost, params (string Size, decimal? Quantity)[] variants) =>
        NewProduct(cost, stockTrack: true, variants);

    /// <summary>The default list of the last product built here, to save the product again.</summary>
    [ThreadStatic] private static PriceList? LastPriceList;

    private static Product NewProduct(decimal cost, bool stockTrack, params (string Size, decimal? Quantity)[] variants)
    {
        var priceList = PriceList.Create(TenantId, "Varejo").Value;
        Assert.True(priceList.MarkAsDefault(productsWithoutPrice: 0).IsSuccess);
        LastPriceList = priceList;

        var product = Product.CreateProduct(
            TenantId, Guid.NewGuid(), "Camiseta", "CAM-01", stockTrack,
            [new ProductPriceInput(priceList.Id, 200m, null)], [priceList],
            cost, null, "UN", "61091000", null, "0",
            null, null, null, null, null,
            null, overrideTaxProfile: false, null, null, null, null, null).Value;

        for (var i = 0; i < variants.Length; i++)
        {
            var (size, quantity) = variants[i];
            var added = product.AddVariant(TenantId, size, null, null, $"CAM-01-{size}", $"789000000000{i}",
                quantity, stockTrack ? 0m : null);
            Assert.True(added.IsSuccess, added.IsFailure ? added.Error.Message : null);
        }

        return product;
    }
}
