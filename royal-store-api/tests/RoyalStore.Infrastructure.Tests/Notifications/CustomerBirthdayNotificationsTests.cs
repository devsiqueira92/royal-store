using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Notifications;
using RoyalStore.Application.Notifications.Commands.NotifyCustomerBirthdays;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Notifications;
using RoyalStore.Infrastructure.Persistence;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Notifications;

/// <summary>A run of the birthday job against the production mapping: what is stored, for whom, and only once.</summary>
public sealed class CustomerBirthdayNotificationsTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    private const string EventColumns =
        "Notifications.TenantId, Notifications.Type, Notifications.SourceId, Notifications.OccurredOn";

    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly DateOnly BornToday = new(1990, 12, 3);

    private readonly Guid _tenant = Guid.NewGuid();

    /// <summary>One run, in a context of its own. <paramref name="blind"/> skips the check before the insert, as a
    /// run that overlaps another one would see it.</summary>
    private async Task<int> RunAsync(int catchUpDays = 0, bool blind = false, Guid? tenant = null)
    {
        var tenantId = tenant ?? _tenant;
        await using var context = database.Context(tenantId);
        var result = await Handler(context, tenantId, blind)
            .Handle(new NotifyCustomerBirthdaysCommand(Today, catchUpDays), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error.Message);
        return result.Value;
    }

    private static NotifyCustomerBirthdaysCommandHandler Handler(RoyalStoreContext context, Guid tenantId, bool blind)
    {
        INotificationRepository notifications = new NotificationRepository(context);
        if (blind)
            notifications = Blind(notifications);

        return new NotifyCustomerBirthdaysCommandHandler(
            new CustomerRepository(context),
            new NotificationPublisher(notifications, context, new RoyalStoreDatabase.UniqueDetector(EventColumns), TimeProvider.System),
            Fake<ITenantContext>(("get_TenantId", _ => tenantId)));
    }

    private static INotificationRepository Blind(INotificationRepository real) => Fake<INotificationRepository>(
        ("ExistsAsync", _ => Task.FromResult(false)),
        ("GetUserIdsInRolesAsync", a => Call(real, nameof(real.GetUserIdsInRolesAsync), a)),
        ("AddAsync", a => Call(real, nameof(real.AddAsync), a)),
        ("Detach", a => Call(real, nameof(real.Detach), a)));

    private static object? Call(INotificationRepository target, string method, object?[] args) =>
        typeof(INotificationRepository).GetMethod(method, BindingFlags.Public | BindingFlags.Instance)!.Invoke(target, args);

    private async Task<List<Notification>> StoredAsync(Guid? tenant = null)
    {
        await using var context = database.Context(tenant ?? _tenant);
        return await context.Notifications.Include(n => n.Deliveries).AsNoTracking().ToListAsync();
    }

    [Fact]
    public async Task Admins_and_managers_are_told_of_todays_birthdays()
    {
        var admin = await database.AddUserAsync(_tenant, Role.Admin);
        var manager = await database.AddUserAsync(_tenant, Role.Manager);
        await database.AddUserAsync(_tenant, Role.Seller);
        await database.AddUserAsync(_tenant, Role.Manager, erased: true);
        var ana = await database.AddCustomerAsync(_tenant, "Ana", BornToday);
        await database.AddCustomerAsync(_tenant, "Bia", new DateOnly(1990, 12, 4));
        await database.AddCustomerAsync(_tenant, "Sem data", null);
        await database.AddCustomerAsync(_tenant, "Inativa", BornToday, active: false);
        await database.AddCustomerAsync(_tenant, "Não aceita contato", BornToday, acceptsContact: false);

        Assert.Equal(1, await RunAsync());

        var notification = Assert.Single(await StoredAsync());
        Assert.Equal((ana.Id, Today), (notification.SourceId, notification.OccurredOn));
        Assert.Equal(new[] { admin, manager }.Order(), notification.Deliveries.Select(d => d.UserId).Order());
        Assert.Equal("system", notification.CreatedBy);
        Assert.NotEqual(default, notification.CreatedAt);
        Assert.All(notification.Deliveries, d => Assert.NotNull(d.SentAt));
    }

    [Fact]
    public async Task Running_again_creates_only_what_is_missing()
    {
        await database.AddUserAsync(_tenant, Role.Admin);
        await database.AddCustomerAsync(_tenant, "Ana", BornToday);

        Assert.Equal(1, await RunAsync());
        Assert.Equal(0, await RunAsync());

        // Registered in the afternoon, after the first run of the day.
        await database.AddCustomerAsync(_tenant, "Bia", BornToday, phone: null);
        Assert.Equal(1, await RunAsync());

        var stored = await StoredAsync();
        Assert.Equal(2, stored.Count);
        Assert.Contains(stored, n => n.Data.Contains("\"Bia\"") && n.Data.Contains("\"hasPhone\":false"));
    }

    [Fact]
    public async Task An_overlapping_run_is_stopped_by_the_database_and_goes_on()
    {
        await database.AddUserAsync(_tenant, Role.Admin);
        await database.AddCustomerAsync(_tenant, "Ana", BornToday);
        await database.AddCustomerAsync(_tenant, "Bia", BornToday);
        Assert.Equal(2, await RunAsync());
        await database.AddCustomerAsync(_tenant, "Caio", BornToday);

        // Neither Ana's nor Bia's refused insert may come back with Caio's save.
        Assert.Equal(1, await RunAsync(blind: true));

        var stored = await StoredAsync();
        Assert.Equal(3, stored.Count);
        Assert.All(stored, n => Assert.Single(n.Deliveries));
    }

    [Fact]
    public async Task Days_the_job_did_not_run_are_caught_up_once()
    {
        await database.AddUserAsync(_tenant, Role.Admin);
        await database.AddCustomerAsync(_tenant, "Domingo", new DateOnly(1985, 11, 30));
        await database.AddCustomerAsync(_tenant, "Antes", new DateOnly(1985, 11, 29));

        Assert.Equal(1, await RunAsync(catchUpDays: 3));
        Assert.Equal(0, await RunAsync(catchUpDays: 3));
        Assert.Equal(new DateOnly(2026, 11, 30), Assert.Single(await StoredAsync()).OccurredOn);
    }

    [Fact]
    public async Task The_newest_day_shows_first_and_each_day_by_name()
    {
        await database.AddUserAsync(_tenant, Role.Admin);
        await database.AddCustomerAsync(_tenant, "Ana", BornToday);
        await database.AddCustomerAsync(_tenant, "Caio", new DateOnly(1985, 12, 1));
        await database.AddCustomerAsync(_tenant, "Duda", new DateOnly(1985, 12, 2));
        await database.AddCustomerAsync(_tenant, "Bia", BornToday);

        Assert.Equal(4, await RunAsync(catchUpDays: 3));

        // In the order of the inbox: last created on top.
        Assert.Equal(["Ana", "Bia", "Duda", "Caio"], (await StoredAsync())
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => JsonDocument.Parse(n.Data).RootElement.GetProperty("customerName").GetString()));
    }

    [Fact]
    public async Task A_store_only_sees_its_own()
    {
        var other = Guid.NewGuid();
        await database.AddUserAsync(_tenant, Role.Admin);
        await database.AddUserAsync(other, Role.Admin);
        await database.AddCustomerAsync(_tenant, "Ana", BornToday);

        Assert.Equal(0, await RunAsync(tenant: other));
        Assert.Equal(1, await RunAsync());

        Assert.Empty(await StoredAsync(other));
        await using var context = database.Context(other);
        Assert.Empty(await context.NotificationDeliveries.ToListAsync());
    }

    [Fact]
    public async Task With_nobody_to_tell_nothing_is_stored_and_a_later_run_still_can()
    {
        await database.AddCustomerAsync(_tenant, "Ana", BornToday);
        Assert.Equal(0, await RunAsync());
        Assert.Empty(await StoredAsync());

        await database.AddUserAsync(_tenant, Role.Admin);
        Assert.Equal(1, await RunAsync());
    }

    [Fact]
    public async Task Another_failure_to_save_is_not_taken_for_a_repeated_notification()
    {
        var publisher = new NotificationPublisher(
            Fake<INotificationRepository>(
                ("GetUserIdsInRolesAsync", _ => Task.FromResult<IReadOnlyList<string>>(["admin"]))),
            Fake<IUnitOfWork>(("SaveChangesAsync", _ => Task.FromException<int>(new DbUpdateException("no connection")))),
            new RoyalStoreDatabase.UniqueDetector(EventColumns),
            TimeProvider.System);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            publisher.PublishAsync(Notification.CustomerBirthday(_tenant, Guid.NewGuid(), "Ana", true, Today).Value));
    }
}
