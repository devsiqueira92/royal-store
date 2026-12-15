using RoyalStore.Application.Customers.DTOs;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>A customer's sales, read for the purchases section of the customer details. Scoped to the current tenant.</summary>
public interface ICustomerPurchaseReader
{
    /// <summary>
    /// Totals of the customer's sales (all time, and since <paramref name="windowStart"/>), the store's average
    /// spend per buying customer since <paramref name="windowStart"/>, and the customer's latest
    /// <paramref name="take"/> sales, newest first. <c>null</c> when the customer is not in the current tenant.
    /// </summary>
    Task<CustomerPurchaseData?> GetAsync(Guid customerId, DateTime windowStart, int take, CancellationToken ct = default);

    /// <summary>
    /// Active customers who bought since <paramref name="windowStart"/> but not since
    /// <paramref name="lastPurchaseBefore"/>, with their figures in the window, plus the store's average
    /// spend per buying customer in the same window (RFM monetary reference). Feeds the at-risk list.
    /// </summary>
    Task<LapsedCustomers> GetLapsedAsync(DateTime windowStart, DateTime lastPurchaseBefore, CancellationToken ct = default);
}

public sealed record LapsedCustomers(decimal StoreAverageSpentInWindow, IReadOnlyList<LapsedCustomerRow> Customers);

public sealed record LapsedCustomerRow(
    Guid CustomerId,
    string Name,
    DateTime LastPurchaseAt,
    int PurchasesInWindow,
    decimal SpentInWindow);

public sealed record CustomerPurchaseData(
    CustomerPurchaseTotals Totals,
    IReadOnlyList<CustomerPurchaseResponse> RecentPurchases);

/// <param name="StoreAverageSpentInWindow">What the store's customers who bought since the window start spent, on average.</param>
public sealed record CustomerPurchaseTotals(
    int PurchaseCount,
    decimal TotalSpent,
    DateTime? FirstPurchaseAt,
    DateTime? LastPurchaseAt,
    int PurchasesInWindow,
    decimal SpentInWindow,
    decimal StoreAverageSpentInWindow);
