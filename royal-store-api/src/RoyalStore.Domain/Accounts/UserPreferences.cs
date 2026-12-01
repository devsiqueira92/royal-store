using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Accounts;

public enum ThemePreference
{
    Light = 1,
    Dark = 2,
    System = 3,
}

public enum LanguagePreference
{
    Pt = 1,
    En = 2,
}

/// <summary>Channels the store may use to alert the user (stock, sales, security).</summary>
public sealed record NotificationChannels(bool Email, bool Whatsapp, bool Browser)
{
    public static NotificationChannels Default { get; } = new(Email: true, Whatsapp: false, Browser: false);
}

/// <summary>Product communication the user opted into ("E-mails do produto").</summary>
public sealed record ProductNotifications(bool Newsletter, bool WeeklyReports, bool Offers)
{
    public static ProductNotifications Default { get; } = new(Newsletter: false, WeeklyReports: false, Offers: false);
}

/// <summary>Per-user settings of the account page's Preferences tab (068). One per user.</summary>
public sealed class UserPreferences : Entity, IAuditableEntity
{
    public const int TimeZoneMaxLength = 64;
    public const int DefaultMaxInstallments = 12;
    public const int MinInstallments = 1;
    public const int MaxInstallmentsLimit = 24;

    public Guid TenantId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public NotificationChannels NotificationChannels { get; private set; } = NotificationChannels.Default;
    public ProductNotifications ProductNotifications { get; private set; } = ProductNotifications.Default;
    public ThemePreference Theme { get; private set; } = ThemePreference.System;
    public LanguagePreference Language { get; private set; } = LanguagePreference.Pt;

    /// <summary>IANA id, e.g. <c>America/Sao_Paulo</c>.</summary>
    public string TimeZone { get; private set; } = string.Empty;

    /// <summary>Whether this user works with the loyalty program: off hides the "Fidelidade" entry
    /// from the side menu. Chosen in the initial setup; preferences saved before it existed keep it on.</summary>
    public bool UseLoyalty { get; private set; } = true;

    /// <summary>Most installments the store accepts on a credit card sale (1 = paid in full only).
    /// The checkout offers 1x up to this. Defaults to 12.</summary>
    public int MaxInstallments { get; private set; } = DefaultMaxInstallments;

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private UserPreferences() : base(Guid.NewGuid()) { }

    private UserPreferences(Guid tenantId, string userId) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        UserId = userId;
    }

    public static Result<UserPreferences> Create(Guid tenantId, string userId,
        NotificationChannels channels, ProductNotifications productNotifications,
        ThemePreference theme, LanguagePreference language, string timeZone, bool useLoyalty,
        int maxInstallments)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("preferences.tenant_required", "Tenant identifier is required.");

        if (string.IsNullOrWhiteSpace(userId))
            return Error.Validation("preferences.user_required", "User identifier is required.");

        var preferences = new UserPreferences(tenantId, userId);
        var update = preferences.Update(channels, productNotifications, theme, language, timeZone, useLoyalty,
            maxInstallments);
        return update.IsSuccess ? preferences : update.Error;
    }

    public Result Update(NotificationChannels channels, ProductNotifications productNotifications,
        ThemePreference theme, LanguagePreference language, string timeZone, bool useLoyalty,
        int maxInstallments)
    {
        if (channels is null)
            return Result.Failure(Error.Validation("preferences.channels_required", "Notification channels are required."));

        if (productNotifications is null)
            return Result.Failure(Error.Validation("preferences.product_notifications_required",
                "Product notifications are required."));

        if (!Enum.IsDefined(theme))
            return Result.Failure(Error.Validation("preferences.invalid_theme", "Theme is invalid."));

        if (!Enum.IsDefined(language))
            return Result.Failure(Error.Validation("preferences.invalid_language", "Language is invalid."));

        var zone = timeZone?.Trim() ?? string.Empty;
        if (zone.Length is 0 or > TimeZoneMaxLength || !TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _))
            return Result.Failure(Error.Validation("preferences.invalid_time_zone", "Time zone is invalid."));

        if (maxInstallments is < MinInstallments or > MaxInstallmentsLimit)
            return Result.Failure(Error.Validation("preferences.invalid_max_installments",
                $"Max installments must be between {MinInstallments} and {MaxInstallmentsLimit}."));

        NotificationChannels = channels;
        ProductNotifications = productNotifications;
        Theme = theme;
        Language = language;
        TimeZone = zone;
        UseLoyalty = useLoyalty;
        MaxInstallments = maxInstallments;

        return Result.Success();
    }
}
