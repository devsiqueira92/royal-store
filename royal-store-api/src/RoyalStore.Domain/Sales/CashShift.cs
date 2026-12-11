using System.Globalization;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Sales;

public sealed class CashShift : Entity, IAuditableEntity
{
    public const int ClosingNoteMaxLength = 250;

    private readonly List<CashMovement> _movements = [];

    public Guid TenantId { get; private set; }
    public string? UserId { get; private set; }
    public DateTime OpenedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public decimal StartingCash { get; private set; }
    public decimal? ExpectedEndingCash { get; private set; }
    public decimal? ActualEndingCash { get; private set; }

    /// <summary>Why the counted cash differs from the expected cash, or any other note left on closing.</summary>
    public string? ClosingNote { get; private set; }

    /// <summary>Optimistic concurrency token, bumped by every state transition so concurrent
    /// movements or a movement racing a close cannot both commit against a stale drawer.</summary>
    public int Version { get; private set; }

    public IReadOnlyList<CashMovement> Movements => _movements.AsReadOnly();

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private CashShift() : base(Guid.NewGuid()) { }

    private CashShift(Guid id, Guid tenantId, string? userId, DateTime openedAt, decimal startingCash)
        : base(id)
    {
        TenantId = tenantId;
        UserId = userId;
        OpenedAt = openedAt;
        StartingCash = startingCash;
    }

    public static Result<CashShift> Create(Guid id, Guid tenantId, string? userId, DateTime openedAt, decimal startingCash)
    {
        if (id == Guid.Empty)
            return Error.Validation("cashshift.id_required", "Cash shift ID is required.");

        if (tenantId == Guid.Empty)
            return Error.Validation("cashshift.tenant_required", "Tenant identifier is required.");

        if (startingCash < 0)
            return Error.Validation("cashshift.starting_cash_negative", "Starting cash cannot be negative.");

        return new CashShift(id, tenantId, userId, openedAt, startingCash);
    }

    public decimal SumSupplements() =>
        _movements.Where(m => m.Type == MovementType.In).Sum(m => m.Amount);

    public decimal SumWithdrawals() =>
        _movements.Where(m => m.Type == MovementType.Out).Sum(m => m.Amount);

    /// <summary>Cash that should physically be in the drawer: starting cash plus cash sales plus
    /// supplements minus withdrawals. Card and other non-cash sales never enter the drawer. Requires
    /// <see cref="Movements"/> to be loaded. May be negative when withdrawals exceed the drawer.</summary>
    public decimal CalculateExpectedCash(decimal cashSales) =>
        ExpectedCash(StartingCash, cashSales, SumSupplements(), SumWithdrawals());

    /// <summary>The <see cref="CalculateExpectedCash"/> formula on totals already summed, e.g. by the
    /// database, so a read model shows the same figure without loading <see cref="Movements"/>.</summary>
    public static decimal ExpectedCash(decimal startingCash, decimal cashSales, decimal supplements, decimal withdrawals) =>
        startingCash + cashSales + supplements - withdrawals;

    /// <summary>Records a withdrawal (sangria). Rejected when it exceeds the expected cash in the drawer
    /// (<see cref="CalculateExpectedCash"/>); a withdrawal of exactly the expected cash is allowed.</summary>
    public Result<CashMovement> RecordWithdrawal(Guid movementId, string? userId, decimal amount,
        string? description, DateTime movedAt, decimal cashSales)
    {
        if (ClosedAt is not null)
            return Error.Conflict("cashshift.already_closed", "Cash shift is already closed.");

        var expectedCash = CalculateExpectedCash(cashSales);
        if (amount > expectedCash)
            return Error.Conflict("cashshift.insufficient_cash",
                $"Withdrawal amount exceeds the expected cash in the drawer ({expectedCash.ToString("F2", CultureInfo.InvariantCulture)}).");

        return AddMovement(movementId, userId, MovementType.Out, amount, description, movedAt);
    }

    /// <summary>Records a supplement (cash added to the drawer). Has no upper limit.</summary>
    public Result<CashMovement> RecordSupplement(Guid movementId, string? userId, decimal amount,
        string? description, DateTime movedAt) =>
        AddMovement(movementId, userId, MovementType.In, amount, description, movedAt);

    /// <summary>Records a completed sale in the movement history: the amount actually paid (after all
    /// discounts, without cashback), a <c>#{saleId}</c> description and the payment methods used (the
    /// enum — clients translate it). Informational only —
    /// <see cref="SumSupplements"/>/<see cref="SumWithdrawals"/> ignore it, since cash sales already reach
    /// <see cref="CalculateExpectedCash"/> from the sales themselves. Returns <c>null</c> for a zero-amount sale.</summary>
    public Result<CashMovement?> RecordSale(Guid movementId, Sale sale, IReadOnlyList<PaymentMethodType> paymentMethods)
    {
        if (sale.CashShiftId != Id)
            return Error.Validation("cashshift.sale_shift_mismatch", "The sale does not belong to this cash shift.");

        if (sale.TotalAmount == 0)
            return Result<CashMovement?>.Success(null);

        var movementResult = AddMovement(movementId, sale.UserId, MovementType.Sale, sale.TotalAmount,
            $"#{sale.Id}", sale.SoldAt, paymentMethods);
        if (movementResult.IsFailure)
            return movementResult.Error;

        return movementResult.Value;
    }

    /// <summary>Whether <paramref name="userId"/> operates this shift.</summary>
    public bool IsOperatedBy(string? userId) => IsOperator(UserId, userId);

    /// <summary>The <see cref="IsOperatedBy"/> rule for a read model that holds only the operator's id.</summary>
    public static bool IsOperator(string? operatorId, string? userId) =>
        !string.IsNullOrEmpty(userId) && operatorId == userId;

    /// <summary>Closes the shift, recording the same expected cash the current-shift summary shows
    /// (<see cref="CalculateExpectedCash"/>), so the two figures never diverge.</summary>
    public Result Close(decimal actualEndingCash, decimal cashSales, string? closingNote = null)
    {
        if (ClosedAt is not null)
            return Result.Failure(Error.Conflict("cashshift.already_closed", "Cash shift is already closed."));

        if (actualEndingCash < 0)
            return Result.Failure(Error.Validation("cashshift.ending_cash_negative", "Actual ending cash cannot be negative."));

        var note = string.IsNullOrWhiteSpace(closingNote) ? null : closingNote.Trim();
        if (note?.Length > ClosingNoteMaxLength)
            return Result.Failure(Error.Validation("cashshift.closing_note_too_long",
                $"Closing note must not exceed {ClosingNoteMaxLength} characters."));

        ClosedAt = DateTime.UtcNow;
        ActualEndingCash = actualEndingCash;
        ClosingNote = note;
        ExpectedEndingCash = CalculateExpectedCash(cashSales);
        Version++;
        return Result.Success();
    }

    private Result<CashMovement> AddMovement(Guid movementId, string? userId, MovementType type,
        decimal amount, string? description, DateTime movedAt,
        IReadOnlyCollection<PaymentMethodType>? paymentMethods = null)
    {
        if (ClosedAt is not null)
            return Error.Conflict("cashshift.already_closed", "Cash shift is already closed.");

        var movementResult = CashMovement.Create(movementId, TenantId, Id, userId, type, amount, description, movedAt,
            movedAt, paymentMethods);
        if (movementResult.IsFailure)
            return movementResult.Error;

        _movements.Add(movementResult.Value);
        Version++;
        return movementResult.Value;
    }
}
