using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// Cancels the subscription at the end of the paid period (<c>Cancel</c> true), or withdraws that cancellation.
/// Nothing is refunded and the store keeps access until the period ends; the provider then ends the subscription
/// and <c>customer.subscription.deleted</c> records it.
/// </summary>
public sealed record SetSubscriptionCancellationCommand(bool Cancel) : IRequest<Result>;

public sealed class SetSubscriptionCancellationCommandHandler(
    ITenantSubscriptionRepository subscriptions,
    IBillingGateway gateway,
    IBillingAuditLog audit,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    TimeProvider timeProvider)
    : IRequestHandler<SetSubscriptionCancellationCommand, Result>
{
    public async Task<Result> Handle(SetSubscriptionCancellationCommand command, CancellationToken ct)
    {
        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription is null)
            return Result.Failure(BillingErrors.SubscriptionNotFound);

        var changed = subscription.SetCancelAtPeriodEnd(command.Cancel, timeProvider.GetUtcNow());
        if (changed.IsFailure)
            return changed;

        var provider = await gateway.SetCancelAtPeriodEndAsync(subscription.StripeSubscriptionId!, command.Cancel, ct);
        if (provider.IsFailure)
            return Result.Failure(provider.Error);

        if (provider.Value is { } snapshot)
            subscription.Apply(snapshot);

        await unitOfWork.SaveChangesAsync(ct);

        audit.Record(tenantContext.TenantId,
            command.Cancel ? "subscription.cancellation_scheduled" : "subscription.cancellation_withdrawn",
            $"periodEndsAt={subscription.CurrentPeriodEndsAt:O}");
        return Result.Success();
    }
}
