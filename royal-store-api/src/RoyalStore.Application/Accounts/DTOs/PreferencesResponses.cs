using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Accounts;

namespace RoyalStore.Application.Accounts.DTOs;

public sealed record NotificationChannelsDto(bool Email, bool Whatsapp, bool Browser);

public sealed record ProductNotificationsDto(bool Newsletter, bool WeeklyReports, bool Offers);

/// <summary>
/// Mirrors the frontend's AccountPreferences: product notifications travel as "communication",
/// the name the page already uses.
/// </summary>
public sealed record PreferencesResponse(
    NotificationChannelsDto Notifications,
    ProductNotificationsDto Communication,
    string Theme,
    string Language,
    string TimeZone,
    bool UseLoyalty,
    int MaxInstallments)
{
    public static PreferencesResponse From(UserPreferences preferences) =>
        new(
            new NotificationChannelsDto(
                preferences.NotificationChannels.Email,
                preferences.NotificationChannels.Whatsapp,
                preferences.NotificationChannels.Browser),
            new ProductNotificationsDto(
                preferences.ProductNotifications.Newsletter,
                preferences.ProductNotifications.WeeklyReports,
                preferences.ProductNotifications.Offers),
            ApiNames.Of(preferences.Theme),
            ApiNames.Of(preferences.Language),
            preferences.TimeZone,
            preferences.UseLoyalty,
            preferences.MaxInstallments);
}

/// <summary>"user" or "tenant" (the whole store).</summary>
public sealed record AccountDeletionResponse(DateTimeOffset ScheduledFor, string Scope);
