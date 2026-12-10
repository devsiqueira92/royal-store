using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Subscriptions.Queries;

public sealed record GetMySubscriptionQuery : IRequest<Result<SubscriptionResponse>>;

public sealed class GetMySubscriptionQueryHandler(
    ITenantSubscriptionRepository subscriptions,
    IBillingCatalogRepository catalog)
    : IRequestHandler<GetMySubscriptionQuery, Result<SubscriptionResponse>>
{
    public async Task<Result<SubscriptionResponse>> Handle(GetMySubscriptionQuery request, CancellationToken ct)
    {
        var subscription = await subscriptions.GetCurrentAsync(ct);
        if (subscription is null)
            return BillingErrors.SubscriptionNotFound;

        var plan = await catalog.GetPlanAsync(subscription.PlanId, ct);
        var coupons = (await catalog.GetCouponsAsync(ct)).ToDictionary(c => c.Id);
        return SubscriptionResponse.From(subscription, plan, coupons);
    }
}
