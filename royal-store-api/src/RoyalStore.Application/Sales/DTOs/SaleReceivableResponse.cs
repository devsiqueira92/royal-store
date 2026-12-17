using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Sales.DTOs;

/// <summary>An installment received after the day of the sale. <paramref name="Status"/> is the camelCase
/// name of a <see cref="ReceivableStatus"/>; a pending one past <paramref name="DueDate"/> is overdue.</summary>
public sealed record SaleReceivableResponse(
    int Installment,
    DateOnly DueDate,
    decimal Amount,
    decimal FeeAmount,
    decimal NetAmount,
    string Status)
{
    public static SaleReceivableResponse From(SalePaymentReceivable receivable) => new(
        receivable.Installment,
        receivable.DueDate,
        receivable.Amount,
        receivable.FeeAmount,
        receivable.NetAmount,
        ApiNames.Of(receivable.Status));
}
