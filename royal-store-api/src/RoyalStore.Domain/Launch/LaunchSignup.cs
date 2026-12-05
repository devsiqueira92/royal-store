using System.Text.RegularExpressions;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Launch;

/// <summary>A store that asked to be told about the launch, with the proof of its consent. Belongs to no tenant: the
/// store has no account yet. Withdrawing the consent deletes the row.</summary>
public sealed partial class LaunchSignup : Entity
{
    public const int StoreNameMaxLength = 150;
    public const int EmailMaxLength = 256;

    public string StoreName { get; private set; } = string.Empty;

    /// <summary>At least one of this and <see cref="Phone"/> is there.</summary>
    public string? Email { get; private set; }

    /// <summary>Brazilian, digits only, with the area code.</summary>
    public string? Phone { get; private set; }

    /// <summary>The <see cref="LaunchTerms"/> accepted.</summary>
    public int TermsVersion { get; private set; }

    public DateTimeOffset AcceptedAt { get; private set; }

    private LaunchSignup() : base(Guid.NewGuid()) { }

    public static Result<LaunchSignup> Create(
        string? storeName, string? email, string? phone, int? termsVersion, DateTimeOffset now)
    {
        storeName = storeName?.Trim();
        email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        phone = string.IsNullOrWhiteSpace(phone) ? null : string.Concat(phone.Where(char.IsAsciiDigit));

        if (string.IsNullOrEmpty(storeName) || storeName.Length > StoreNameMaxLength)
            return Error.Validation("launch.store_name_invalid",
                $"Store name is required and must not exceed {StoreNameMaxLength} characters.");

        if (email is null && phone is null)
            return Error.Validation("launch.contact_required", "An email or a phone is required.");

        if (email is not null && (email.Length > EmailMaxLength || !EmailFormat().IsMatch(email)))
            return Error.Validation("launch.email_invalid", "Email must be a valid email address.");

        if (phone is not null && !PhoneFormat().IsMatch(phone))
            return Error.Validation("launch.phone_invalid", "Phone must be a Brazilian number with the area code.");

        if (termsVersion is null)
            return Error.Validation("launch.consent_required", "The consent is required.");

        // The version is the one that was on the screen. Another published meanwhile is another text.
        if (termsVersion != LaunchTerms.Current.Version)
            return Error.Conflict("launch.terms_outdated", "The consent text changed. Read the current one.");

        return new LaunchSignup
        {
            StoreName = storeName,
            Email = email,
            Phone = phone,
            TermsVersion = termsVersion.Value,
            AcceptedAt = now,
        };
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$")]
    private static partial Regex EmailFormat();

    /// <summary>Area code (11 to 99, no zero) and a landline, or a mobile starting with 9. Same rule as the front.</summary>
    [GeneratedRegex(@"^[1-9]{2}9?[0-9]{8}$")]
    private static partial Regex PhoneFormat();
}
