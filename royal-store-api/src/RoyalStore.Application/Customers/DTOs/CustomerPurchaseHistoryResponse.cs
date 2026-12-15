namespace RoyalStore.Application.Customers.DTOs;

/// <summary>The purchases section of the customer details: RFM summary plus the latest sales, newest first.</summary>
public sealed record CustomerPurchaseHistoryResponse(
    CustomerRfmResponse Rfm,
    IReadOnlyList<CustomerPurchaseResponse> RecentPurchases);
