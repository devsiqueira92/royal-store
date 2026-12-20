using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Common;

public static class PurchaseErrors
{
    public static readonly Error NotFound = Error.NotFound("purchase.not_found", "Purchase not found.");

    public static readonly Error Stale = Error.Conflict("purchase.stale",
        "The purchase was changed by someone else. Reload and try again.");

    public static readonly Error ProductChanged = Error.Conflict("purchase.stock_concurrent_update",
        "Stock or cost of a product on this purchase changed at the same time. Reload and try again.");

    public static Error ProductMissing(string productName) => Error.Conflict("purchase.product_missing",
        $"'{productName}' no longer exists or no longer has this variant; remove it from the purchase.");
}
