using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Application.Accounts.Preferences.Common;
using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Preferences.Commands.CreateMyPreferences;

public sealed class CreateMyPreferencesCommandHandler(
    ICurrentUserService currentUserService,
    ITenantContext tenantContext,
    IUserPreferencesRepository preferencesRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateMyPreferencesCommand, Result<PreferencesResponse>>
{
    public async Task<Result<PreferencesResponse>> Handle(
        CreateMyPreferencesCommand command,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        if (await preferencesRepository.GetByUserIdAsync(userId, cancellationToken) is not null)
            return Error.Conflict("preferences.already_exists", "Preferences already exist; update them instead.");

        var values = PreferencesValues.From(command);
        if (values.IsFailure)
            return values.Error;

        var preferences = UserPreferences.Create(
            tenantContext.TenantId,
            userId,
            values.Value.Channels,
            values.Value.ProductNotifications,
            values.Value.Theme,
            values.Value.Language,
            values.Value.TimeZone,
            values.Value.UseLoyalty ?? true,
            values.Value.MaxInstallments ?? UserPreferences.DefaultMaxInstallments);
        if (preferences.IsFailure)
            return preferences.Error;

        await preferencesRepository.AddAsync(preferences.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PreferencesResponse.From(preferences.Value);
    }
}
