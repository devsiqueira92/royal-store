using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Receivables.DTOs;

/// <summary>An installment as read from the database, before what depends on today is worked out.</summary>
public sealed record ReceivableRow(
    Guid Id,
    Guid SaleId,
    DateTime SoldAt,
    string? CustomerName,
    Guid PaymentId,
    string PaymentName,
    PaymentMethodType PaymentMethod,
    int Installment,
    int InstallmentCount,
    DateOnly DueDate,
    decimal Amount,
    decimal FeeAmount,
    ReceivableStatus Status,
    DateOnly? ReceivedOn,
    decimal? ReceivedAmount,
    string? FinancialAccountName,
    string? Notes);
