using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Application.Accounts.Preferences.Common;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Preferences.Commands.UpdateMyPreferences;

public sealed class UpdateMyPreferencesCommandHandler(
    ICurrentUserService currentUserService,
    IUserPreferencesRepository preferencesRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateMyPreferencesCommand, Result<PreferencesResponse>>
{
    public async Task<Result<PreferencesResponse>> Handle(
        UpdateMyPreferencesCommand command,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var preferences = await preferencesRepository.GetByUserIdAsync(userId, cancellationToken);
        if (preferences is null)
            return Error.NotFound("preferences.not_found", "Preferences were not created yet.");

        var values = PreferencesValues.From(command);
        if (values.IsFailure)
            return values.Error;

        var update = preferences.Update(
            values.Value.Channels,
            values.Value.ProductNotifications,
            values.Value.Theme,
            values.Value.Language,
            values.Value.TimeZone,
            values.Value.UseLoyalty ?? preferences.UseLoyalty,
            values.Value.MaxInstallments ?? preferences.MaxInstallments);
        if (update.IsFailure)
            return update.Error;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PreferencesResponse.From(preferences);
    }
}
