using RoyalStore.Domain.Purchases;

namespace RoyalStore.Infrastructure.Tests.Domain;

/// <summary>074: a purchase is editable while a draft, fixed once received, and allocates freight and
/// discount to its items in proportion to their value.</summary>
public sealed class PurchaseTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 12, 17);
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Receiving_allocates_freight_and_discount_by_item_value()
    {
        var purchase = NewPurchase(freight: 20m, discount: 8m);
        var first = Add(purchase, quantity: 3m, unitCost: 100m);   // 300
        var second = Add(purchase, quantity: 1m, unitCost: 100m);  // 100

        Assert.True(purchase.Receive(Now).IsSuccess);

        Assert.Equal(15m, first.AllocatedFreight);
        Assert.Equal(6m, first.AllocatedDiscount);
        Assert.Equal(5m, second.AllocatedFreight);
        Assert.Equal(2m, second.AllocatedDiscount);
        Assert.Equal(103m, first.LandedUnitCost);   // (300 + 15 − 6) / 3
        Assert.Equal(103m, second.LandedUnitCost);  // (100 + 5 − 2) / 1
        Assert.Equal(PurchaseStatus.Received, purchase.Status);
        Assert.Equal(Now, purchase.ReceivedAt);
        Assert.Equal(412m, purchase.Total);
    }

    [Fact]
    public void Allocation_cents_always_add_up()
    {
        var purchase = NewPurchase(freight: 10m, discount: 0m);
        var items = new[] { Add(purchase, 1m, 10m), Add(purchase, 1m, 10m), Add(purchase, 1m, 10m) };

        Assert.True(purchase.Receive(Now).IsSuccess);

        Assert.Equal(10m, items.Sum(i => i.AllocatedFreight));
        Assert.All(items, i => Assert.True(i.AllocatedFreight >= 0m));
    }

    [Fact]
    public void Items_with_no_value_share_freight_by_quantity()
    {
        var purchase = NewPurchase(freight: 9m, discount: 0m);
        var first = Add(purchase, quantity: 2m, unitCost: 0m);
        var second = Add(purchase, quantity: 1m, unitCost: 0m);

        Assert.True(purchase.Receive(Now).IsSuccess);

        Assert.Equal(6m, first.AllocatedFreight);
        Assert.Equal(3m, second.AllocatedFreight);
        Assert.Equal(3m, first.LandedUnitCost);
    }

    [Fact]
    public void A_received_purchase_cannot_be_changed()
    {
        var purchase = NewPurchase();
        var item = Add(purchase, 1m, 10m);
        Assert.True(purchase.Receive(Now).IsSuccess);

        Assert.Equal("purchase.not_draft", purchase.UpdateItem(item.Id, 2m, 10m).Error.Code);
        Assert.Equal("purchase.not_draft", purchase.RemoveItem(item.Id).Error.Code);
        Assert.Equal("purchase.not_draft",
            purchase.AddItem(Guid.NewGuid(), Guid.NewGuid(), Snapshot(), 1m, 1m).Error.Code);
        Assert.Equal("purchase.not_draft",
            purchase.UpdateHeader(null, Today, null, 0m, 0m, null).Error.Code);
        Assert.Equal("purchase.not_draft", purchase.Receive(Now).Error.Code);
    }

    [Fact]
    public void A_purchase_without_items_cannot_be_received()
    {
        var purchase = NewPurchase();

        Assert.Equal("purchase.no_items", purchase.Receive(Now).Error.Code);
        Assert.Equal(PurchaseStatus.Draft, purchase.Status);
    }

    [Fact]
    public void A_discount_above_items_and_freight_is_rejected_on_receiving()
    {
        var purchase = NewPurchase(freight: 5m, discount: 20m);
        Add(purchase, 1m, 10m);

        Assert.Equal("purchase.discount_exceeds_total", purchase.Receive(Now).Error.Code);
    }

    [Fact]
    public void The_same_variant_cannot_be_added_twice()
    {
        var purchase = NewPurchase();
        var productId = Guid.NewGuid();
        var variantId = Guid.NewGuid();
        Assert.True(purchase.AddItem(productId, variantId, Snapshot(), 1m, 10m).IsSuccess);

        Assert.Equal("purchase.duplicate_variant",
            purchase.AddItem(productId, variantId, Snapshot(), 2m, 10m).Error.Code);
    }

    [Theory]
    [InlineData(0, 10, "purchase.item_quantity_invalid")]
    [InlineData(1.0001, 10, "purchase.item_quantity_precision")]
    [InlineData(1, -1, "purchase.item_unit_cost_negative")]
    [InlineData(1, 0.00001, "purchase.item_unit_cost_precision")]
    public void Item_values_are_validated(double quantity, double unitCost, string code)
    {
        var purchase = NewPurchase();

        var result = purchase.AddItem(Guid.NewGuid(), Guid.NewGuid(), Snapshot(), (decimal)quantity, (decimal)unitCost);

        Assert.Equal(code, result.Error.Code);
    }

    [Fact]
    public void Quantities_in_kilograms_and_costs_with_four_decimals_are_accepted()
    {
        var purchase = NewPurchase();

        Assert.True(purchase.AddItem(Guid.NewGuid(), Guid.NewGuid(), Snapshot(), 1.255m, 0.0125m).IsSuccess);
    }

    [Fact]
    public void A_draft_and_a_received_purchase_can_be_cancelled_once()
    {
        var draft = NewPurchase();
        var received = NewPurchase();
        Add(received, 1m, 10m);
        Assert.True(received.Receive(Now).IsSuccess);

        Assert.True(draft.Cancel(Now).IsSuccess);
        Assert.True(received.Cancel(Now).IsSuccess);

        Assert.Equal(PurchaseStatus.Cancelled, received.Status);
        Assert.Equal("purchase.already_cancelled", draft.Cancel(Now).Error.Code);
        Assert.Equal("purchase.not_draft", draft.Receive(Now).Error.Code);
    }

    [Fact]
    public void Header_fields_are_validated()
    {
        Assert.Equal("purchase.number_invalid",
            Purchase.Create(TenantId, 0, null, Today, null, 0m, 0m, null).Error.Code);
        Assert.Equal("purchase.freight_invalid",
            Purchase.Create(TenantId, 1, null, Today, null, 1.005m, 0m, null).Error.Code);
        Assert.Equal("purchase.invoice_number_too_long",
            Purchase.Create(TenantId, 1, null, Today, new string('1', 61), 0m, 0m, null).Error.Code);
    }

    [Fact]
    public void The_snapshot_keeps_the_catalog_values()
    {
        var purchase = NewPurchase();

        var item = purchase.AddItem(Guid.NewGuid(), Guid.NewGuid(),
            new PurchaseItemSnapshot(" Camiseta ", "P / Azul", "CAM-01-P"), 1m, 10m).Value;

        Assert.Equal("Camiseta", item.ProductName);
        Assert.Equal("P / Azul", item.VariantLabel);
        Assert.Equal("CAM-01-P", item.Sku);
    }

    // ---------------------------------------------------------------- helpers

    private static Purchase NewPurchase(decimal freight = 0m, decimal discount = 0m) =>
        Purchase.Create(TenantId, 1, null, Today, "123", freight, discount, null).Value;

    private static PurchaseItem Add(Purchase purchase, decimal quantity, decimal unitCost) =>
        purchase.AddItem(Guid.NewGuid(), Guid.NewGuid(), Snapshot(), quantity, unitCost).Value;

    private static PurchaseItemSnapshot Snapshot() => new("Camiseta", "Único", "CAM-01");
}
