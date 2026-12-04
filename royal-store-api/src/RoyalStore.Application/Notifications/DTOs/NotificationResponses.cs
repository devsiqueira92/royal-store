using System.Text.Json;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Application.Notifications.Queries.GetMyNotifications;

namespace RoyalStore.Application.Notifications.DTOs;

/// <summary>What caused a notification: kind of record (<c>customer</c>) and its id. The client knows which screen
/// shows it.</summary>
public sealed record NotificationSourceResponse(string Type, Guid Id);

/// <param name="Id">The person's copy of the notification: what is marked as read.</param>
/// <param name="Type">camelCase <c>NotificationType</c>; the client has the text of each, in the user's language.</param>
/// <param name="OccurredOn">The store's calendar day of the event.</param>
/// <param name="Data">What the text of this type needs. <c>customerBirthday</c>: <c>customerName</c>,
/// <c>hasPhone</c>.</param>
public sealed record NotificationResponse(
    Guid Id,
    string Type,
    NotificationSourceResponse Source,
    DateOnly OccurredOn,
    JsonElement Data,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt)
{
    public static NotificationResponse From(InboxNotification item) => new(
        item.Id,
        ApiNames.Of(item.Type),
        new NotificationSourceResponse(ApiNames.Of(item.SourceType), item.SourceId),
        item.OccurredOn,
        JsonSerializer.Deserialize<JsonElement>(item.Data),
        item.CreatedAt,
        item.ReadAt);
}

public sealed record UnreadNotificationCountResponse(int Count);
