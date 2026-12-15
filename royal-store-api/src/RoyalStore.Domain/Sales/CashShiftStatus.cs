namespace RoyalStore.Domain.Sales;

/// <summary>Where a cash shift stands. Stored by name.</summary>
public enum CashShiftStatus
{
    /// <summary>Takes sales and movements.</summary>
    Open = 1,

    /// <summary>Closed by the system at the end of the day it was opened: waits for someone to count the drawer
    /// and confirm.</summary>
    PendingValidation = 2,

    Closed = 3,
}
