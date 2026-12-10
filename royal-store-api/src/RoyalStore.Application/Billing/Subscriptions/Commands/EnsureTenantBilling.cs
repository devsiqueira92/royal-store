using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// Brings the current store in line with the billing rules, for stores that predate them: enrolls a store with no
/// subscription in the default plan (registered-at = the store's creation), and grants the founder discount to an
/// eligible store that lacks it, pushing it to the provider when the subscription already exists there. Run by the
/// provisioning worker, inside the store's tenant scope, before provisioning. Does nothing once in line.
/// </summary>
public sealed record EnsureTenantBillingCommand : IRequest<Result>;

public sealed class EnsureTenantBillingCommandHandler(
    ITenantSubscriptionRepository subscriptions,
    ITenantRepository tenants,
    ITenantBillingContactReader contacts,
    TenantBillingEnrollment enrollment,
    IBillingGateway gateway,
    IBillingAuditLog audit,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    TimeProvider timeProvider)
    : IRequestHandler<EnsureTenantBillingCommand, Result>
{
    private const string Source = "billing-backfill";

    public async Task<Result> Handle(EnsureTenantBillingCommand request, CancellationToken ct)
    {
        var tenantId = tenantContext.TenantId;
        var subscription = await subscriptions.GetCurrentAsync(ct);

        // Already enrolled with its lifetime discount (founder or not, nothing left to decide).
        if (subscription is not null && subscription.Discounts.Any(d => d.IsInForce && d.Kind == CouponKind.Lifetime))
            return Result.Success();

        var tenant = await tenants.FindByIdAsync(tenantId, ct);
        if (tenant is null)
            return Result.Success();

        if (subscription is null)
            return await EnrollAsync(tenant.Id, tenant.CreatedAt, ct);

        var email = subscription.BillingEmail;
        var discount = await enrollment.GrantFounderIfEligibleAsync(
            subscription, email, tenant.CreatedAt, timeProvider.GetUtcNow(), ct);
        if (discount is null)
            return Result.Success();

        // Still provisioning: the coupon goes on the subscription when it is created.
        if (subscription.IsChangeable)
        {
            var applied = await gateway.ApplyCouponAsync(subscription.StripeSubscriptionId!, subscription.CouponIdsInForce, ct);
            if (applied.IsFailure)
                return applied;
        }

        await unitOfWork.SaveChangesAsync(ct);
        audit.Record(tenantId, "coupon.founder_granted", $"coupon={discount.CouponCode} registeredAt={tenant.CreatedAt:O}", Source);
        return Result.Success();
    }

    private async Task<Result> EnrollAsync(Guid tenantId, DateTimeOffset registeredAt, CancellationToken ct)
    {
        var email = await contacts.GetBillingEmailAsync(tenantId, ct);
        if (string.IsNullOrWhiteSpace(email))
            return Result.Failure(Error.Validation("subscription.no_billing_email", "The store has no admin e-mail to bill."));

        var subscription = await enrollment.EnrollAsync(tenantId, email, registeredAt, ct);
        if (subscription is null)
            return Result.Success(); // No default plan yet: logged by the enrollment, retried next round.

        await unitOfWork.SaveChangesAsync(ct);
        audit.Record(tenantId, "subscription.enrolled",
            $"plan={subscription.PlanCode} registeredAt={registeredAt:O} " +
            $"coupons={string.Join(',', subscription.Discounts.Select(d => d.CouponCode))}", Source);
        return Result.Success();
    }
}
