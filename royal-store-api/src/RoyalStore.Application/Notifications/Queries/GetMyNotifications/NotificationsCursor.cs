namespace RoyalStore.Application.Notifications.Queries.GetMyNotifications;

/// <summary>Keyset key of the inbox: newest first, then by <see cref="Id"/> so items created in the same save keep
/// a stable order.</summary>
public sealed record NotificationsCursor(DateTimeOffset CreatedAt, Guid Id);
