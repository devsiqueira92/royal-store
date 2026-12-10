using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// Takes an integration off the subscription (prorated). The integration stays usable until the provider
/// confirms the item is gone.
/// </summary>
public sealed record RemoveIntegrationAddonCommand(string AddonCode) : IRequest<Result<SubscriptionAddonResponse>>;

public sealed class RemoveIntegrationAddonCommandHandler(
    ITenantSubscriptionRepository subscriptions,
    IBillingGateway gateway,
    IBillingAuditLog audit,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext)
    : IRequestHandler<RemoveIntegrationAddonCommand, Result<SubscriptionAddonResponse>>
{
    public async Task<Result<SubscriptionAddonResponse>> Handle(RemoveIntegrationAddonCommand command, CancellationToken ct)
    {
        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription is null)
            return BillingErrors.SubscriptionNotFound;

        var removal = subscription.RequestAddonRemoval(command.AddonCode.Trim().ToUpperInvariant());
        if (removal.IsFailure)
            return removal.Error;

        var item = removal.Value;
        var removed = await gateway.RemoveIntegrationAddonAsync(item.StripeSubscriptionItemId!, ct);
        if (removed.IsFailure)
            return removed.Error;

        await unitOfWork.SaveChangesAsync(ct);

        audit.Record(tenantContext.TenantId, "addon.removal_requested",
            $"addon={item.AddonCode} amountInCents={item.AmountInCents}");
        return SubscriptionAddonResponse.From(item);
    }
}
