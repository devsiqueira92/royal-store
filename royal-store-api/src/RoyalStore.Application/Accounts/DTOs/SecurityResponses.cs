using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Accounts.DTOs;

/// <summary>Mirrors the frontend's ActiveSession.</summary>
public sealed record UserSessionResponse(
    Guid Id,
    string DeviceType,
    string Browser,
    string Os,
    string Ip,
    string? Location,
    DateTimeOffset LastSeenAt,
    bool IsCurrent)
{
    public static UserSessionResponse From(UserSession session, Guid? currentSessionId) =>
        new(session.Id, ApiNames.Of(session.DeviceType), session.Browser, session.Os, session.IpAddress,
            session.Location, session.LastSeenAt, session.Id == currentSessionId);
}

/// <summary>Mirrors the frontend's SecurityEvent.</summary>
public sealed record SecurityEventResponse(
    Guid Id,
    string Type,
    DateTimeOffset OccurredAt,
    string Ip,
    string? Location,
    string Device)
{
    public static SecurityEventResponse From(UserSecurityEvent securityEvent) =>
        new(securityEvent.Id, ApiNames.Of(securityEvent.Type), securityEvent.OccurredAt,
            securityEvent.IpAddress, securityEvent.Location, securityEvent.Device);
}
