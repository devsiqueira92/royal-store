using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Payments.DTOs;

/// <summary><paramref name="PaymentMethod"/> is the enum (a number in JSON) and
/// <paramref name="PaymentType"/> its fiscal code ("03"); <paramref name="Name"/> is the store's own.</summary>
public record PaymentResponse(
    Guid Id,
    string Name,
    PaymentMethodType PaymentMethod,
    string PaymentType,
    int MaxInstallments,
    IReadOnlyList<string> AcceptedBrands,
    IReadOnlyList<PaymentFeeDto> Fees,
    bool PassFeesToCustomer,
    int SettlementDays,
    int SettlementIntervalDays,
    int Discount,
    bool Active)
{
    public static PaymentResponse From(Payment payment) => new(
        payment.Id,
        payment.Name,
        payment.PaymentMethod,
        payment.PaymentType,
        payment.MaxInstallments,
        [.. payment.AcceptedBrands.Select(ApiNames.Of)],
        [.. payment.Fees
            .OrderBy(f => f.Brand)
            .ThenBy(f => f.Installments)
            .ThenBy(f => f.Type)
            .ThenBy(f => f.ValueType)
            .Select(PaymentFeeDto.From)],
        payment.PassFeesToCustomer,
        payment.SettlementDays,
        payment.SettlementIntervalDays,
        payment.Discount,
        payment.Active);
}
