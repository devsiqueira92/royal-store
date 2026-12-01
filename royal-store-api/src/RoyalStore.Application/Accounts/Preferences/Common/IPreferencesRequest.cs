using RoyalStore.Application.Accounts.Common;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Preferences.Common;

/// <summary>The body shared by create and update — the frontend sends the whole form either way.</summary>
public interface IPreferencesRequest
{
    NotificationChannelsDto Notifications { get; }
    ProductNotificationsDto Communication { get; }
    string Theme { get; }
    string Language { get; }
    string TimeZone { get; }

    /// <summary>Optional so older clients keep working: null creates with it on, and an update keeps
    /// what is stored.</summary>
    bool? UseLoyalty { get; }

    /// <summary>Optional like <see cref="UseLoyalty"/>: null creates with 12, an update keeps what is stored.</summary>
    int? MaxInstallments { get; }
}

/// <summary>Turns the wire shape into domain values; validation already ran, so this only fails on bypass.</summary>
internal sealed record PreferencesValues(
    NotificationChannels Channels,
    ProductNotifications ProductNotifications,
    ThemePreference Theme,
    LanguagePreference Language,
    string TimeZone,
    bool? UseLoyalty,
    int? MaxInstallments)
{
    public static Result<PreferencesValues> From(IPreferencesRequest request)
    {
        if (!ApiNames.TryParse<ThemePreference>(request.Theme, out var theme))
            return Error.Validation("preferences.invalid_theme", "Theme is invalid.");

        if (!ApiNames.TryParse<LanguagePreference>(request.Language, out var language))
            return Error.Validation("preferences.invalid_language", "Language is invalid.");

        return new PreferencesValues(
            new NotificationChannels(request.Notifications.Email, request.Notifications.Whatsapp, request.Notifications.Browser),
            new ProductNotifications(request.Communication.Newsletter, request.Communication.WeeklyReports, request.Communication.Offers),
            theme,
            language,
            request.TimeZone,
            request.UseLoyalty,
            request.MaxInstallments);
    }
}
