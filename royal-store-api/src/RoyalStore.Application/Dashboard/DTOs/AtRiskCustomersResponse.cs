namespace RoyalStore.Application.Dashboard.DTOs;

/// <summary>
/// Customers in the RFM "at risk" segment: they used to buy often or a lot and have not come back for a
/// while. <see cref="Items"/> holds the ones who spent the most in the last 12 months;
/// <see cref="TotalCount"/> and <see cref="TotalSpentInWindow"/> cover all of them.
/// </summary>
public sealed record AtRiskCustomersResponse(
    int TotalCount,
    decimal TotalSpentInWindow,
    IReadOnlyList<AtRiskCustomerRow> Items);

public sealed record AtRiskCustomerRow(
    Guid CustomerId,
    string Name,
    DateTime LastPurchaseAt,
    int DaysSinceLastPurchase,
    int PurchasesInWindow,
    decimal SpentInWindow);
