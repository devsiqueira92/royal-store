using FluentValidation;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Accounts;

namespace RoyalStore.Application.Accounts.Preferences.Common;

/// <summary>Rules of the preferences body, shared by the create and update validators.</summary>
public abstract class PreferencesRequestValidator<T> : AbstractValidator<T> where T : IPreferencesRequest
{
    protected PreferencesRequestValidator()
    {
        RuleFor(x => x.Notifications)
            .NotNull().WithErrorCode("preferences.channels_required").WithMessage("Notification channels are required.");

        RuleFor(x => x.Communication)
            .NotNull().WithErrorCode("preferences.product_notifications_required")
            .WithMessage("Product notifications are required.");

        RuleFor(x => x.Theme)
            .Must(ApiNames.IsName<ThemePreference>).WithErrorCode("preferences.invalid_theme")
            .WithMessage("Theme must be light, dark or system.");

        RuleFor(x => x.Language)
            .Must(ApiNames.IsName<LanguagePreference>).WithErrorCode("preferences.invalid_language")
            .WithMessage("Language must be pt or en.");

        RuleFor(x => x.TimeZone)
            .NotEmpty().WithErrorCode("preferences.time_zone_required").WithMessage("Time zone is required.")
            .MaximumLength(UserPreferences.TimeZoneMaxLength)
            .Must(zone => zone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zone.Trim(), out _))
            .WithErrorCode("preferences.invalid_time_zone").WithMessage("Time zone is invalid.");

        RuleFor(x => x.MaxInstallments)
            .InclusiveBetween(UserPreferences.MinInstallments, UserPreferences.MaxInstallmentsLimit)
            .WithErrorCode("preferences.invalid_max_installments")
            .WithMessage($"Max installments must be between {UserPreferences.MinInstallments} and {UserPreferences.MaxInstallmentsLimit}.")
            .When(x => x.MaxInstallments is not null);
    }
}
