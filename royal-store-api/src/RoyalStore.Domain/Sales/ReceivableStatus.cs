namespace RoyalStore.Domain.Sales;

/// <summary>
/// Where an installment yet to be received stands. Values are explicit: stored as numbers. Overdue is not a
/// status: it is a <see cref="Pending"/> one past its due date, derived when read.
/// </summary>
public enum ReceivableStatus
{
    /// <summary>Guaranteed by the acquirer or bank (card, Pix): it is received on its date by itself.</summary>
    Scheduled = 1,

    /// <summary>Depends on the customer paying (bank slip, crediário): the store confirms it.</summary>
    Pending = 2,

    /// <summary>The store confirmed the money came in (baixa).</summary>
    Received = 3,
}
