using FluentValidation;
using RoyalStore.Application.Common.Pagination;

namespace RoyalStore.Application.Products.Queries.GetProductsByIds;

public sealed class GetProductsByIdsQueryValidator : AbstractValidator<GetProductsByIdsQuery>
{
    public GetProductsByIdsQueryValidator()
    {
        RuleFor(x => x.Ids)
            .NotEmpty()
            .Must(ids => ids.Count <= PageRequest.MaxPageSize)
            .WithMessage($"The 'ids' parameter accepts at most {PageRequest.MaxPageSize} ids.");
    }
}
