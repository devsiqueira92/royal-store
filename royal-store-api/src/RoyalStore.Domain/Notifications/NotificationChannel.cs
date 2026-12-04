namespace RoyalStore.Domain.Notifications;

/// <summary>How a notification reaches someone. Stored by name.</summary>
public enum NotificationChannel
{
    /// <summary>The bell in the app bar: delivered by being stored.</summary>
    InApp = 1,
}
