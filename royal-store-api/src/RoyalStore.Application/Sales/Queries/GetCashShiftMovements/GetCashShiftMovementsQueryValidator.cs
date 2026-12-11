using FluentValidation;
using RoyalStore.Application.Common.Pagination;

namespace RoyalStore.Application.Sales.Queries.GetCashShiftMovements;

public sealed class GetCashShiftMovementsQueryValidator : AbstractValidator<GetCashShiftMovementsQuery>
{
    public GetCashShiftMovementsQueryValidator()
    {
        RuleFor(x => x.CashShiftId).NotEmpty();

        RuleFor(x => x.Page!)
            .SetValidator(new PageRequestValidator())
            .When(x => x.Page is not null);
    }
}
