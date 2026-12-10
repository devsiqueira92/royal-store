using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Billing;
using StripeSdk = Stripe;

namespace RoyalStore.Infrastructure.Billing.Stripe;

/// <summary>Stripe objects → the platform's provider-neutral records.</summary>
internal static class StripeEventMapper
{
    public const string TenantMetadataKey = "tenant_id";

    public static BillingWebhookEvent ToWebhookEvent(StripeSdk.Event stripeEvent)
    {
        var occurredAt = new DateTimeOffset(DateTime.SpecifyKind(stripeEvent.Created, DateTimeKind.Utc));

        return stripeEvent.Data.Object switch
        {
            StripeSdk.Subscription subscription => new BillingWebhookEvent(
                stripeEvent.Id, stripeEvent.Type, occurredAt, ToSnapshot(subscription, occurredAt), null),
            StripeSdk.Invoice invoice => new BillingWebhookEvent(
                stripeEvent.Id, stripeEvent.Type, occurredAt, null, ToInvoiceEvent(invoice)),
            StripeSdk.Checkout.Session session when session.CustomerId is not null => new BillingWebhookEvent(
                stripeEvent.Id, stripeEvent.Type, occurredAt, null, null,
                Checkout: new ProviderCheckoutEvent(session.Id, session.Mode, session.CustomerId, session.SetupIntentId,
                    TenantFrom(session.Metadata))),
            StripeSdk.Charge charge when charge.CustomerId is not null => new BillingWebhookEvent(
                stripeEvent.Id, stripeEvent.Type, occurredAt, null, null,
                Refund: new ProviderRefundEvent(charge.Id, charge.CustomerId, charge.AmountRefunded)),
            StripeSdk.CreditNote note when note.CustomerId is not null => new BillingWebhookEvent(
                stripeEvent.Id, stripeEvent.Type, occurredAt, null, null,
                Refund: new ProviderRefundEvent(note.Id, note.CustomerId, note.Total)),
            _ => new BillingWebhookEvent(stripeEvent.Id, stripeEvent.Type, occurredAt, null, null),
        };
    }

    public static ProviderSubscriptionSnapshot ToSnapshot(StripeSdk.Subscription subscription, DateTimeOffset occurredAt)
    {
        var items = subscription.Items?.Data ?? [];

        // Since API 2025-03-31 the billing period lives on each item.
        DateTimeOffset? periodEnd = items.Count == 0
            ? null
            : items.Max(i => new DateTimeOffset(DateTime.SpecifyKind(i.CurrentPeriodEnd, DateTimeKind.Utc)));

        return new ProviderSubscriptionSnapshot(
            subscription.Id,
            subscription.CustomerId,
            MapStatus(subscription.Status),
            subscription.TrialEnd is { } trialEnd ? new DateTimeOffset(DateTime.SpecifyKind(trialEnd, DateTimeKind.Utc)) : null,
            periodEnd,
            subscription.CancelAtPeriodEnd,
            items.Select(i => i.Id).ToList(),
            (subscription.Discounts ?? [])
                .Select(d => d.Source?.CouponId ?? d.Source?.Coupon?.Id)
                .OfType<string>()
                .ToList(),
            TenantFrom(subscription.Metadata),
            occurredAt);
    }

    private static ProviderInvoiceEvent ToInvoiceEvent(StripeSdk.Invoice invoice)
    {
        var details = invoice.Parent?.SubscriptionDetails;
        return new ProviderInvoiceEvent(
            invoice.Id,
            invoice.CustomerId,
            details?.SubscriptionId,
            invoice.Status == "paid" ? invoice.AmountPaid : invoice.AmountDue,
            TenantFrom(details?.Metadata));
    }

    private static Guid? TenantFrom(IReadOnlyDictionary<string, string>? metadata) =>
        metadata is not null && metadata.TryGetValue(TenantMetadataKey, out var value) && Guid.TryParse(value, out var id)
            ? id
            : null;

    internal static SubscriptionStatus MapStatus(string status) => status switch
    {
        "trialing" => SubscriptionStatus.Trialing,
        "active" => SubscriptionStatus.Active,
        "past_due" => SubscriptionStatus.PastDue,
        "unpaid" => SubscriptionStatus.Unpaid,
        "canceled" => SubscriptionStatus.Canceled,
        "paused" => SubscriptionStatus.Paused,
        _ => SubscriptionStatus.Incomplete, // incomplete, incomplete_expired
    };
}
