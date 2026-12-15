namespace RoyalStore.Domain.Notifications;

/// <summary>The kind of record that caused a notification. With the record's id, it is all a client needs to
/// open it. Stored by name.</summary>
public enum NotificationSourceType
{
    Customer = 1,
    CashShift = 2,
}
