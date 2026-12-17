using FluentValidation;

namespace RoyalStore.Application.Receivables.Queries.GetReceivables;

public sealed class GetReceivablesValidator : AbstractValidator<GetReceivablesQuery>
{
    public GetReceivablesValidator()
    {
        RuleFor(x => x.Filter).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, GetReceivablesQuery.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x)
            .Must(x => x.DueFrom is null || x.DueTo is null || x.DueFrom <= x.DueTo)
            .WithName("DueTo")
            .WithMessage("The end of the period must not come before its start.");
    }
}
