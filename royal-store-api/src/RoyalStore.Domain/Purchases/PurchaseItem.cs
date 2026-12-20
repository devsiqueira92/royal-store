using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Purchases;

/// <summary>The catalog values of a bought variant at the time it was put on the purchase (074 FR-003).
/// Kept so a purchase still reads right after the product is renamed or deleted.</summary>
public sealed record PurchaseItemSnapshot(string ProductName, string VariantLabel, string? Sku);

/// <summary>One variant bought on a <see cref="Purchase"/>. Changed only through its purchase.</summary>
public sealed class PurchaseItem : Entity
{
    public const int ProductNameMaxLength = 120;
    public const int VariantLabelMaxLength = 200;
    public const int SkuMaxLength = 50;

    public Guid TenantId { get; private set; }
    public Guid PurchaseId { get; private set; }

    /// <summary>No foreign key: a product can be deleted after it was bought; the snapshot remains.</summary>
    public Guid ProductId { get; private set; }

    public Guid VariantId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public string VariantLabel { get; private set; } = string.Empty;
    public string? Sku { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public decimal AllocatedFreight { get; private set; }
    public decimal AllocatedDiscount { get; private set; }

    /// <summary>What one unit really cost, freight and discount included (FR-007). Set on receiving;
    /// equals <see cref="UnitCost"/> while the purchase is a draft.</summary>
    public decimal LandedUnitCost { get; private set; }

    public int SortOrder { get; private set; }

    /// <summary>Quantity × unit cost, unrounded: the weight used to allocate freight and discount.</summary>
    public decimal Value => Quantity * UnitCost;

    /// <summary>Quantity × unit cost in money.</summary>
    public decimal LineTotal => Math.Round(Value, 2, MidpointRounding.AwayFromZero);

    private PurchaseItem() : base(Guid.NewGuid()) { }

    internal PurchaseItem(Guid tenantId, Guid purchaseId, Guid productId, Guid variantId,
        PurchaseItemSnapshot snapshot, decimal quantity, decimal unitCost, int sortOrder)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        PurchaseId = purchaseId;
        ProductId = productId;
        VariantId = variantId;
        ProductName = Truncate(snapshot.ProductName.Trim(), ProductNameMaxLength);
        VariantLabel = Truncate(snapshot.VariantLabel.Trim(), VariantLabelMaxLength);
        Sku = string.IsNullOrWhiteSpace(snapshot.Sku) ? null : Truncate(snapshot.Sku.Trim(), SkuMaxLength);
        Quantity = quantity;
        UnitCost = unitCost;
        LandedUnitCost = unitCost;
        SortOrder = sortOrder;
    }

    internal void Change(decimal quantity, decimal unitCost)
    {
        Quantity = quantity;
        UnitCost = unitCost;
        LandedUnitCost = unitCost;
    }

    internal void ApplyAllocation(decimal freight, decimal discount)
    {
        AllocatedFreight = freight;
        AllocatedDiscount = discount;
        var landed = (Value + freight - discount) / Quantity;
        LandedUnitCost = Math.Max(0m, Math.Round(landed, Purchase.CostDecimals, MidpointRounding.AwayFromZero));
    }

    private static string Truncate(string value, int max) => value.Length > max ? value[..max] : value;
}
