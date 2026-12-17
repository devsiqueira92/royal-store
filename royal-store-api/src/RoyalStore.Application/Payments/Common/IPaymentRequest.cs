using RoyalStore.Application.Accounts.Common;
using RoyalStore.Application.Payments.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Payments.Common;

/// <summary>The body shared by create and update.</summary>
public interface IPaymentRequest
{
    string Name { get; }

    /// <summary>Fiscal code: "01" cash, "03" credit card, "15" bank slip…</summary>
    string PaymentType { get; }

    int MaxInstallments { get; }

    /// <summary>visa, mastercard, elo… Null or empty accepts any brand.</summary>
    IReadOnlyList<string>? AcceptedBrands { get; }

    /// <summary>The complete set of fees.</summary>
    IReadOnlyList<PaymentFeeDto>? Fees { get; }

    /// <summary>Percent off. Null creates with 0, and an update keeps what is stored.</summary>
    int? Discount { get; }

    /// <summary>Whether the customer pays the fees. Null creates with it off, and an update keeps what is
    /// stored.</summary>
    bool? PassFeesToCustomer { get; }

    /// <summary>D+N of the first installment. Sent with <see cref="SettlementIntervalDays"/> or not at all:
    /// null creates with the type's default, and an update keeps what is stored.</summary>
    int? SettlementDays { get; }

    /// <summary>Days between installments; 0 receives them all on the first one's day.</summary>
    int? SettlementIntervalDays { get; }
}

/// <summary>The request's codes and names turned into domain values.</summary>
internal sealed record PaymentValues(
    PaymentMethodType PaymentMethod,
    IReadOnlyList<CardBrand> AcceptedBrands,
    IReadOnlyList<PaymentFeeSpec> Fees,
    SettlementTerms? Settlement)
{
    public static Result<PaymentValues> From(IPaymentRequest request)
    {
        if (!TryParseFiscalCode(request.PaymentType, out var method))
            return Error.Validation("payment.type_invalid", "Payment type must be a known fiscal code, such as \"01\" or \"03\".");

        var brands = new List<CardBrand>();
        foreach (var name in request.AcceptedBrands ?? [])
        {
            if (!ApiNames.TryParse<CardBrand>(name, out var brand))
                return Error.Validation("payment.brand_invalid", $"Card brand '{name}' is invalid.");

            brands.Add(brand);
        }

        var fees = new List<PaymentFeeSpec>();
        foreach (var fee in request.Fees ?? [])
        {
            if (!ApiNames.TryParse<PaymentFeeType>(fee.Type, out var type))
                return Error.Validation("payment.fee_type_invalid", $"Fee type '{fee.Type}' is invalid.");

            if (!ApiNames.TryParse<FeeValueType>(fee.ValueType, out var valueType))
                return Error.Validation("payment.fee_value_type_invalid", "Fee value type must be percentage or fixed.");

            if (!TryParseOptional<CardBrand>(fee.Brand, out var brand))
                return Error.Validation("payment.brand_invalid", $"Card brand '{fee.Brand}' is invalid.");

            if (!TryParseOptional<FeePeriod>(fee.Period, out var period))
                return Error.Validation("payment.fee_period_invalid", "Fee period must be daily or monthly.");

            fees.Add(new PaymentFeeSpec(type, valueType, fee.Value, brand, fee.Installments, period, fee.Description));
        }

        SettlementTerms? settlement = request is { SettlementDays: { } first, SettlementIntervalDays: { } interval }
            ? new SettlementTerms(first, interval)
            : null;

        return new PaymentValues(method, brands, fees, settlement);
    }

    /// <summary>Exactly the two digits of a <see cref="PaymentMethodType"/> value.</summary>
    private static bool TryParseFiscalCode(string? code, out PaymentMethodType method)
    {
        method = Enum.GetValues<PaymentMethodType>().FirstOrDefault(m => ((int)m).ToString("D2") == code?.Trim());
        return method != default;
    }

    private static bool TryParseOptional<TEnum>(string? name, out TEnum? value) where TEnum : struct, Enum
    {
        value = null;
        if (string.IsNullOrWhiteSpace(name))
            return true;

        if (!ApiNames.TryParse<TEnum>(name, out var parsed))
            return false;

        value = parsed;
        return true;
    }
}
