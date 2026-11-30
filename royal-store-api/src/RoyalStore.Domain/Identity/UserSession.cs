using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Identity;

/// <summary>
/// One signed-in device. Opened on login, extended on every token refresh and closed on logout or
/// by "end other sessions". Its id is the token's <c>sid</c> claim, so revoking it locks that
/// device out even before its JWT expires.
/// </summary>
public sealed class UserSession : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public DeviceType DeviceType { get; private set; }
    public string Browser { get; private set; } = string.Empty;
    public string Os { get; private set; } = string.Empty;
    public string IpAddress { get; private set; } = string.Empty;
    public string? Location { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private UserSession() : base(Guid.NewGuid()) { }

    private UserSession(Guid tenantId, string userId, ClientDevice device, DateTimeOffset now)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        UserId = userId;
        StartedAt = now;
        ExpiresAt = now;
        Apply(device, now);
    }

    public static Result<UserSession> Start(Guid tenantId, string userId, ClientDevice device, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("session.tenant_required", "Tenant identifier is required.");

        if (string.IsNullOrWhiteSpace(userId))
            return Error.Validation("session.user_required", "User identifier is required.");

        return new UserSession(tenantId, userId, device, now);
    }

    public bool IsRevoked => RevokedAt is not null;

    public bool IsActiveAt(DateTimeOffset now) => !IsRevoked && ExpiresAt > now;

    /// <summary>A token was issued for this session: it stays alive until that token expires.</summary>
    public Result Extend(DateTimeOffset tokenExpiresAt, ClientDevice device, DateTimeOffset now)
    {
        if (IsRevoked)
            return Result.Failure(Error.Unauthorized("session.revoked", "This session has been ended."));

        Apply(device, now);
        if (tokenExpiresAt > ExpiresAt)
            ExpiresAt = tokenExpiresAt;

        return Result.Success();
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;

    private void Apply(ClientDevice device, DateTimeOffset now)
    {
        DeviceType = device.DeviceType;
        Browser = Truncate(device.Browser, ClientDevice.BrowserMaxLength);
        Os = Truncate(device.Os, ClientDevice.OsMaxLength);
        IpAddress = Truncate(device.IpAddress, ClientDevice.IpAddressMaxLength);
        Location = device.Location is null ? null : Truncate(device.Location, ClientDevice.LocationMaxLength);
        LastSeenAt = now;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
