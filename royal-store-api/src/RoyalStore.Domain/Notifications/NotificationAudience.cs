using RoyalStore.Domain.Const;

namespace RoyalStore.Domain.Notifications;

/// <summary>Who in the store each type of notification is for.</summary>
public static class NotificationAudience
{
    public static IReadOnlyCollection<string> RolesFor(NotificationType type) => type switch
    {
        // Whoever decides on offers and gifts is who calls the customer.
        NotificationType.CustomerBirthday => [Role.Admin, Role.Manager],
        // Goes to the shift's operator; these only when the shift has none left (its user was removed).
        NotificationType.CashShiftPendingValidation => [Role.Admin, Role.Manager],
        _ => [],
    };
}
