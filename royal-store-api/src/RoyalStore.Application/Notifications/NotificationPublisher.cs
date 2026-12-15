using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Notifications;

namespace RoyalStore.Application.Notifications;

/// <summary>
/// The one way a notification enters the system, whatever caused it: finds who it is for, puts it in their
/// inboxes and stores the whole in a single save.
/// </summary>
/// <remarks>
/// Publishing the same event again changes nothing (see <see cref="Notification"/>), so callers may retry, run on
/// a schedule or run on several servers at once.
/// </remarks>
public sealed class NotificationPublisher(
    INotificationRepository notificationRepository,
    IUnitOfWork unitOfWork,
    IUniqueConstraintDetector uniqueConstraintDetector,
    TimeProvider timeProvider)
{
    /// <returns>True when it was stored now; false when the event already had one or there is nobody to tell.</returns>
    public Task<bool> PublishAsync(Notification notification, CancellationToken cancellationToken = default) =>
        PublishAsync(notification, recipientUserIds: null, cancellationToken);

    /// <param name="recipientUserIds">The people it is about (e.g. a shift's operator); null or empty → the
    /// type's audience (<see cref="NotificationAudience"/>).</param>
    /// <returns>True when it was stored now; false when the event already had one or there is nobody to tell.</returns>
    public async Task<bool> PublishAsync(Notification notification, IReadOnlyCollection<string>? recipientUserIds,
        CancellationToken cancellationToken = default)
    {
        // Spares the failed insert on every repeated run. It is not the guarantee: between this check and the save
        // another run may store the same event, and then only the unique index stands.
        if (await notificationRepository.ExistsAsync(notification, cancellationToken))
            return false;

        var recipients = recipientUserIds is { Count: > 0 }
            ? recipientUserIds
            : await notificationRepository.GetUserIdsInRolesAsync(
                notification.TenantId, NotificationAudience.RolesFor(notification.Type), cancellationToken);

        // Not stored, so a later run still can when the store has someone to tell.
        if (recipients.Count == 0)
            return false;

        notification.DeliverInApp(recipients, timeProvider.GetUtcNow());
        await notificationRepository.AddAsync(notification, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (uniqueConstraintDetector.IsUniqueViolation(ex, NotificationIndexNames.Event))
        {
            notificationRepository.Detach(notification);
            return false;
        }
    }
}
