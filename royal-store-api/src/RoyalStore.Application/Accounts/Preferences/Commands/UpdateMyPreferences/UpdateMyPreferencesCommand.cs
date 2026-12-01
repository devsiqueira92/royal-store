using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Application.Accounts.Preferences.Common;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Preferences.Commands.UpdateMyPreferences;

public sealed record UpdateMyPreferencesCommand(
    NotificationChannelsDto Notifications,
    ProductNotificationsDto Communication,
    string Theme,
    string Language,
    string TimeZone,
    bool? UseLoyalty = null,
    int? MaxInstallments = null) : IRequest<Result<PreferencesResponse>>, IPreferencesRequest;
