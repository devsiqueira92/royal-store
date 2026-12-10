using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// Pays an open invoice inside the app: the Payment Element is mounted with the invoice's payment, so card data
/// and 3DS stay in Stripe's iframe (PCI-DSS). The invoice must belong to the caller's store; the payment is
/// recorded when <c>invoice.paid</c> arrives.
/// </summary>
public sealed record CreateInvoicePaymentCommand(string InvoiceId) : IRequest<Result<InvoicePaymentResponse>>;

public sealed class CreateInvoicePaymentCommandHandler(ITenantSubscriptionRepository subscriptions, IBillingGateway gateway)
    : IRequestHandler<CreateInvoicePaymentCommand, Result<InvoicePaymentResponse>>
{
    public async Task<Result<InvoicePaymentResponse>> Handle(CreateInvoicePaymentCommand command, CancellationToken ct)
    {
        var invoiceId = command.InvoiceId.Trim();
        if (!invoiceId.StartsWith("in_", StringComparison.Ordinal))
            return BillingErrors.InvoiceNotFound;

        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription?.StripeCustomerId is null)
            return BillingErrors.SubscriptionNotFound;

        var payment = await gateway.CreateInvoicePaymentAsync(subscription.StripeCustomerId, invoiceId, ct);
        return payment.IsFailure
            ? payment.Error
            : new InvoicePaymentResponse(payment.Value.ClientSecret, payment.Value.PublishableKey,
                payment.Value.AmountInCents, payment.Value.Currency);
    }
}
