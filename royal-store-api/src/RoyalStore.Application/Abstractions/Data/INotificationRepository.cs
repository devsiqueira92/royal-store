using RoyalStore.Application.Notifications.Queries.GetMyNotifications;
using RoyalStore.Domain.Notifications;

namespace RoyalStore.Application.Abstractions.Data;

public interface INotificationRepository
{
    /// <summary>Adds the notification with its deliveries.</summary>
    Task AddAsync(Notification notification, CancellationToken ct = default);

    /// <summary>Whether the event of <paramref name="notification"/> already has one. Same identity as the unique
    /// index <see cref="Notifications.NotificationIndexNames.Event"/>.</summary>
    Task<bool> ExistsAsync(Notification notification, CancellationToken ct = default);

    /// <summary>Takes every notification of <paramref name="type"/> about a record out of all inboxes, with the next
    /// save.</summary>
    Task RemoveAsync(NotificationType type, Guid sourceId, CancellationToken ct = default);

    /// <summary>Stops tracking a notification the database refused, with its deliveries. Otherwise every later save
    /// on the same context would try to insert it again.</summary>
    void Detach(Notification notification);

    /// <summary>The store's users that hold any of <paramref name="roles"/>, erased accounts left out.</summary>
    Task<IReadOnlyList<string>> GetUserIdsInRolesAsync(
        Guid tenantId, IReadOnlyCollection<string> roles, CancellationToken ct = default);

    /// <summary>One page of the user's in-app inbox, newest first, strictly after <paramref name="after"/>.</summary>
    Task<IReadOnlyList<InboxNotification>> GetInboxPageAsync(
        string userId, NotificationsCursor? after, int take, CancellationToken ct = default);

    Task<int> CountUnreadAsync(string userId, CancellationToken ct = default);

    /// <summary>An item of the user's own in-app inbox; null when it is not theirs.</summary>
    Task<NotificationDelivery?> GetInboxItemAsync(Guid id, string userId, CancellationToken ct = default);

    /// <summary>The user's unread in-app items created up to <paramref name="upTo"/>, included.</summary>
    Task<IReadOnlyList<NotificationDelivery>> GetUnreadAsync(
        string userId, DateTimeOffset upTo, CancellationToken ct = default);
}
