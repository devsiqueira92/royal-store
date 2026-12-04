using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.Notifications.Commands.MarkAllNotificationsRead;
using RoyalStore.Application.Notifications.Commands.MarkNotificationRead;
using RoyalStore.Application.Notifications.Queries.GetMyNotifications;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Notifications;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Notifications;

/// <summary>Reading the inbox and marking it as read, always and only one's own.</summary>
public sealed class NotificationInboxTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    private readonly Guid _tenant = Guid.NewGuid();

    private static ICurrentUserService SignedIn(string? userId) =>
        Fake<ICurrentUserService>(("get_CurrentUserId", _ => userId));

    private static Notification Birthday(Guid tenant, params string[] userIds)
    {
        var notification = Notification.CustomerBirthday(tenant, Guid.NewGuid(), "Ana", true, new DateOnly(2026, 12, 3)).Value;
        notification.DeliverInApp(userIds, DateTimeOffset.UtcNow);
        return notification;
    }

    [Fact]
    public async Task A_person_marks_their_own_copy_and_nobody_elses()
    {
        var admin = await database.AddUserAsync(_tenant, Role.Admin);
        var manager = await database.AddUserAsync(_tenant, Role.Manager);
        var notification = Birthday(_tenant, admin, manager);
        await using (var context = database.Context(_tenant))
        {
            context.Notifications.Add(notification);
            await context.SaveChangesAsync();
        }

        var adminsCopy = notification.Deliveries.Single(d => d.UserId == admin).Id;

        Assert.Equal("notification.not_found", (await Mark(adminsCopy, manager)).Error.Code);
        Assert.True((await Mark(adminsCopy, admin)).IsSuccess);
        Assert.True((await Mark(adminsCopy, admin)).IsSuccess); // again: harmless

        await using var after = database.Context(_tenant);
        var repository = new NotificationRepository(after);
        Assert.Equal((0, 1), (await repository.CountUnreadAsync(admin), await repository.CountUnreadAsync(manager)));

        async Task<Result> Mark(Guid id, string userId)
        {
            await using var context = database.Context(_tenant);
            return await new MarkNotificationReadCommandHandler(
                    new NotificationRepository(context), SignedIn(userId), context, TimeProvider.System)
                .Handle(new MarkNotificationReadCommand(id), CancellationToken.None);
        }
    }

    [Fact]
    public async Task Marking_all_stops_at_what_was_on_screen()
    {
        var onScreen = new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);
        var item = Birthday(_tenant, "admin").Deliveries.Single();
        DateTimeOffset? asked = null;
        var repository = Fake<INotificationRepository>(("GetUnreadAsync", a =>
        {
            asked = (DateTimeOffset)a[1]!;
            return Task.FromResult<IReadOnlyList<NotificationDelivery>>([item]);
        }));

        var result = await new MarkAllNotificationsReadCommandHandler(
                repository, SignedIn("admin"), Fake<IUnitOfWork>(), TimeProvider.System)
            .Handle(new MarkAllNotificationsReadCommand(onScreen), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(onScreen, asked);
        Assert.NotNull(item.ReadAt);
    }

    [Fact]
    public async Task The_page_says_what_happened_and_where_to_open_it()
    {
        var customer = Guid.NewGuid();
        var createdAt = new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);
        InboxNotification Row(int minutes) => new(Guid.NewGuid(), NotificationType.CustomerBirthday,
            NotificationSourceType.Customer, customer, new DateOnly(2026, 12, 3),
            """{"customerName":"Ana","hasPhone":false}""", createdAt.AddMinutes(-minutes), null);

        var rows = new[] { Row(0), Row(1), Row(2) };
        var handler = new GetMyNotificationsQueryHandler(
            Fake<INotificationRepository>(("GetInboxPageAsync", _ => Task.FromResult<IReadOnlyList<InboxNotification>>(rows))),
            SignedIn("admin"));

        var page = (await handler.Handle(new GetMyNotificationsQuery(new PageRequest(PageSize: 2)), CancellationToken.None)).Value;

        Assert.True(page.HasMore);
        Assert.Equal(2, page.Items.Count);
        var item = page.Items[0];
        Assert.Equal(("customerBirthday", "customer", customer), (item.Type, item.Source.Type, item.Source.Id));
        Assert.Equal("Ana", item.Data.GetProperty("customerName").GetString());
        Assert.False(item.Data.GetProperty("hasPhone").GetBoolean());
        Assert.Equal(new NotificationsCursor(rows[1].CreatedAt, rows[1].Id),
            CursorCodec.Decode<NotificationsCursor>(page.NextCursor).Value);
    }

    [Fact]
    public async Task Without_a_user_there_is_no_inbox()
    {
        var page = await new GetMyNotificationsQueryHandler(Fake<INotificationRepository>(), SignedIn(null))
            .Handle(new GetMyNotificationsQuery(), CancellationToken.None);

        Assert.Equal("auth.not_authenticated", page.Error.Code);
    }
}
