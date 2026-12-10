using FluentValidation;
using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Commands;

/// <summary>
/// Redeems a campaign coupon by code. The stacking rule is the aggregate's (a non-stackable campaign is refused
/// while a lifetime discount is in force). The provider subscription is then set to every coupon in force, so
/// applying a campaign never drops the lifetime discount.
/// </summary>
public sealed record RedeemCouponCommand(string Code) : IRequest<Result<SubscriptionDiscountResponse>>;

public sealed class RedeemCouponValidator : AbstractValidator<RedeemCouponCommand>
{
    public RedeemCouponValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(40);
}

public sealed class RedeemCouponCommandHandler(
    ITenantSubscriptionRepository subscriptions,
    IBillingCatalogRepository catalog,
    IBillingGateway gateway,
    IBillingAuditLog audit,
    IUnitOfWork unitOfWork,
    ITenantContext tenantContext,
    TimeProvider timeProvider)
    : IRequestHandler<RedeemCouponCommand, Result<SubscriptionDiscountResponse>>
{
    public async Task<Result<SubscriptionDiscountResponse>> Handle(RedeemCouponCommand command, CancellationToken ct)
    {
        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription is null)
            return BillingErrors.SubscriptionNotFound;

        var coupon = await catalog.GetCouponByCodeAsync(command.Code.Trim().ToUpperInvariant(), ct);
        if (coupon is null)
            return BillingErrors.CouponNotFound;

        var now = timeProvider.GetUtcNow();
        var redeemable = coupon.EnsureRedeemable(now);
        if (redeemable.IsFailure)
            return redeemable.Error;

        var granted = subscription.GrantDiscount(coupon, now);
        if (granted.IsFailure)
            return granted.Error;

        // Still provisioning: the coupon goes on the subscription when it is created.
        if (subscription.IsChangeable)
        {
            var applied = await gateway.ApplyCouponAsync(subscription.StripeSubscriptionId!, subscription.CouponIdsInForce, ct);
            if (applied.IsFailure)
                return applied.Error;
        }

        await unitOfWork.SaveChangesAsync(ct);

        audit.Record(tenantContext.TenantId, "coupon.applied",
            $"coupon={coupon.Code} kind={coupon.Kind} percentOff={coupon.PercentOff} " +
            $"amountOffInCents={coupon.AmountOffInCents} duration={coupon.Duration} months={coupon.DurationInMonths}");
        return SubscriptionDiscountResponse.From(granted.Value, coupon);
    }
}
