using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Abstractions.Billing;

/// <summary>Who the provider customer is. Only what invoicing needs: no document, no card.</summary>
public sealed record BillingCustomer(Guid TenantId, string Name, string Email);

public sealed record BaseSubscriptionRequest(
    Guid TenantId,
    string CustomerId,
    string PriceId,
    int TrialDays,
    IReadOnlyList<string> CouponIds);

/// <summary>A coupon to create at the provider, as the catalog defines it.</summary>
public sealed record CouponDefinition(
    Guid CouponId,
    string Code,
    string Name,
    decimal? PercentOff,
    long? AmountOffInCents,
    string Currency,
    CouponDuration Duration,
    int? DurationInMonths);

/// <summary>A provider invoice event, reduced to what the platform acts on.</summary>
public sealed record ProviderInvoiceEvent(
    string InvoiceId,
    string CustomerId,
    string? SubscriptionId,
    long AmountInCents,
    Guid? TenantId);

/// <summary>A completed provider checkout page. Only setup mode (saving a payment method) is acted on.</summary>
public sealed record ProviderCheckoutEvent(
    string SessionId,
    string Mode,
    string CustomerId,
    string? SetupIntentId,
    Guid? TenantId);

/// <summary>Money moved back to the store (refund, credit note): recorded for reconciliation only.</summary>
public sealed record ProviderRefundEvent(
    string ObjectId,
    string CustomerId,
    long AmountInCents);

/// <summary>
/// An embedded Checkout page (setup mode) for the browser to mount. <c>PublishableKey</c> null: no provider page
/// to mount (mock).
/// </summary>
public sealed record PaymentMethodSession(string ClientSecret, string? PublishableKey);

/// <summary>
/// The open invoice's payment, for the Payment Element mounted in the app. <c>PublishableKey</c> null: no provider
/// form to mount (mock).
/// </summary>
public sealed record InvoicePaymentSession(string ClientSecret, string? PublishableKey, long AmountInCents, string Currency);

/// <summary>A verified provider webhook event. At most one of the payloads is set.</summary>
public sealed record BillingWebhookEvent(
    string Id,
    string Type,
    DateTimeOffset OccurredAt,
    ProviderSubscriptionSnapshot? Subscription,
    ProviderInvoiceEvent? Invoice,
    ProviderCheckoutEvent? Checkout = null,
    ProviderRefundEvent? Refund = null);

public static class BillingWebhookEventTypes
{
    public const string SubscriptionCreated = "customer.subscription.created";
    public const string SubscriptionUpdated = "customer.subscription.updated";
    public const string SubscriptionDeleted = "customer.subscription.deleted";
    public const string SubscriptionPaused = "customer.subscription.paused";
    public const string SubscriptionResumed = "customer.subscription.resumed";
    public const string SubscriptionTrialWillEnd = "customer.subscription.trial_will_end";
    public const string InvoicePaid = "invoice.paid";
    public const string InvoicePaymentFailed = "invoice.payment_failed";
    public const string InvoicePaymentActionRequired = "invoice.payment_action_required";
    public const string CheckoutSessionCompleted = "checkout.session.completed";
    public const string ChargeRefunded = "charge.refunded";
    public const string CreditNoteCreated = "credit_note.created";
}

/// <summary>
/// The billing provider (Stripe). Card data never crosses this boundary: payment methods are collected by the
/// provider's own pages (Checkout in setup mode, Customer Portal), so the platform stays out of PCI-DSS scope.
/// Every call that creates something is idempotent per store, so a retry never charges twice.
/// </summary>
public interface IBillingGateway
{
    /// <returns>The provider customer id (<c>cus_…</c>).</returns>
    Task<Result<string>> CreateCustomerAsync(BillingCustomer customer, CancellationToken ct = default);

    /// <summary>The core plan, with its trial, no payment method required during the trial.</summary>
    Task<Result<ProviderSubscriptionSnapshot>> CreateBaseSubscriptionAsync(BaseSubscriptionRequest request,
        CancellationToken ct = default);

    /// <summary>Adds the add-on price as a subscription item, prorated.</summary>
    /// <param name="requestId">Local id of the add-on request: the idempotency key.</param>
    /// <returns>The subscription item id (<c>si_…</c>).</returns>
    Task<Result<string>> AddIntegrationAddonAsync(Guid tenantId, string subscriptionId, string priceId,
        Guid requestId, CancellationToken ct = default);

    /// <summary>Deletes the subscription item, prorated.</summary>
    Task<Result> RemoveIntegrationAddonAsync(string subscriptionItemId, CancellationToken ct = default);

    /// <summary>Sets the subscription's discounts to exactly <paramref name="couponIds"/>.</summary>
    Task<Result> ApplyCouponAsync(string subscriptionId, IReadOnlyList<string> couponIds, CancellationToken ct = default);

    /// <returns>The provider coupon id.</returns>
    Task<Result<string>> CreateCouponAsync(CouponDefinition coupon, CancellationToken ct = default);

    /// <summary>A short-lived provider page where the store manages its payment method and invoices.</summary>
    Task<Result<string>> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken ct = default);

    /// <summary>
    /// An embedded provider Checkout (setup mode), mounted inside the app, where the store saves a payment method
    /// before its trial ends or to settle an open invoice. Applied when <c>checkout.session.completed</c> arrives.
    /// </summary>
    /// <param name="returnUrl">Used only by payment methods that must leave the page (bank redirects).</param>
    Task<Result<PaymentMethodSession>> CreatePaymentMethodSessionAsync(Guid tenantId, string customerId,
        string returnUrl, CancellationToken ct = default);

    /// <summary>
    /// Makes the payment method saved by <paramref name="setupIntentId"/> the default of the customer and of the
    /// subscription, then tries to pay the subscription's latest invoice if it is still open. Idempotent.
    /// </summary>
    Task<Result> UsePaymentMethodAsync(string customerId, string subscriptionId, string setupIntentId,
        CancellationToken ct = default);

    /// <summary>
    /// The subscription as the provider holds it now, stamped with the time it was read. Null when the provider
    /// cannot be asked (mock): the event payload is used instead.
    /// </summary>
    Task<Result<ProviderSubscriptionSnapshot?>> GetSubscriptionAsync(string subscriptionId, CancellationToken ct = default);

    /// <summary>
    /// The payment of an open invoice of <paramref name="customerId"/>, to confirm in the app (card, 3DS). Not found
    /// when the invoice is another customer's; validation failure when it is not open.
    /// </summary>
    Task<Result<InvoicePaymentSession>> CreateInvoicePaymentAsync(string customerId, string invoiceId,
        CancellationToken ct = default);

    /// <summary>
    /// Schedules (<paramref name="cancel"/> true) or withdraws the cancellation at the end of the current period.
    /// Returns the subscription as the provider holds it afterwards; null when the provider cannot be asked (mock).
    /// </summary>
    Task<Result<ProviderSubscriptionSnapshot?>> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel,
        CancellationToken ct = default);

    /// <summary>Verifies the signature and reads the event. Failure: not from the provider, or unreadable.</summary>
    Result<BillingWebhookEvent> ParseWebhookEvent(string payload, string? signatureHeader);
}
