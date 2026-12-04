using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Notifications;
using RoyalStore.Infrastructure.Accounts;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Accounts;

/// <summary>Erasure against the production mapping, where a foreign key in the wrong order would stop it.</summary>
public sealed class AccountDataPurgerTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    private readonly Guid _tenant = Guid.NewGuid();

    /// <summary>A store with a birthday in the inbox of each of the returned users.</summary>
    private async Task<(string Admin, string Manager)> StoreWithNotificationAsync(Guid tenant)
    {
        var admin = await database.AddUserAsync(tenant, Role.Admin);
        var manager = await database.AddUserAsync(tenant, Role.Manager);
        var customer = await database.AddCustomerAsync(tenant, "Ana", new DateOnly(1990, 12, 3));
        var notification = Notification.CustomerBirthday(tenant, customer.Id, customer.Name, true, new DateOnly(2026, 12, 3)).Value;
        notification.DeliverInApp([admin, manager], DateTimeOffset.UtcNow);

        await using var context = database.Context(tenant);
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
        return (admin, manager);
    }

    [Fact]
    public async Task An_erased_user_leaves_no_inbox_behind_and_the_others_keep_theirs()
    {
        var (admin, manager) = await StoreWithNotificationAsync(_tenant);

        await using var context = database.Context(_tenant);
        await new AccountDataPurger(context, NullLogger<AccountDataPurger>.Instance).PurgeUserAsync(manager);

        Assert.Equal([admin], await context.NotificationDeliveries.Select(d => d.UserId).ToListAsync());
    }

    [Fact]
    public async Task An_erased_store_takes_its_notifications_and_consents_with_it_and_no_other_stores()
    {
        var other = Guid.NewGuid();
        await StoreWithNotificationAsync(_tenant);
        await StoreWithNotificationAsync(other);

        await using (var context = database.Context(_tenant))
            await new AccountDataPurger(context, NullLogger<AccountDataPurger>.Instance).PurgeTenantAsync(_tenant);

        Assert.Equal((0, 0, 0, 0), await CountAsync(_tenant));
        Assert.Equal((1, 2, 1, 1), await CountAsync(other));

        async Task<(int Notifications, int Deliveries, int Customers, int Consents)> CountAsync(Guid tenant)
        {
            await using var context = database.Context(tenant);
            return (await context.Notifications.CountAsync(), await context.NotificationDeliveries.CountAsync(),
                await context.Customers.CountAsync(), await context.ContactConsentEntries.CountAsync());
        }
    }
}
