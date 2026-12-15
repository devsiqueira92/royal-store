namespace RoyalStore.Domain.Notifications;

/// <summary>What a notification is about. Stored by name.</summary>
public enum NotificationType
{
    CustomerBirthday = 1,

    /// <summary>A cash shift left open was closed by the system at the end of its day: someone must count the
    /// drawer and confirm it.</summary>
    CashShiftPendingValidation = 2,
}
