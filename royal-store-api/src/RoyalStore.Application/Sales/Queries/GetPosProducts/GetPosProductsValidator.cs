using FluentValidation;
using RoyalStore.Application.Common.Pagination;

namespace RoyalStore.Application.Sales.Queries.GetPosProducts;

public sealed class GetPosProductsValidator : AbstractValidator<GetPosProductsQuery>
{
    public const int MaxSearchLength = 100;

    public GetPosProductsValidator()
    {
        RuleFor(x => x.CategoryId)
            .NotEqual(Guid.Empty)
            .When(x => x.CategoryId.HasValue)
            .WithMessage("The 'category-id' filter must be a non-empty identifier.");

        RuleFor(x => x.Search)
            .MaximumLength(MaxSearchLength)
            .WithMessage($"The 'search' parameter must not exceed {MaxSearchLength} characters.");

        RuleFor(x => x.Page!)
            .SetValidator(new PageRequestValidator())
            .When(x => x.Page is not null);
    }
}
