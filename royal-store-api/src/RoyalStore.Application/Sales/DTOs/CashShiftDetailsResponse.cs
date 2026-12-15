using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Sales.DTOs;

public record CashShiftDetailsResponse(
    Guid Id,
    string? UserId,
    string? UserName,
    decimal StartingCash,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    /// <summary>camelCase <c>CashShiftStatus</c>: <c>open</c>, <c>pendingValidation</c>, <c>closed</c>.</summary>
    string Status,
    /// <summary>When a shift closed by the system was confirmed; null for one closed by hand.</summary>
    DateTime? ValidatedAt,
    decimal TotalSales,
    decimal TotalSupplements,
    decimal TotalWithdrawals,
    decimal ExpectedCash,
    decimal CashSales,
    decimal CreditCardSales,
    decimal DebitCardSales,
    decimal CardSales,
    int SalesCount,
    decimal? ExpectedEndingCash,
    decimal? ActualEndingCash,
    string? ClosingNote,
    /// <summary>Whether the caller may close (open) or confirm (pending validation) this shift: they operate it or
    /// hold cashRegister.close.</summary>
    bool CanClose)
{
    public static CashShiftDetailsResponse From(CashShiftDetailsRow shift, ShiftSalesTotals totals, bool canClose) =>
        new(shift.Id, shift.UserId, shift.OperatorName, shift.StartingCash, shift.OpenedAt, shift.ClosedAt,
            ApiNames.Of(shift.Status), shift.ValidatedAt,
            totals.TotalSales,
            shift.TotalSupplements,
            shift.TotalWithdrawals,
            CashShift.ExpectedCash(shift.StartingCash, totals.CashSales, shift.TotalSupplements, shift.TotalWithdrawals),
            totals.CashSales,
            totals.CreditCardSales,
            totals.DebitCardSales,
            totals.CardSales,
            totals.SalesCount,
            shift.ExpectedEndingCash,
            shift.ActualEndingCash,
            shift.ClosingNote,
            canClose);
}
