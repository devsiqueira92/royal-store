using System.Security.Cryptography;
using System.Text;
using RoyalStore.Domain.Customers;

namespace RoyalStore.Infrastructure.Tests.Customers;

/// <summary>What is kept as proof that a customer accepted to be phoned.</summary>
public sealed class ContactConsentTests
{
    private static readonly int Version = ContactTerms.Current.Version;
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);

    private static Customer New() => Customer.Create(Guid.NewGuid(), "Ana", null, null, Guid.NewGuid()).Value;

    private static (DateTimeOffset?, int?) State(Customer customer) =>
        (customer.ContactAcceptedAt, customer.ContactTermsVersion);

    private static IEnumerable<(ContactConsentAction, int, DateTimeOffset)> History(Customer customer) =>
        customer.ContactConsentHistory.Select(e => (e.Action, e.TermsVersion, e.OccurredAt));

    [Fact]
    public void Accepting_keeps_the_date_and_the_version()
    {
        var customer = New();
        Assert.Equal((null, null), State(customer));

        Assert.True(customer.AcceptContact(Version, Now).IsSuccess);

        Assert.Equal((Now, Version), State(customer));
        Assert.Equal([(ContactConsentAction.Accepted, Version, Now)], History(customer));
        Assert.Equal((customer.TenantId, customer.Id),
            (customer.ContactConsentHistory[0].TenantId, customer.ContactConsentHistory[0].CustomerId));
    }

    [Fact]
    public void Accepting_the_same_text_again_keeps_the_first_date()
    {
        var customer = New();
        customer.AcceptContact(Version, Now);

        Assert.True(customer.AcceptContact(Version, Now.AddDays(1)).IsSuccess);

        Assert.Equal((Now, Version), State(customer));
        Assert.Single(customer.ContactConsentHistory);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(int.MaxValue)]
    public void Only_the_current_text_can_be_accepted(int version)
    {
        var customer = New();

        Assert.Equal("customer.contact_terms_outdated", customer.AcceptContact(version, Now).Error.Code);

        Assert.Equal((null, null), State(customer));
        Assert.Empty(customer.ContactConsentHistory);
    }

    [Fact]
    public void Taking_it_back_ends_the_acceptance_and_not_its_proof()
    {
        var customer = New();
        customer.AcceptContact(Version, Now);

        customer.WithdrawContact(Now.AddDays(1));
        customer.WithdrawContact(Now.AddDays(2));
        Assert.Equal((null, null), State(customer));

        customer.AcceptContact(Version, Now.AddDays(3));
        Assert.Equal((Now.AddDays(3), Version), State(customer));

        Assert.Equal(
            [
                (ContactConsentAction.Accepted, Version, Now),
                (ContactConsentAction.Withdrawn, Version, Now.AddDays(1)),
                (ContactConsentAction.Accepted, Version, Now.AddDays(3)),
            ],
            History(customer));
    }

    [Fact]
    public void A_published_text_never_changes()
    {
        // By version. Customers accepted exactly these words: to say something else, publish another version and add
        // its hash at the end.
        string[] hashes = ["60F068A7BF9292068BBE1E3CFE40F6F68FEEC4A4735F56E7A02894C09C6D1609"];

        Assert.Equal(hashes, ContactTerms.Published
            .Select(t => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(t.Text)))));
        Assert.Equal(Enumerable.Range(1, hashes.Length), ContactTerms.Published.Select(t => t.Version));
    }
}
