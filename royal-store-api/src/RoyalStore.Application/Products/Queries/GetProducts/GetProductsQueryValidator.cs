using FluentValidation;
using RoyalStore.Application.Common.Pagination;

namespace RoyalStore.Application.Products.Queries.GetProducts;

public sealed class GetProductsQueryValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsQueryValidator()
    {
        RuleFor(x => x.Page!)
            .SetValidator(new PageRequestValidator())
            .When(x => x.Page is not null);
    }
}
