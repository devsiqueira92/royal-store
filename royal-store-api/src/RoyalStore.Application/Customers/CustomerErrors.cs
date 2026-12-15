using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Customers;

/// <summary>Application-level customer refusals. The aggregate's own invariants stay in <c>Customer</c>.</summary>
public static class CustomerErrors
{
    /// <summary>No customer with this id in the caller's store; another store's customer is reported the same way.</summary>
    public static readonly Error NotFound =
        Error.NotFound("customer.not_found", "Customer not found.");

    /// <summary>The tier sent in a registration or update is not one of the store's.</summary>
    public static readonly Error TierNotFound =
        Error.Validation("customer.tier_not_found", "Loyalty tier not found.");

    /// <summary>The stored customer points at a tier that can't be read.</summary>
    public static readonly Error AssignedTierNotFound =
        Error.NotFound("customer.tier_not_found", "Customer's loyalty tier not found.");

    public static readonly Error DocumentConflict =
        Error.Conflict("customer.document_conflict", "A customer with this document is already registered.");

    /// <summary>Another change to the customer committed first (<c>Customer.Version</c>); nothing was saved, so the
    /// caller can simply retry.</summary>
    public static readonly Error ConcurrentUpdate =
        Error.Conflict("customer.concurrent_update",
            "The customer was changed by another operation. Refresh and try again.");
}
