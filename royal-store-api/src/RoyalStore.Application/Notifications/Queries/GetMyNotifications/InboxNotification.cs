using RoyalStore.Domain.Notifications;

namespace RoyalStore.Application.Notifications.Queries.GetMyNotifications;

/// <summary>Flattened repository projection: a person's in-app delivery with its notification. <see cref="Id"/>,
/// <see cref="CreatedAt"/> and <see cref="ReadAt"/> are the delivery's.</summary>
public sealed record InboxNotification(
    Guid Id,
    NotificationType Type,
    NotificationSourceType SourceType,
    Guid SourceId,
    DateOnly OccurredOn,
    string Data,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);
