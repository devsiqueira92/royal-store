using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Customers.Commands.CreateCustomer;
using RoyalStore.Application.Customers.Commands.UpdateCustomer;
using RoyalStore.Application.Customers.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Customers;
using RoyalStore.Domain.Notifications;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Customers;

/// <summary>Recording what a customer said about being phoned, against the production mapping.</summary>
public sealed class CustomerContactConsentTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);
    private static readonly int Version = ContactTerms.Current.Version;
    private static readonly ContactConsentRequest Accepts = new(true, Version);
    private static readonly ContactConsentRequest Withdraws = new(false);

    private readonly Guid _tenant = Guid.NewGuid();

    private async Task<Result<CustomerResponse>> CreateAsync(string name, ContactConsentRequest? consent)
    {
        // Registration needs the store's standard tier, which the first customer brings.
        await database.AddCustomerAsync(_tenant, "Primeira", null, acceptsContact: false);

        await using var context = database.Context(_tenant);
        return await new CreateCustomerCommandHandler(
                new CustomerRepository(context), new LoyaltyTierRepository(context), context,
                Fake<ISecurityAuditService>(), Fake<ITenantContext>(("get_TenantId", _ => _tenant)),
                Fake<ICurrentUserService>(), new Clock(Now))
            .Handle(new CreateCustomerCommand(name, null, null, null, ContactConsent: consent), CancellationToken.None);
    }

    private async Task<Result<CustomerResponse>> UpdateAsync(
        Customer customer, ContactConsentRequest? consent, string name = "Ana Souza")
    {
        await using var context = database.Context(_tenant);
        return await new UpdateCustomerCommandHandler(
                new CustomerRepository(context), new LoyaltyTierRepository(context), new NotificationRepository(context),
                context, Fake<ISecurityAuditService>(), Fake<ITenantContext>(("get_TenantId", _ => _tenant)),
                Fake<ICurrentUserService>(), new Clock(Now))
            .Handle(new UpdateCustomerCommand(customer.Id, name, null, null, ContactConsent: consent), CancellationToken.None);
    }

    private async Task<Customer> StoredAsync(Guid id)
    {
        await using var context = database.Context(_tenant);
        return await context.Customers.AsNoTracking().Include(c => c.ContactConsentHistory).SingleAsync(c => c.Id == id);
    }

    [Fact]
    public async Task Registered_with_the_acceptance_they_come_back_with_its_date_and_version()
    {
        var result = await CreateAsync("Ana", Accepts);

        Assert.Equal(new ContactConsentResponse(Now, Version), result.Value.ContactConsent);

        var stored = await StoredAsync(result.Value.Id);
        Assert.Equal((Now, Version), (stored.ContactAcceptedAt, stored.ContactTermsVersion));
        var entry = Assert.Single(stored.ContactConsentHistory);
        Assert.Equal((_tenant, ContactConsentAction.Accepted, Version, Now, "system"),
            (entry.TenantId, entry.Action, entry.TermsVersion, entry.OccurredAt, entry.CreatedBy));
    }

    [Fact]
    public async Task Without_it_they_do_not_accept()
    {
        foreach (var consent in (ContactConsentRequest?[])[null, Withdraws])
        {
            var result = await CreateAsync("Ana", consent);

            Assert.Null(result.Value.ContactConsent);
            Assert.Empty((await StoredAsync(result.Value.Id)).ContactConsentHistory);
        }
    }

    [Fact]
    public async Task Someone_already_registered_can_accept_later()
    {
        var customer = await database.AddCustomerAsync(_tenant, "Ana", null, acceptsContact: false);

        var result = await UpdateAsync(customer, Accepts);

        Assert.Equal(new ContactConsentResponse(Now, Version), result.Value.ContactConsent);
        Assert.Equal(ContactConsentAction.Accepted,
            Assert.Single((await StoredAsync(customer.Id)).ContactConsentHistory).Action);
    }

    [Fact]
    public async Task Saving_the_customer_again_does_not_renew_the_acceptance()
    {
        var customer = await database.AddCustomerAsync(_tenant, "Ana", null);

        foreach (var consent in (ContactConsentRequest?[])[null, Accepts])
        {
            var result = await UpdateAsync(customer, consent);
            Assert.Equal(customer.ContactAcceptedAt, result.Value.ContactConsent?.AcceptedAt);
        }

        Assert.Single((await StoredAsync(customer.Id)).ContactConsentHistory);
    }

    [Fact]
    public async Task Taking_it_back_clears_their_notifications_and_nobody_elses()
    {
        var admin = await database.AddUserAsync(_tenant, Role.Admin);
        var ana = await database.AddCustomerAsync(_tenant, "Ana", null);
        var bia = await database.AddCustomerAsync(_tenant, "Bia", null);
        await using (var context = database.Context(_tenant))
        {
            foreach (var (customer, year) in new[] { (ana, 2025), (ana, 2026), (bia, 2026) })
            {
                var notification = Notification.CustomerBirthday(
                    _tenant, customer.Id, customer.Name, true, new DateOnly(year, 12, 3)).Value;
                notification.DeliverInApp([admin], Now);
                context.Notifications.Add(notification);
            }

            await context.SaveChangesAsync();
        }

        var result = await UpdateAsync(ana, Withdraws);

        Assert.Null(result.Value.ContactConsent);
        Assert.Equal([ContactConsentAction.Accepted, ContactConsentAction.Withdrawn],
            (await StoredAsync(ana.Id)).ContactConsentHistory.Select(e => e.Action).Order());

        await using var after = database.Context(_tenant);
        Assert.Equal([bia.Id], await after.Notifications.Select(n => n.SourceId).ToListAsync());
        Assert.Equal(1, await after.NotificationDeliveries.CountAsync());
    }

    [Fact]
    public async Task A_text_that_is_no_longer_the_current_one_saves_nothing()
    {
        var customer = await database.AddCustomerAsync(_tenant, "Ana", null, acceptsContact: false);

        var result = await UpdateAsync(customer, new ContactConsentRequest(true, Version + 1), name: "Outro nome");

        Assert.Equal(("customer.contact_terms_outdated", ErrorType.Conflict), (result.Error.Code, result.Error.Type));
        var stored = await StoredAsync(customer.Id);
        Assert.Equal("Ana", stored.Name);
        Assert.Empty(stored.ContactConsentHistory);
    }

    [Fact]
    public async Task Recorded_by_two_people_at_once_it_is_stored_once()
    {
        var customer = await database.AddCustomerAsync(_tenant, "Ana", null, acceptsContact: false);
        await using var first = database.Context(_tenant);
        await using var second = database.Context(_tenant);
        (await first.Customers.SingleAsync(c => c.Id == customer.Id)).AcceptContact(Version, Now);
        (await second.Customers.SingleAsync(c => c.Id == customer.Id)).AcceptContact(Version, Now.AddSeconds(1));

        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        Assert.Equal(Now, Assert.Single((await StoredAsync(customer.Id)).ContactConsentHistory).OccurredAt);
    }

    [Fact]
    public async Task Another_store_does_not_see_it()
    {
        await database.AddCustomerAsync(_tenant, "Ana", null);

        await using var other = database.Context(Guid.NewGuid());
        Assert.Empty(await other.ContactConsentEntries.ToListAsync());
    }

    [Fact]
    public void An_acceptance_has_to_say_which_text()
    {
        Assert.False(IsValid(new CreateCustomerValidator(), new CreateCustomerCommand("Ana", null, null, null, ContactConsent: new(true))));
        Assert.False(IsValid(new UpdateCustomerValidator(), new UpdateCustomerCommand(Guid.NewGuid(), "Ana", null, null, ContactConsent: new(true))));

        foreach (var consent in (ContactConsentRequest?[])[null, Accepts, Withdraws])
        {
            Assert.True(IsValid(new CreateCustomerValidator(), new CreateCustomerCommand("Ana", null, null, null, ContactConsent: consent)));
            Assert.True(IsValid(new UpdateCustomerValidator(), new UpdateCustomerCommand(Guid.NewGuid(), "Ana", null, null, ContactConsent: consent)));
        }

        static bool IsValid<T>(AbstractValidator<T> validator, T command) => validator.Validate(command).IsValid;
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
