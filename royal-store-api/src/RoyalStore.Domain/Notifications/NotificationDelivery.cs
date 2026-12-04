using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Notifications;

/// <summary>
/// A notification for one person on one channel. A channel that has to send something (e-mail, WhatsApp) starts
/// with <see cref="SentAt"/> null, and its <c>Id</c> stays the same across retries, so it also serves as the
/// provider's idempotency key.
/// </summary>
public sealed class NotificationDelivery : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid NotificationId { get; private set; }

    /// <summary>EF navigation, for queries that read the inbox. Never assume it is loaded.</summary>
    public Notification Notification { get; private set; } = null!;

    public string UserId { get; private set; } = string.Empty;
    public NotificationChannel Channel { get; private set; }

    /// <summary>When it reached the person's channel; null while it waits to be sent.</summary>
    public DateTimeOffset? SentAt { get; private set; }

    /// <summary>When the person first read it.</summary>
    public DateTimeOffset? ReadAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private NotificationDelivery() : base(Guid.NewGuid()) { }

    internal NotificationDelivery(
        Guid tenantId, Guid notificationId, string userId, NotificationChannel channel, DateTimeOffset? sentAt)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        NotificationId = notificationId;
        UserId = userId;
        Channel = channel;
        SentAt = sentAt;
    }

    /// <summary>Reading again changes nothing: the first time is the one that counts.</summary>
    public void MarkAsRead(DateTimeOffset now) => ReadAt ??= now;
}
