using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Inventory;

/// <summary>
/// One change to a variant's stock, and the product's average cost around it (074 FR-016). Append-only:
/// never changed once written (FR-017). Created only by <see cref="Catalog.Product"/>, the aggregate that
/// owns the stock and the cost, so a stock change can never be made without its movement.
/// </summary>
public sealed class StockMovement : Entity, IAuditableEntity
{
    public const int ReasonMaxLength = 200;

    /// <summary>The reason of a correction made by typing a new quantity on the product form, rather than by
    /// a stock correction with its own reason. The screen shows it as "product edit".</summary>
    public const string ProductFormReason = "product-form";

    public Guid TenantId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid VariantId { get; private set; }
    public StockMovementType Type { get; private set; }

    /// <summary>Signed: positive in, negative out.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>The cost per unit this movement moved: the landed cost of a purchase, the cost on a sale
    /// line, the average cost for an opening balance or a correction.</summary>
    public decimal UnitCost { get; private set; }

    /// <summary>The variant's stock right after this movement; null when the product does not track stock.</summary>
    public decimal? VariantStockAfter { get; private set; }

    public decimal AverageCostBefore { get; private set; }
    public decimal AverageCostAfter { get; private set; }

    /// <summary>The purchase or sale that caused it; null for an opening balance or a correction.</summary>
    public Guid? SourceId { get; private set; }

    public string? Reason { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private StockMovement() : base(Guid.NewGuid()) { }

    private StockMovement(Guid tenantId, Guid productId, Guid variantId, StockMovementType type,
        decimal quantity, decimal unitCost, decimal? variantStockAfter, decimal averageCostBefore,
        decimal averageCostAfter, Guid? sourceId, string? reason, DateTimeOffset occurredAt)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        ProductId = productId;
        VariantId = variantId;
        Type = type;
        Quantity = quantity;
        UnitCost = unitCost;
        VariantStockAfter = variantStockAfter;
        AverageCostBefore = averageCostBefore;
        AverageCostAfter = averageCostAfter;
        SourceId = sourceId;
        Reason = reason;
        OccurredAt = occurredAt;
    }

    internal static StockMovement Create(Guid tenantId, Guid productId, Guid variantId, StockMovementType type,
        decimal quantity, decimal unitCost, decimal? variantStockAfter, decimal averageCostBefore,
        decimal averageCostAfter, Guid? sourceId, string? reason, DateTimeOffset occurredAt) =>
        new(tenantId, productId, variantId, type, quantity, unitCost, variantStockAfter, averageCostBefore,
            averageCostAfter, sourceId, reason, occurredAt);
}
