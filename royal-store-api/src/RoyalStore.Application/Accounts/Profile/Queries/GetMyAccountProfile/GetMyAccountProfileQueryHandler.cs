using MediatR;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Profile.Queries.GetMyAccountProfile;

public sealed class GetMyAccountProfileQueryHandler(
    ICurrentUserService currentUserService,
    IIdentityService identityService,
    IProfileRepository profileRepository)
    : IRequestHandler<GetMyAccountProfileQuery, Result<AccountProfileResponse>>
{
    public async Task<Result<AccountProfileResponse>> Handle(
        GetMyAccountProfileQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var user = await identityService.FindByIdAsync(userId);
        if (user is null)
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var roles = await identityService.GetRolesAsync(user);
        var profile = await profileRepository.GetByUserIdAsync(userId, cancellationToken);

        return AccountProfileResponse.From(user, profile, roles.FirstOrDefault() ?? string.Empty);
    }
}
