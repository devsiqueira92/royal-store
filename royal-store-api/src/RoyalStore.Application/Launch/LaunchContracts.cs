using RoyalStore.Domain.Launch;

namespace RoyalStore.Application.Launch;

/// <summary>The text to accept, and the version to send back with the signup.</summary>
public sealed record LaunchTermsResponse(int Version, string Text);

/// <param name="Visits">Browsers that opened the page.</param>
/// <param name="Signups">Stores signed up now. Who cancelled is not counted.</param>
public sealed record LaunchStatsResponse(int Visits, int Signups);

public sealed record LaunchSignupResponse(
    Guid Id, string StoreName, string? Email, string? Phone, int TermsVersion, DateTimeOffset AcceptedAt)
{
    public static LaunchSignupResponse From(LaunchSignup signup) => new(
        signup.Id, signup.StoreName, signup.Email, signup.Phone, signup.TermsVersion, signup.AcceptedAt);
}

/// <summary>Keyset key of the signups: newest first, then by <see cref="Id"/>.</summary>
public sealed record LaunchSignupsCursor(DateTimeOffset AcceptedAt, Guid Id);
