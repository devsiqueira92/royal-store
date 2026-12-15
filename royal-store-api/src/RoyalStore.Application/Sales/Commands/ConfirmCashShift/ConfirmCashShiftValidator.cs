using FluentValidation;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Sales.Commands.ConfirmCashShift;

public sealed class ConfirmCashShiftValidator : AbstractValidator<ConfirmCashShiftCommand>
{
    public ConfirmCashShiftValidator()
    {
        RuleFor(x => x.ShiftId).NotEmpty();

        RuleFor(x => x.ActualEndingCash)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Actual ending cash cannot be negative.");

        RuleFor(x => x.ClosingNote)
            .MaximumLength(CashShift.ClosingNoteMaxLength)
            .WithMessage($"Closing note must not exceed {CashShift.ClosingNoteMaxLength} characters.");
    }
}
