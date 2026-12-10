using FluentValidation;
using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// Adds an integration to the store's subscription. Answers with the add-on pending: the integration is enabled
/// only when the provider confirms the item (<c>customer.subscription.updated</c>).
/// </summary>
public sealed record AddIntegrationAddonCommand(string AddonCode) : IRequest<Result<SubscriptionAddonResponse>>;

public sealed class AddIntegrationAddonValidator : AbstractValidator<AddIntegrationAddonCommand>
{
    public AddIntegrationAddonValidator() => RuleFor(x => x.AddonCode).NotEmpty().MaximumLength(40);
}

public sealed class AddIntegrationAddonCommandHandler(
    ITenantSubscriptionRepository subscriptions,
    IBillingCatalogRepository catalog,
    IBillingGateway gateway,
    IBillingAuditLog audit,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    TimeProvider timeProvider)
    : IRequestHandler<AddIntegrationAddonCommand, Result<SubscriptionAddonResponse>>
{
    public async Task<Result<SubscriptionAddonResponse>> Handle(AddIntegrationAddonCommand command, CancellationToken ct)
    {
        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription is null)
            return BillingErrors.SubscriptionNotFound;

        var addon = await catalog.GetAddonByCodeAsync(command.AddonCode.Trim().ToUpperInvariant(), ct);
        if (addon is not { IsActive: true })
            return BillingErrors.AddonNotFound;

        var requested = subscription.RequestAddon(addon, timeProvider.GetUtcNow());
        if (requested.IsFailure)
            return requested.Error;

        // Saved before the provider call: its id is the idempotency key of a retry.
        var item = requested.Value;
        await unitOfWork.SaveChangesAsync(ct);

        var created = await gateway.AddIntegrationAddonAsync(
            tenantContext.TenantId, subscription.StripeSubscriptionId!, addon.StripePriceId, item.Id, ct);
        if (created.IsFailure)
        {
            subscription.DiscardAddonRequest(item.Id);
            await unitOfWork.SaveChangesAsync(ct);
            return created.Error;
        }

        subscription.AttachAddonItem(item.Id, created.Value);
        await unitOfWork.SaveChangesAsync(ct);

        audit.Record(tenantContext.TenantId, "addon.requested", $"addon={addon.Code} amountInCents={addon.AmountInCents}");
        return SubscriptionAddonResponse.From(item);
    }
}
