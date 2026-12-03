using FluentValidation;
using RoyalStore.Application.Payments.Common;

namespace RoyalStore.Application.Payments.Commands.UpdatePayment;

public sealed class UpdatePaymentValidator : PaymentRequestValidator<UpdatePaymentCommand>
{
    public UpdatePaymentValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
