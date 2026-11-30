namespace RoyalStore.Domain.Billing;

/// <summary>
/// Invoice state as the store sees it. Provider states collapse onto these three — for Stripe:
/// <c>paid</c> → Paid, <c>draft</c>/<c>open</c> → Pending, <c>void</c>/<c>uncollectible</c> → Cancelled.
/// </summary>
public enum InvoiceStatus
{
    Paid = 1,
    Pending = 2,
    Cancelled = 3,
}
