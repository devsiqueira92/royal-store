using FluentValidation;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Receivables.Commands.ReceiveReceivable;

public sealed class ReceiveReceivableValidator : AbstractValidator<ReceiveReceivableCommand>
{
    public ReceiveReceivableValidator()
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.FinancialAccountId)
            .NotEmpty().WithMessage("Financial account is required to receive an installment.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Received amount must be greater than zero.")
            .PrecisionScale(18, 2, true)
            .WithMessage("Received amount must have at most two decimal places.");

        RuleFor(x => x.Notes).MaximumLength(SalePaymentReceivable.NotesMaxLength);
    }
}
