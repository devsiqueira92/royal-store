using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Customers.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;

namespace RoyalStore.Application.Customers.Queries.GetCustomerPurchaseHistory;

/// <summary>One reader call: customer existence, totals and latest sales come from the same tenant-scoped read.</summary>
public sealed class GetCustomerPurchaseHistoryQueryHandler(
    ICustomerPurchaseReader reader,
    TimeProvider timeProvider)
    : IRequestHandler<GetCustomerPurchaseHistoryQuery, Result<CustomerPurchaseHistoryResponse>>
{
    public async Task<Result<CustomerPurchaseHistoryResponse>> Handle(
        GetCustomerPurchaseHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var data = await reader.GetAsync(
            request.CustomerId, now.AddDays(-CustomerRfm.WindowDays), request.Take, cancellationToken);
        if (data is null)
            return CustomerErrors.NotFound;

        var totals = data.Totals;
        int? daysSinceLastPurchase = totals.LastPurchaseAt is { } last
            ? CustomerRfm.DaysSince(last, now)
            : null;

        var rfm = CustomerRfm.Calculate(
            daysSinceLastPurchase, totals.PurchasesInWindow, totals.SpentInWindow, totals.StoreAverageSpentInWindow);

        return new CustomerPurchaseHistoryResponse(
            CustomerRfmResponse.From(totals, daysSinceLastPurchase, rfm),
            data.RecentPurchases);
    }
}
