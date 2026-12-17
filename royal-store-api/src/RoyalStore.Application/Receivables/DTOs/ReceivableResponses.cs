using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Receivables.DTOs;

/// <summary>
/// One installment of the accounts receivable. <paramref name="Status"/> is scheduled, pending or received;
/// a pending one past its date is <paramref name="IsOverdue"/>, and then owes <paramref name="LateCharge"/>
/// (fine and interest as the method is configured now) on top of <paramref name="Amount"/>.
/// </summary>
public sealed record ReceivableResponse(
    Guid Id,
    Guid SaleId,
    DateTime SoldAt,
    string? CustomerName,
    string PaymentName,
    PaymentMethodType PaymentMethod,
    int Installment,
    int InstallmentCount,
    DateOnly DueDate,
    decimal Amount,
    decimal FeeAmount,
    decimal NetAmount,
    string Status,
    bool IsOverdue,
    int DaysOverdue,
    decimal LateCharge,
    DateOnly? ReceivedOn,
    decimal? ReceivedAmount,
    string? FinancialAccountName,
    string? Notes)
{
    public static ReceivableResponse From(ReceivableRow row, int daysOverdue, decimal lateCharge) => new(
        row.Id,
        row.SaleId,
        row.SoldAt,
        row.CustomerName,
        row.PaymentName,
        row.PaymentMethod,
        row.Installment,
        row.InstallmentCount,
        row.DueDate,
        row.Amount,
        row.FeeAmount,
        row.Amount - row.FeeAmount,
        ApiNames.Of(row.Status),
        daysOverdue > 0,
        daysOverdue,
        lateCharge,
        row.ReceivedOn,
        row.ReceivedAmount,
        row.FinancialAccountName,
        row.Notes);
}

/// <summary>
/// The store's receivables at a glance. Pending and overdue are what customers owe (the installment's
/// amount); scheduled is what the acquirers will deposit (net of fees); received is this month's.
/// </summary>
public sealed record ReceivableSummaryResponse(
    decimal OverdueAmount,
    int OverdueCount,
    decimal PendingAmount,
    int PendingCount,
    decimal ScheduledAmount,
    int ScheduledCount,
    decimal ReceivedThisMonthAmount,
    int ReceivedThisMonthCount)
{
    public static readonly ReceivableSummaryResponse Empty = new(0, 0, 0, 0, 0, 0, 0, 0);
}

public sealed record ReceivablePageResponse(
    IReadOnlyList<ReceivableResponse> Items,
    int TotalCount,
    int Page,
    int PageSize,
    ReceivableSummaryResponse Summary);
