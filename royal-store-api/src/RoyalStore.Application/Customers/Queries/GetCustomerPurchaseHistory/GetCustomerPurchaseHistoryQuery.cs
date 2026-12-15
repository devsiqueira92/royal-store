using MediatR;
using RoyalStore.Application.Customers.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Customers.Queries.GetCustomerPurchaseHistory;

/// <param name="Take">How many of the latest sales to list (0: RFM only, e.g. checkout segment); the RFM summary always covers every sale.</param>
public sealed record GetCustomerPurchaseHistoryQuery(Guid CustomerId, int Take = GetCustomerPurchaseHistoryQuery.DefaultTake)
    : IRequest<Result<CustomerPurchaseHistoryResponse>>
{
    public const int DefaultTake = 10;
    public const int MaxTake = 50;
}
