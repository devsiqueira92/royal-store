namespace RoyalStore.Domain.Catalog;

/// <summary>
/// A product's stock health, from its variants. Mutually exclusive, so per-status counts add up to
/// the product total.
/// </summary>
public enum StockStatus
{
    /// <summary>Every variant above its minimum, or the product does not track stock.</summary>
    InStock = 0,

    /// <summary>No variant sold out, but at least one at or below its minimum.</summary>
    LowStock = 1,

    /// <summary>Every variant sold out: nothing of this product can be sold.</summary>
    OutOfStock = 2,

    /// <summary>Some variants sold out while others still have stock (e.g. one size missing).</summary>
    PartialStock = 3
}
