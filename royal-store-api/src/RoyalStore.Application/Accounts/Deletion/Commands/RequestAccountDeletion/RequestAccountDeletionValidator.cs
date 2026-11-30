using FluentValidation;

namespace RoyalStore.Application.Accounts.Deletion.Commands.RequestAccountDeletion;

public sealed class RequestAccountDeletionValidator : AbstractValidator<RequestAccountDeletionCommand>
{
    public RequestAccountDeletionValidator()
    {
        RuleFor(x => x.Password)
            .NotEmpty().WithErrorCode("account_deletion.password_required")
            .WithMessage("Password is required to delete the account.");
    }
}
