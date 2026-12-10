using MediatR;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// Creates the current store's provider customer and trial subscription, if still pending. Run by the
/// provisioning worker inside the store's tenant scope. Each step is saved before the next, and each provider
/// call is idempotent per store, so a run cut short is simply resumed. Nothing happens before
/// <see cref="BillingOptions.ActivationDate"/>: the trial would otherwise start before billing does.
/// </summary>
/// <returns>True when the store was provisioned now.</returns>
public sealed record ProvisionTenantSubscriptionCommand : IRequest<Result<bool>>;

public sealed class ProvisionTenantSubscriptionCommandHandler(
    ITenantSubscriptionRepository subscriptions,
    ITenantRepository tenants,
    IBillingProfileRepository billingProfiles,
    IBillingGateway gateway,
    IBillingAuditLog audit,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    IOptions<BillingOptions> options,
    TimeProvider timeProvider)
    : IRequestHandler<ProvisionTenantSubscriptionCommand, Result<bool>>
{
    private const string Source = "provisioning";

    public async Task<Result<bool>> Handle(ProvisionTenantSubscriptionCommand request, CancellationToken ct)
    {
        if (!options.Value.IsBillingActive(timeProvider.GetUtcNow()))
            return false;

        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription is not { Status: SubscriptionStatus.PendingProvisioning }
            || subscription.ProvisioningAttempts >= options.Value.MaxProvisioningAttempts)
            return false;

        var tenantId = tenantContext.TenantId;
        var tenant = await tenants.FindByIdAsync(tenantId, ct);
        if (tenant is null)
            return false;

        if (subscription.StripeCustomerId is null)
        {
            var customer = await gateway.CreateCustomerAsync(
                new BillingCustomer(tenantId, tenant.StoreName, subscription.BillingEmail), ct);
            if (customer.IsFailure)
                return await FailAsync(subscription, customer.Error, ct);

            var link = subscription.LinkCustomer(customer.Value);
            if (link.IsFailure)
                return await FailAsync(subscription, link.Error, ct);

            await unitOfWork.SaveChangesAsync(ct);
        }

        var created = await gateway.CreateBaseSubscriptionAsync(new BaseSubscriptionRequest(
            tenantId,
            subscription.StripeCustomerId!,
            subscription.StripePriceId,
            subscription.TrialDays,
            subscription.CouponIdsInForce), ct);
        if (created.IsFailure)
            return await FailAsync(subscription, created.Error, ct);

        var completed = subscription.CompleteProvisioning(created.Value);
        if (completed.IsFailure)
            return await FailAsync(subscription, completed.Error, ct);

        // The invoices screen reads the customer from the billing profile.
        var profile = await billingProfiles.GetCurrentAsync(ct);
        if (profile is { ExternalCustomerId: null })
            profile.LinkExternalCustomer(subscription.StripeCustomerId!);

        await unitOfWork.SaveChangesAsync(ct);

        audit.Record(tenantId, "subscription.created",
            $"plan={subscription.PlanCode} status={subscription.Status} trialDays={subscription.TrialDays} " +
            $"coupons={string.Join(',', subscription.Discounts.Select(d => d.CouponCode))}", Source);
        return true;
    }

    private async Task<Result<bool>> FailAsync(TenantSubscription subscription, Error error, CancellationToken ct)
    {
        subscription.RecordProvisioningFailure($"{error.Code}: {error.Message}");
        await unitOfWork.SaveChangesAsync(ct);
        return error;
    }
}
