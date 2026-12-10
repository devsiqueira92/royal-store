using MediatR;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// An embedded Stripe Checkout (setup mode), mounted in the app, where the store saves the card its subscription is
/// charged on: before the trial ends, or to settle an open invoice. Card data is typed in Stripe's iframe only
/// (PCI-DSS). Saving completes with the <c>checkout.session.completed</c> webhook, not when the form closes.
/// </summary>
public sealed record CreatePaymentMethodSessionCommand : IRequest<Result<PaymentMethodSessionResponse>>;

public sealed class CreatePaymentMethodSessionCommandHandler(
    ITenantSubscriptionRepository subscriptions,
    IBillingGateway gateway,
    IOptions<BillingOptions> options)
    : IRequestHandler<CreatePaymentMethodSessionCommand, Result<PaymentMethodSessionResponse>>
{
    public const string ReturnQuery = "paymentMethod";

    public async Task<Result<PaymentMethodSessionResponse>> Handle(CreatePaymentMethodSessionCommand request, CancellationToken ct)
    {
        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription?.StripeCustomerId is null)
            return BillingErrors.SubscriptionNotFound;

        if (!subscription.IsChangeable)
            return Error.Validation("subscription.not_changeable", "The subscription cannot be changed now.");

        var returnUrl = options.Value.PortalReturnUrl;
        var separator = returnUrl.Contains('?') ? '&' : '?';
        var session = await gateway.CreatePaymentMethodSessionAsync(subscription.TenantId, subscription.StripeCustomerId,
            $"{returnUrl}{separator}{ReturnQuery}=saved", ct);
        return session.IsFailure
            ? session.Error
            : new PaymentMethodSessionResponse(session.Value.ClientSecret, session.Value.PublishableKey);
    }
}
