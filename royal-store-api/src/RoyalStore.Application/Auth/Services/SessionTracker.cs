using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Auth.Services;

/// <summary>
/// Opens and extends <see cref="UserSession"/>s and writes the user's security log for the sign-in
/// flows (068). Shared by Login and Refresh so the rules live in one place. Does not save: the
/// calling handler owns the unit of work.
/// </summary>
public sealed class SessionTracker(
    IUserSessionRepository sessions,
    IUserSecurityEventRepository securityEvents,
    IClientContext clientContext)
{
    /// <summary>Opens a session for a successful login, logging the login and, when the browser + OS
    /// pair was never seen for this user, a "new device" alert.</summary>
    public async Task<Result<UserSession>> StartAsync(UserEntity user, CancellationToken ct)
    {
        var device = clientContext.Current;
        var now = DateTimeOffset.UtcNow;

        var knownDevices = await sessions.GetKnownDevicesAsync(user.Id, ct);
        var isNewDevice = knownDevices.Count > 0 && !knownDevices.Any(d => device.IsSameDeviceAs(d.Browser, d.Os));

        var session = UserSession.Start(user.TenantId, user.Id, device, now);
        if (session.IsFailure)
            return session.Error;

        await sessions.AddAsync(session.Value, ct);
        await RecordAsync(user.TenantId, user.Id, SecurityEventType.Login, ct);

        if (isNewDevice)
            await RecordAsync(user.TenantId, user.Id, SecurityEventType.NewDevice, ct);

        return session.Value;
    }

    /// <summary>Keeps the session alive for as long as the token just issued for it.</summary>
    public Result Extend(UserSession session, TokenResponse token) =>
        session.Extend(token.ExpiresAt, clientContext.Current, DateTimeOffset.UtcNow);

    public async Task RecordAsync(Guid tenantId, string userId, SecurityEventType type, CancellationToken ct)
    {
        var securityEvent = UserSecurityEvent.Record(tenantId, userId, type, clientContext.Current, DateTimeOffset.UtcNow);
        if (securityEvent.IsSuccess)
            await securityEvents.AddAsync(securityEvent.Value, ct);
    }
}
