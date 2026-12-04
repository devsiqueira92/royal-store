using RoyalStore.Domain.Notifications;

namespace RoyalStore.Infrastructure.Tests.Notifications;

public sealed class NotificationTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly DateOnly Birthday = new(2026, 12, 3);
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    private static Notification New() => Notification.CustomerBirthday(Tenant, CustomerId, "Ana", hasPhone: true, Birthday).Value;

    [Fact]
    public void A_birthday_points_to_the_customer_and_keeps_only_what_its_text_needs()
    {
        var notification = New();

        Assert.Equal((NotificationType.CustomerBirthday, NotificationSourceType.Customer, CustomerId, Birthday),
            (notification.Type, notification.SourceType, notification.SourceId, notification.OccurredOn));
        Assert.Equal("""{"customerName":"Ana","hasPhone":true}""", notification.Data);
    }

    [Fact]
    public void The_store_and_the_source_are_required()
    {
        Assert.Equal("notification.tenant_required",
            Notification.CustomerBirthday(Guid.Empty, CustomerId, "Ana", true, Birthday).Error.Code);
        Assert.Equal("notification.source_required",
            Notification.CustomerBirthday(Tenant, Guid.Empty, "Ana", true, Birthday).Error.Code);
    }

    [Fact]
    public void Each_person_has_it_once_in_their_inbox()
    {
        var notification = New();

        notification.DeliverInApp(["admin", "manager", "admin"], Now);
        notification.DeliverInApp(["manager"], Now.AddHours(1));

        Assert.Equal(["admin", "manager"], notification.Deliveries.Select(d => d.UserId));
        Assert.All(notification.Deliveries, d => Assert.Equal(
            (Tenant, notification.Id, NotificationChannel.InApp, (DateTimeOffset?)Now, (DateTimeOffset?)null),
            (d.TenantId, d.NotificationId, d.Channel, d.SentAt, d.ReadAt)));
    }

    [Fact]
    public void Reading_again_keeps_the_first_time()
    {
        var notification = New();
        notification.DeliverInApp(["admin"], Now);
        var delivery = notification.Deliveries.Single();

        delivery.MarkAsRead(Now.AddMinutes(5));
        delivery.MarkAsRead(Now.AddHours(5));

        Assert.Equal(Now.AddMinutes(5), delivery.ReadAt);
    }

    [Fact]
    public void Every_type_has_an_audience() =>
        Assert.All(Enum.GetValues<NotificationType>(), type => Assert.NotEmpty(NotificationAudience.RolesFor(type)));
}
