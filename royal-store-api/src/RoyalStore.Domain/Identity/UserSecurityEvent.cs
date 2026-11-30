using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Identity;

/// <summary>
/// One line of the user's own security log (068). Distinct from <c>SecurityAuditEvent</c>, which is
/// the tenant-level, identifier-obfuscated audit trail of anonymous auth flows.
/// </summary>
public sealed class UserSecurityEvent : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public SecurityEventType Type { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public string IpAddress { get; private set; } = string.Empty;
    public string? Location { get; private set; }
    public string Device { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    public const int DeviceMaxLength = 130;

    private UserSecurityEvent() : base(Guid.NewGuid()) { }

    private UserSecurityEvent(Guid tenantId, string userId, SecurityEventType type, ClientDevice device, DateTimeOffset now)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        UserId = userId;
        Type = type;
        OccurredAt = now;
        IpAddress = device.IpAddress.Length <= ClientDevice.IpAddressMaxLength
            ? device.IpAddress
            : device.IpAddress[..ClientDevice.IpAddressMaxLength];
        Location = device.Location;
        Device = device.Label.Length <= DeviceMaxLength ? device.Label : device.Label[..DeviceMaxLength];
    }

    public static Result<UserSecurityEvent> Record(
        Guid tenantId, string userId, SecurityEventType type, ClientDevice device, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("security_event.tenant_required", "Tenant identifier is required.");

        if (string.IsNullOrWhiteSpace(userId))
            return Error.Validation("security_event.user_required", "User identifier is required.");

        if (!Enum.IsDefined(type))
            return Error.Validation("security_event.invalid_type", "Unknown security event type.");

        return new UserSecurityEvent(tenantId, userId, type, device, now);
    }
}
