using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Customers;

/// <summary>Application-level customer refusals. The aggregate's own invariants stay in <c>Customer</c>.</summary>
public static class CustomerErrors
{
    /// <summary>No customer with this id in the caller's store; another store's customer is reported the same way.</summary>
    public static readonly Error NotFound =
        Error.NotFound("customer.not_found", "Customer not found.");
}
