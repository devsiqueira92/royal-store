using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Notifications.Queries.GetMyNotifications;
using RoyalStore.Domain.Notifications;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository(RoyalStoreContext context) : INotificationRepository
{
    // Add, not attach: it walks the graph and marks the deliveries as added too.
    public async Task AddAsync(Notification notification, CancellationToken ct = default) =>
        await context.Notifications.AddAsync(notification, ct);

    public Task<bool> ExistsAsync(Notification notification, CancellationToken ct = default) =>
        context.Notifications.AnyAsync(
            n => n.Type == notification.Type
                && n.SourceId == notification.SourceId
                && n.OccurredOn == notification.OccurredOn, ct);

    // The deliveries go with them: the foreign key cascades.
    public async Task RemoveAsync(NotificationType type, Guid sourceId, CancellationToken ct = default) =>
        context.Notifications.RemoveRange(
            await context.Notifications.Where(n => n.Type == type && n.SourceId == sourceId).ToListAsync(ct));

    // Each one by itself: detaching the parent leaves its children tracked. Over a copy, because EF takes a detached
    // child out of the parent's list.
    public void Detach(Notification notification)
    {
        foreach (var delivery in notification.Deliveries.ToList())
            context.Entry(delivery).State = EntityState.Detached;

        context.Entry(notification).State = EntityState.Detached;
    }

    // AspNetUsers has no tenant query filter, so the store is a predicate here. An erased account keeps its role
    // row but has no password.
    public async Task<IReadOnlyList<string>> GetUserIdsInRolesAsync(
        Guid tenantId, IReadOnlyCollection<string> roles, CancellationToken ct = default) =>
        await (
                from user in context.Users
                join userRole in context.UserRoles on user.Id equals userRole.UserId
                join role in context.Roles on userRole.RoleId equals role.Id
                where user.TenantId == tenantId && user.PasswordHash != null && roles.Contains(role.Name!)
                select user.Id)
            .Distinct()
            .ToListAsync(ct);

    public async Task<IReadOnlyList<InboxNotification>> GetInboxPageAsync(
        string userId, NotificationsCursor? after, int take, CancellationToken ct = default)
    {
        var query = Inbox(userId).AsNoTracking();

        // Keyset, as in the products list: a row-value comparison on the columns of the ORDER BY. Npgsql only
        // writes a zero-offset DateTimeOffset, hence ToUniversalTime.
        if (after is not null)
        {
            var afterCreatedAt = after.CreatedAt.ToUniversalTime();
            var afterId = after.Id;
            query = query.Where(d => EF.Functions.LessThan(
                ValueTuple.Create(d.CreatedAt, d.Id), ValueTuple.Create(afterCreatedAt, afterId)));
        }

        return await query
            .OrderByDescending(d => d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .Take(take)
            .Select(d => new InboxNotification(
                d.Id,
                d.Notification.Type,
                d.Notification.SourceType,
                d.Notification.SourceId,
                d.Notification.OccurredOn,
                d.Notification.Data,
                d.CreatedAt,
                d.ReadAt))
            .ToListAsync(ct);
    }

    public Task<int> CountUnreadAsync(string userId, CancellationToken ct = default) =>
        Inbox(userId).CountAsync(d => d.ReadAt == null, ct);

    public Task<NotificationDelivery?> GetInboxItemAsync(Guid id, string userId, CancellationToken ct = default) =>
        Inbox(userId).FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<NotificationDelivery>> GetUnreadAsync(
        string userId, DateTimeOffset upTo, CancellationToken ct = default)
    {
        var limit = upTo.ToUniversalTime();
        return await Inbox(userId).Where(d => d.ReadAt == null && d.CreatedAt <= limit).ToListAsync(ct);
    }

    private IQueryable<NotificationDelivery> Inbox(string userId) =>
        context.NotificationDeliveries.Where(d => d.UserId == userId && d.Channel == NotificationChannel.InApp);
}
