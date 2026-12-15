using MediatR;
using RoyalStore.Application.Abstractions.Billing;

namespace RoyalStore.Application.Billing.Subscriptions.Queries;

/// <summary>Codes of the add-ons the current store may use (e.g. FISCAL-NFE). Any of its users may ask.</summary>
public sealed record GetUsableAddonsQuery : IRequest<IReadOnlyList<string>>;

public sealed class GetUsableAddonsQueryHandler(ITenantAddonAccess addonAccess)
    : IRequestHandler<GetUsableAddonsQuery, IReadOnlyList<string>>
{
    public Task<IReadOnlyList<string>> Handle(GetUsableAddonsQuery request, CancellationToken ct) =>
        addonAccess.GetUsableCodesAsync(ct);
}
