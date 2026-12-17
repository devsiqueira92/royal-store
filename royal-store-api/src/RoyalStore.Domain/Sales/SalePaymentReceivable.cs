using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Sales;

/// <summary>
/// One installment of a sale's payment that reaches the store after the day of the sale (D+N), frozen when
/// the sale was made: changing the method's terms later never moves it. The store confirms it came in
/// (<see cref="Receive"/>, the baixa), and may undo that (<see cref="ReverseReceipt"/>).
/// </summary>
public sealed class SalePaymentReceivable : Entity
{
    public const int NotesMaxLength = 250;

    public Guid TenantId { get; private set; }
    public Guid SalePaymentId { get; private set; }

    /// <summary>1 for the first installment.</summary>
    public int Installment { get; private set; }

    public DateOnly DueDate { get; private set; }

    /// <summary>What the customer pays in this installment.</summary>
    public decimal Amount { get; private set; }

    /// <summary>This installment's share of the payment's fees.</summary>
    public decimal FeeAmount { get; private set; }

    public decimal NetAmount => Amount - FeeAmount;

    /// <summary>Whether the acquirer or bank guarantees it; what it goes back to when a receipt is undone.</summary>
    public bool Guaranteed { get; private set; }

    public ReceivableStatus Status { get; private set; }

    /// <summary>The day the money came in; null until it is received.</summary>
    public DateOnly? ReceivedOn { get; private set; }

    /// <summary>What came in: the installment plus any late fine and interest the customer paid.</summary>
    public decimal? ReceivedAmount { get; private set; }

    /// <summary>The account the money went into.</summary>
    public Guid? FinancialAccountId { get; private set; }

    public string? Notes { get; private set; }

    /// <summary>Bumped by every receipt and reversal, so two at once cannot both commit.</summary>
    public int Version { get; private set; }

    private SalePaymentReceivable() : base(Guid.NewGuid()) { }

    internal static SalePaymentReceivable Create(Guid tenantId, Guid salePaymentId, int installment,
        DateOnly dueDate, decimal amount, decimal feeAmount, bool guaranteed) => new()
    {
        TenantId = tenantId,
        SalePaymentId = salePaymentId,
        Installment = installment,
        DueDate = dueDate,
        Amount = amount,
        FeeAmount = feeAmount,
        Guaranteed = guaranteed,
        Status = OpenStatus(guaranteed),
    };

    public bool IsReceived => Status == ReceivableStatus.Received;

    /// <summary>Pending past its due date: the customer is late. A guaranteed one never is.</summary>
    public bool IsOverdueOn(DateOnly today) => Status == ReceivableStatus.Pending && DueDate < today;

    public int DaysOverdueOn(DateOnly today) => IsOverdueOn(today) ? today.DayNumber - DueDate.DayNumber : 0;

    /// <summary>
    /// Records that the money came in. <paramref name="amount"/> may exceed <see cref="Amount"/> by the late
    /// charges, or fall short of it when the store waives part; it is what reached the account.
    /// </summary>
    public Result Receive(DateOnly receivedOn, decimal amount, Guid financialAccountId, string? notes, DateOnly today)
    {
        if (IsReceived)
            return Result.Failure(Error.Conflict("receivable.already_received",
                "This installment has already been received."));

        if (amount <= 0)
            return Result.Failure(Error.Validation("receivable.amount_invalid",
                "Received amount must be greater than zero."));

        if (receivedOn > today)
            return Result.Failure(Error.Validation("receivable.received_on_future",
                "The receipt date cannot be in the future."));

        if (financialAccountId == Guid.Empty)
            return Result.Failure(Error.Validation("receivable.account_required",
                "Financial account is required to receive an installment."));

        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (notes is { Length: > NotesMaxLength })
            return Result.Failure(Error.Validation("receivable.notes_too_long",
                $"Notes must not exceed {NotesMaxLength} characters."));

        Status = ReceivableStatus.Received;
        ReceivedOn = receivedOn;
        ReceivedAmount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        FinancialAccountId = financialAccountId;
        Notes = notes;
        Version++;

        return Result.Success();
    }

    /// <summary>Undoes a receipt typed by mistake: the installment is open again, as when the sale was made.</summary>
    public Result ReverseReceipt()
    {
        if (!IsReceived)
            return Result.Failure(Error.Conflict("receivable.not_received",
                "This installment has not been received."));

        Status = OpenStatus(Guaranteed);
        ReceivedOn = null;
        ReceivedAmount = null;
        FinancialAccountId = null;
        Notes = null;
        Version++;

        return Result.Success();
    }

    private static ReceivableStatus OpenStatus(bool guaranteed) =>
        guaranteed ? ReceivableStatus.Scheduled : ReceivableStatus.Pending;
}
