using FluentValidation;

namespace RoyalStore.Application.Customers.Queries.GetCustomerPurchaseHistory;

public sealed class GetCustomerPurchaseHistoryQueryValidator : AbstractValidator<GetCustomerPurchaseHistoryQuery>
{
    public GetCustomerPurchaseHistoryQueryValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Take).InclusiveBetween(0, GetCustomerPurchaseHistoryQuery.MaxTake);
    }
}
