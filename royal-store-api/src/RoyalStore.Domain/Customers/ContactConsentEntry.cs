using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Customers;

/// <summary>What the customer said about being phoned with offers and gifts. Stored by name.</summary>
public enum ContactConsentAction
{
    Accepted = 1,
    Withdrawn = 2,
}

/// <summary>
/// One time a customer accepted to be phoned, or took it back. Nothing changes it afterwards: a customer's entries
/// are how the store proves, years later, that a call was allowed when it was made (LGPD, Art. 8, § 2).
/// <see cref="CreatedBy"/> is who in the store recorded it.
/// </summary>
public sealed class ContactConsentEntry : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid CustomerId { get; private set; }
    public ContactConsentAction Action { get; private set; }

    /// <summary>The <see cref="ContactTerms"/> accepted; on a withdrawal, the ones it ends.</summary>
    public int TermsVersion { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private ContactConsentEntry() : base(Guid.NewGuid()) { }

    internal ContactConsentEntry(
        Guid tenantId, Guid customerId, ContactConsentAction action, int termsVersion, DateTimeOffset occurredAt)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        CustomerId = customerId;
        Action = action;
        TermsVersion = termsVersion;
        OccurredAt = occurredAt;
    }
}
