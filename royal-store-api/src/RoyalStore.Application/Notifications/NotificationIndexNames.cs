namespace RoyalStore.Application.Notifications;

/// <summary>Declared here so the publisher can tell which index a save tripped; the EF configuration uses the same
/// name.</summary>
public static class NotificationIndexNames
{
    /// <summary>One notification per store, type, source and day: the idempotency guarantee.</summary>
    public const string Event = "IX_Notifications_Event";
}
