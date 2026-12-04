using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;
using RoyalStore.Domain.Notifications;

namespace RoyalStore.Application.Notifications.Commands.NotifyCustomerBirthdays;

public sealed class NotifyCustomerBirthdaysCommandHandler(
    ICustomerRepository customerRepository,
    NotificationPublisher publisher,
    ITenantContext tenantContext)
    : IRequestHandler<NotifyCustomerBirthdaysCommand, Result<int>>
{
    public async Task<Result<int>> Handle(
        NotifyCustomerBirthdaysCommand command, CancellationToken cancellationToken)
    {
        var from = command.Today.AddDays(-command.CatchUpDays);
        var customers = await customerRepository.GetContactableBirthDatesAsync(cancellationToken);
        var created = 0;

        // The inbox shows the last created on top. So the oldest day goes first and, within a day, the names from Z
        // to A: today ends up on top and each day reads in order.
        foreach (var (customer, birthday) in customers
                     .Select(c => (Customer: c, Birthday: Customer.BirthdayBetween(c.BirthDate, from, command.Today)))
                     .Where(c => c.Birthday is not null)
                     .OrderBy(c => c.Birthday)
                     .ThenByDescending(c => c.Customer.Name))
        {
            var notification = Notification.CustomerBirthday(
                tenantContext.TenantId, customer.Id, customer.Name, customer.HasPhone, birthday!.Value);
            if (notification.IsFailure)
                return notification.Error;

            if (await publisher.PublishAsync(notification.Value, cancellationToken))
                created++;
        }

        return created;
    }
}
