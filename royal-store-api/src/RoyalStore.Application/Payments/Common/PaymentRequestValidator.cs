using FluentValidation;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Payments.Common;

/// <summary>Shape of the payment method body; the rules between its fields live in <see cref="Payment"/>.</summary>
public abstract class PaymentRequestValidator<T> : AbstractValidator<T> where T : IPaymentRequest
{
    /// <summary>Every brand × every installment count, with room for several fee types.</summary>
    private const int MaxFees = 1000;

    protected PaymentRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Payment method name is required.")
            .MaximumLength(Payment.NameMaxLength);

        RuleFor(x => x.PaymentType)
            .NotEmpty().WithMessage("Payment type is required.");

        RuleFor(x => x.MaxInstallments)
            .InclusiveBetween(1, Payment.MaxInstallmentsLimit)
            .WithMessage($"Max installments must be between 1 and {Payment.MaxInstallmentsLimit}.");

        RuleFor(x => x.Discount)
            .InclusiveBetween(0, 100).WithMessage("Discount must be between 0 and 100.");

        RuleFor(x => x.SettlementDays)
            .InclusiveBetween(0, SettlementTerms.MaxDays)
            .WithMessage($"Settlement days must be between 0 and {SettlementTerms.MaxDays}.");

        RuleFor(x => x.SettlementIntervalDays)
            .InclusiveBetween(0, SettlementTerms.MaxDays)
            .WithMessage($"Settlement interval must be between 0 and {SettlementTerms.MaxDays} days.");

        RuleFor(x => x)
            .Must(x => x.SettlementDays.HasValue == x.SettlementIntervalDays.HasValue)
            .WithName("SettlementIntervalDays")
            .WithMessage("Settlement days and interval are sent together.");

        RuleFor(x => x.Fees)
            .Must(fees => fees is null || fees.Count <= MaxFees)
            .WithMessage($"At most {MaxFees} fees are accepted.");

        RuleForEach(x => x.Fees).NotNull().WithMessage("A fee cannot be null.");
    }
}
