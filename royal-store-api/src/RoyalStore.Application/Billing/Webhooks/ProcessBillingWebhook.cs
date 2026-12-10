using MediatR;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Webhooks;

/// <summary>
/// Applies a verified provider event to the store it belongs to.
/// <list type="bullet">
/// <item>Fresh state: the subscription an event is about is read from the provider when the event is handled, so a
/// late or duplicated event cannot leave stale state (event timestamps have one-second resolution and can tie). The
/// payload is used only when the provider cannot be asked (mock).</item>
/// <item>Idempotent: the event id is claimed in <c>StripeWebhookEventsProcessed</c> in the same transaction as the
/// changes, so a redelivery is skipped, and a failed attempt leaves nothing behind for the provider's retry.</item>
/// <item>Isolated: the store is found by its provider ids, then read through the tenant filter; an event whose
/// <c>tenant_id</c> metadata or customer contradicts the store is rejected and changes nothing.</item>
/// </list>
/// </summary>
/// <returns>The outcome, or null when the event was already handled.</returns>
public sealed record ProcessBillingWebhookCommand(BillingWebhookEvent Event) : IRequest<Result<WebhookEventOutcome?>>;

public sealed class ProcessBillingWebhookCommandHandler(
    IStripeWebhookEventRepository events,
    ITenantSubscriptionRepository subscriptions,
    ITenantScope tenantScope,
    IBillingGateway gateway,
    IBillingAuditLog audit,
    ISubscriptionAccessService access,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ProcessBillingWebhookCommandHandler> logger)
    : IRequestHandler<ProcessBillingWebhookCommand, Result<WebhookEventOutcome?>>
{
    private const string Source = "stripe-webhook";

    private static readonly HashSet<string> SubscriptionTypes =
    [
        BillingWebhookEventTypes.SubscriptionCreated,
        BillingWebhookEventTypes.SubscriptionUpdated,
        BillingWebhookEventTypes.SubscriptionDeleted,
        BillingWebhookEventTypes.SubscriptionPaused,
        BillingWebhookEventTypes.SubscriptionResumed,
        BillingWebhookEventTypes.SubscriptionTrialWillEnd,
    ];

    private static readonly HashSet<string> InvoiceTypes =
    [
        BillingWebhookEventTypes.InvoicePaid,
        BillingWebhookEventTypes.InvoicePaymentFailed,
        BillingWebhookEventTypes.InvoicePaymentActionRequired,
    ];

    private static readonly HashSet<string> RefundTypes =
    [
        BillingWebhookEventTypes.ChargeRefunded,
        BillingWebhookEventTypes.CreditNoteCreated,
    ];

    public async Task<Result<WebhookEventOutcome?>> Handle(ProcessBillingWebhookCommand command, CancellationToken ct)
    {
        // Read before the transaction: no database lock is held while the provider answers.
        var refreshed = await RefreshAsync(command.Event, ct);
        if (refreshed.IsFailure)
            return refreshed.Error;

        var evt = refreshed.Value;
        Guid? changedTenant = null;

        var result = await unitOfWork.ExecuteInTransactionAsync<WebhookEventOutcome?>(async token =>
        {
            if (!await events.TryClaimAsync(evt.Id, evt.Type, evt.OccurredAt, timeProvider.GetUtcNow(), token))
            {
                logger.LogInformation("Stripe event {EventId} ({EventType}) already handled; skipped.", evt.Id, evt.Type);
                return Result<WebhookEventOutcome?>.Success(null);
            }

            var handled = await HandleAsync(evt, token);
            if (handled.IsFailure)
                return handled.Error;

            var (outcome, tenantId) = handled.Value;
            await events.SetOutcomeAsync(evt.Id, tenantId, outcome, token);
            await unitOfWork.SaveChangesAsync(token);
            changedTenant = outcome == WebhookEventOutcome.Processed ? tenantId : null;
            return Result<WebhookEventOutcome?>.Success(outcome);
        }, ct);

        // After the commit: the store's access is read again with its new status (a paid invoice unlocks it at once).
        if (result.IsSuccess && changedTenant is { } changed)
            access.Invalidate(changed);

        return result;
    }

    /// <summary>
    /// Replaces the payload's subscription with the provider's current one, for subscription and invoice events
    /// (an invoice event's subscription state also comes from the subscription, its owner).
    /// </summary>
    private async Task<Result<BillingWebhookEvent>> RefreshAsync(BillingWebhookEvent evt, CancellationToken ct)
    {
        var acted = SubscriptionTypes.Contains(evt.Type) || InvoiceTypes.Contains(evt.Type);
        var subscriptionId = evt.Subscription?.SubscriptionId ?? evt.Invoice?.SubscriptionId;
        if (!acted || subscriptionId is null)
            return evt;

        var fresh = await gateway.GetSubscriptionAsync(subscriptionId, ct);
        if (fresh.IsFailure)
            return fresh.Error;

        if (fresh.Value is null)
            return evt;

        if (fresh.Value.SubscriptionId != subscriptionId)
            return Error.Unexpected("billing.webhook_refresh_mismatch", "The provider returned another subscription.");

        return evt with { Subscription = fresh.Value };
    }

    private async Task<Result<(WebhookEventOutcome Outcome, Guid? TenantId)>> HandleAsync(
        BillingWebhookEvent evt, CancellationToken ct)
    {
        var acted = (SubscriptionTypes.Contains(evt.Type) && evt.Subscription is not null)
                    || (InvoiceTypes.Contains(evt.Type) && evt.Invoice is not null)
                    || (evt.Type == BillingWebhookEventTypes.CheckoutSessionCompleted && evt.Checkout is { Mode: "setup" })
                    || (RefundTypes.Contains(evt.Type) && evt.Refund is not null);
        if (!acted)
            return (WebhookEventOutcome.Ignored, null);

        var subscriptionId = evt.Subscription?.SubscriptionId ?? evt.Invoice?.SubscriptionId;
        var customerId = evt.Subscription?.CustomerId ?? evt.Invoice?.CustomerId
                         ?? evt.Checkout?.CustomerId ?? evt.Refund!.CustomerId;

        var tenantId = await subscriptions.FindTenantIdAsync(subscriptionId, customerId, ct);
        if (tenantId is null)
        {
            logger.LogWarning("Stripe event {EventId} ({EventType}) matches no store; ignored.", evt.Id, evt.Type);
            return (WebhookEventOutcome.Ignored, null);
        }

        var claimedTenant = evt.Subscription?.TenantId ?? evt.Invoice?.TenantId ?? evt.Checkout?.TenantId;
        if (claimedTenant is not null && claimedTenant != tenantId)
            return Reject(evt, tenantId.Value, "tenant metadata differs from the store owning the ids");

        using var scope = tenantScope.Begin(tenantId.Value);

        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription is null)
            return (WebhookEventOutcome.Ignored, tenantId);

        if (subscription.StripeCustomerId != customerId)
            return Reject(evt, tenantId.Value, "customer differs from the store's");

        // Found by its customer while the provisioning answer is not saved yet: fail, so the provider retries
        // once it is.
        if (subscription.StripeSubscriptionId is null)
            return Error.Unexpected("billing.webhook_before_provisioning",
                "The store's subscription is still being provisioned.");

        if (subscriptionId is not null && subscriptionId != subscription.StripeSubscriptionId)
            return Reject(evt, tenantId.Value, "subscription differs from the store's");

        if (evt.Checkout is not null)
            return await UsePaymentMethodAsync(evt, subscription, tenantId.Value, ct);

        if (evt.Refund is not null)
        {
            // Reconciliation only: the invoices screen reads amounts from the provider.
            audit.Record(tenantId.Value, evt.Type, $"object={evt.Refund.ObjectId} amountInCents={evt.Refund.AmountInCents} " +
                $"event={evt.Id}", Source);
            return (WebhookEventOutcome.Processed, tenantId);
        }

        var changes = new List<SubscriptionChange>();
        switch (evt.Type)
        {
            case BillingWebhookEventTypes.InvoicePaid:
                changes.AddRange(subscription.RecordPaymentSucceeded(evt.OccurredAt, evt.Invoice!.AmountInCents));
                break;
            case BillingWebhookEventTypes.InvoicePaymentFailed:
                changes.AddRange(subscription.RecordPaymentFailed(evt.OccurredAt, evt.Invoice!.AmountInCents));
                break;
            case BillingWebhookEventTypes.InvoicePaymentActionRequired:
                // 3DS or similar: Stripe e-mails the hosted invoice link; the status comes with the subscription.
                changes.Add(new SubscriptionChange("invoice.payment_action_required", $"{evt.Invoice!.AmountInCents}"));
                break;
            case BillingWebhookEventTypes.SubscriptionTrialWillEnd:
                changes.Add(new SubscriptionChange("subscription.trial_will_end", $"trialEnd={evt.Subscription!.TrialEndsAt:O}"));
                break;
        }

        // Status, period, add-ons and discounts: always from the subscription (fresh when the provider was asked).
        if (evt.Subscription is not null)
            changes.AddRange(subscription.Apply(evt.Subscription));

        foreach (var change in changes)
            audit.Record(tenantId.Value, change.Action, $"{change.Detail} event={evt.Id}", Source);

        return (WebhookEventOutcome.Processed, tenantId);
    }

    /// <summary>
    /// A payment method saved through Checkout (setup mode) becomes the default and settles the open invoice. A
    /// provider failure fails the event, so Stripe retries it; every step is idempotent.
    /// </summary>
    private async Task<Result<(WebhookEventOutcome Outcome, Guid? TenantId)>> UsePaymentMethodAsync(
        BillingWebhookEvent evt, TenantSubscription subscription, Guid tenantId, CancellationToken ct)
    {
        var setupIntentId = evt.Checkout!.SetupIntentId;
        if (setupIntentId is null)
            return Reject(evt, tenantId, "setup session without a setup intent");

        var used = await gateway.UsePaymentMethodAsync(
            subscription.StripeCustomerId!, subscription.StripeSubscriptionId!, setupIntentId, ct);
        if (used.IsFailure)
            return used.Error;

        audit.Record(tenantId, "payment_method.saved", $"session={evt.Checkout.SessionId} event={evt.Id}", Source);
        return (WebhookEventOutcome.Processed, tenantId);
    }

    private (WebhookEventOutcome, Guid?) Reject(BillingWebhookEvent evt, Guid tenantId, string reason)
    {
        logger.LogWarning("Stripe event {EventId} ({EventType}) rejected for tenant {TenantId}: {Reason}.",
            evt.Id, evt.Type, tenantId, reason);
        audit.Record(tenantId, "webhook.rejected", $"event={evt.Id} type={evt.Type} reason={reason}", Source);
        return (WebhookEventOutcome.Rejected, tenantId);
    }
}
