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
