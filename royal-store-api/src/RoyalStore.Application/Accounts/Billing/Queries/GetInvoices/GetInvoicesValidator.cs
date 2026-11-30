using FluentValidation;

namespace RoyalStore.Application.Accounts.Billing.Queries.GetInvoices;

public sealed class GetInvoicesValidator : AbstractValidator<GetInvoicesQuery>
{
    public GetInvoicesValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, GetInvoicesQuery.MaxLimit)
            .WithErrorCode("billing.invalid_limit")
            .WithMessage($"Limit must be between 1 and {GetInvoicesQuery.MaxLimit}.");
    }
}
