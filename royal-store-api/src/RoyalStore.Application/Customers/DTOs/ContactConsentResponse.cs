using RoyalStore.Domain.Customers;

namespace RoyalStore.Application.Customers.DTOs;

/// <summary>The acceptance in force: since when, and of which published contact terms.</summary>
public sealed record ContactConsentResponse(DateTimeOffset AcceptedAt, int TermsVersion)
{
    /// <summary>Null while the customer does not accept to be phoned.</summary>
    public static ContactConsentResponse? From(Customer customer) =>
        customer is { ContactAcceptedAt: { } acceptedAt, ContactTermsVersion: { } termsVersion }
            ? new ContactConsentResponse(acceptedAt, termsVersion)
            : null;
}
