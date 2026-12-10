using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Billing.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Billing.Catalog.Queries;

/// <summary>The integrations a store can switch on.</summary>
public sealed record GetAvailableAddonsQuery : IRequest<Result<IReadOnlyList<AddonCatalogItemResponse>>>;

public sealed class GetAvailableAddonsQueryHandler(IBillingCatalogRepository catalog)
    : IRequestHandler<GetAvailableAddonsQuery, Result<IReadOnlyList<AddonCatalogItemResponse>>>
{
    public async Task<Result<IReadOnlyList<AddonCatalogItemResponse>>> Handle(GetAvailableAddonsQuery request,
        CancellationToken ct)
    {
        var addons = await catalog.GetAddonsAsync(activeOnly: true, ct);
        return Result<IReadOnlyList<AddonCatalogItemResponse>>.Success(
            addons.Select(AddonCatalogItemResponse.From).ToList());
    }
}

/// <summary>The whole catalog, for the platform admin.</summary>
public sealed record GetBillingCatalogQuery : IRequest<Result<BillingCatalogResponse>>;

public sealed class GetBillingCatalogQueryHandler(IBillingCatalogRepository catalog)
    : IRequestHandler<GetBillingCatalogQuery, Result<BillingCatalogResponse>>
{
    public async Task<Result<BillingCatalogResponse>> Handle(GetBillingCatalogQuery request, CancellationToken ct)
    {
        var plans = await catalog.GetPlansAsync(ct);
        var addons = await catalog.GetAddonsAsync(activeOnly: false, ct);
        var coupons = await catalog.GetCouponsAsync(ct);

        return new BillingCatalogResponse(
            plans.Select(PlanResponse.From).ToList(),
            addons.Select(AddonCatalogItemResponse.From).ToList(),
            coupons.Select(CouponResponse.From).ToList());
    }
}
