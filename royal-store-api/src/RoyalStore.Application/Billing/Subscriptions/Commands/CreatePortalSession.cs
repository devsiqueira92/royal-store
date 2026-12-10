using MediatR;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// A Stripe Customer Portal link, where the store adds or changes its card and pays open invoices. Card data is
/// typed on Stripe's page only: it never reaches the platform (PCI-DSS).
/// </summary>
public sealed record CreatePortalSessionCommand : IRequest<Result<PortalSessionResponse>>;

public sealed class CreatePortalSessionCommandHandler(
    ITenantSubscriptionRepository subscriptions,
    IBillingGateway gateway,
    IOptions<BillingOptions> options)
    : IRequestHandler<CreatePortalSessionCommand, Result<PortalSessionResponse>>
{
    public async Task<Result<PortalSessionResponse>> Handle(CreatePortalSessionCommand request, CancellationToken ct)
    {
        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription?.StripeCustomerId is null)
            return BillingErrors.SubscriptionNotFound;

        var url = await gateway.CreatePortalSessionAsync(subscription.StripeCustomerId, options.Value.PortalReturnUrl, ct);
        return url.IsFailure ? url.Error : new PortalSessionResponse(url.Value);
    }
}
