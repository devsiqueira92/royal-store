namespace RoyalStore.Domain.Purchases;

/// <summary>Draft → Received, Draft → Cancelled, Received → Cancelled (074 FR-002). Stored as an int.</summary>
public enum PurchaseStatus
{
    Draft = 0,
    Received = 1,
    Cancelled = 2
}
