using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Payments.DTOs;

/// <summary>
/// One fee of a payment method, in requests and responses. Enums travel as camelCase names:
/// <paramref name="Type"/> bank, acquirer, transaction, anticipation, issuance, lateFine, lateInterest
/// or other; <paramref name="ValueType"/> percentage or fixed; <paramref name="Period"/> daily or
/// monthly. Null <paramref name="Brand"/> / <paramref name="Installments"/> apply to all of them.
/// </summary>
public sealed record PaymentFeeDto(
    string Type,
    string ValueType,
    decimal Value,
    string? Brand = null,
    int? Installments = null,
    string? Period = null,
    string? Description = null)
{
    public static PaymentFeeDto From(PaymentFee fee) => new(
        ApiNames.Of(fee.Type),
        ApiNames.Of(fee.ValueType),
        fee.Value,
        fee.Brand is { } brand ? ApiNames.Of(brand) : null,
        fee.Installments,
        fee.Period is { } period ? ApiNames.Of(period) : null,
        fee.Description);
}
