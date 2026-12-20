namespace RoyalStore.Domain.Inventory;

/// <summary>What caused a change to a variant's stock (074 FR-015). Stored as an int.</summary>
public enum StockMovementType
{
    OpeningBalance = 0,
    PurchaseEntry = 1,
    PurchaseCancellation = 2,
    SaleExit = 3,
    Adjustment = 4
}
