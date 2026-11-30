using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Preferences.Queries.GetMyPreferences;

public sealed class GetMyPreferencesQueryHandler(
    ICurrentUserService currentUserService,
    IUserPreferencesRepository preferencesRepository)
    : IRequestHandler<GetMyPreferencesQuery, Result<PreferencesResponse?>>
{
    public async Task<Result<PreferencesResponse?>> Handle(
        GetMyPreferencesQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var preferences = await preferencesRepository.GetByUserIdAsync(userId, cancellationToken);

        return Result<PreferencesResponse?>.Success(
            preferences is null ? null : PreferencesResponse.From(preferences));
    }
}
