using FluentValidation;

namespace RoyalStore.Application.Accounts.Security.Queries.GetMySecurityActivity;

public sealed class GetMySecurityActivityValidator : AbstractValidator<GetMySecurityActivityQuery>
{
    public GetMySecurityActivityValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, GetMySecurityActivityQuery.MaxLimit)
            .WithErrorCode("security.invalid_limit")
            .WithMessage($"Limit must be between 1 and {GetMySecurityActivityQuery.MaxLimit}.");
    }
}
