using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Billing.Queries.GetBillingProfile;

public sealed class GetBillingProfileQueryHandler(IBillingProfileRepository billingProfileRepository)
    : IRequestHandler<GetBillingProfileQuery, Result<BillingProfileResponse?>>
{
    public async Task<Result<BillingProfileResponse?>> Handle(
        GetBillingProfileQuery request,
        CancellationToken cancellationToken)
    {
        var profile = await billingProfileRepository.GetCurrentAsync(cancellationToken);

        return Result<BillingProfileResponse?>.Success(
            profile is null ? null : BillingProfileResponse.From(profile));
    }
}
