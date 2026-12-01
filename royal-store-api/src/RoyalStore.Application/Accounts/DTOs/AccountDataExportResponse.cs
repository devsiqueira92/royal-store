using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Accounts.DTOs;

/// <summary>
/// Copy of everything the platform keeps about the signed-in user (LGPD Art. 18, II and V; Art. 19).
/// Data the user handles on behalf of the store (customers, sales) belongs to the store and is not
/// part of it. Fields are decrypted: the file is for the data subject.
/// </summary>
public sealed record AccountDataExportResponse(
    DateTimeOffset ExportedAt,
    AccountProfileResponse Account,
    PreferencesResponse? Preferences,
    IReadOnlyList<SessionExport> Sessions,
    IReadOnlyList<SecurityEventResponse> SecurityActivity,
    BillingProfileResponse? StoreBillingProfile,
    IReadOnlyList<DeletionRequestExport> DeletionRequests);

/// <summary>A sign-in session, revoked and expired ones included.</summary>
public sealed record SessionExport(
    Guid Id,
    string DeviceType,
    string Browser,
    string Os,
    string Ip,
    string? Location,
    DateTimeOffset StartedAt,
    DateTimeOffset LastSeenAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? RevokedAt)
{
    public static SessionExport From(UserSession session) =>
        new(session.Id, ApiNames.Of(session.DeviceType), session.Browser, session.Os, session.IpAddress,
            session.Location, session.StartedAt, session.LastSeenAt, session.ExpiresAt, session.RevokedAt);
}

public sealed record DeletionRequestExport(
    string Scope,
    string Status,
    DateTimeOffset RequestedAt,
    DateTimeOffset ScheduledFor,
    DateTimeOffset? CancelledAt,
    DateTimeOffset? CompletedAt)
{
    public static DeletionRequestExport From(AccountDeletionRequest request) =>
        new(request.Scope.ToString(), request.Status.ToString(), request.RequestedAt, request.ScheduledFor,
            request.CancelledAt, request.CompletedAt);
}
