using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Sales.DTOs;

/// <summary>A fee applied to the sale. Enums travel as camelCase names, as in the payment methods API.</summary>
public sealed record SalePaymentFeeResponse(
    string Type,
    string ValueType,
    decimal Value,
    string? Period,
    string? Description,
    decimal Amount)
{
    public static SalePaymentFeeResponse From(SalePaymentFee fee) => new(
        ApiNames.Of(fee.Type),
        ApiNames.Of(fee.ValueType),
        fee.Value,
        fee.Period is { } period ? ApiNames.Of(period) : null,
        fee.Description,
        fee.Amount);
}
