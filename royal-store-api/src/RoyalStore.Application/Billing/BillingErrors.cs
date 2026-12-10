using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing;

internal static class BillingErrors
{
    public static readonly Error SubscriptionNotFound =
        Error.NotFound("subscription.not_found", "The store has no subscription yet.");

    public static readonly Error AddonNotFound =
        Error.NotFound("addon.not_found", "Integration not found.");

    public static readonly Error CouponNotFound =
        Error.NotFound("coupon.not_found", "Coupon not found.");

    public static readonly Error InvoiceNotFound =
        Error.NotFound("invoice.not_found", "Invoice not found.");

    public static readonly Error InvoiceNotOpen =
        Error.Validation("invoice.not_open", "The invoice has nothing to pay.");
}
