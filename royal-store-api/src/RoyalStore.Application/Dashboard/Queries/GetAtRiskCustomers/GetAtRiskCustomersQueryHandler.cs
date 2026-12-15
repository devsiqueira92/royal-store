using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;

namespace RoyalStore.Application.Dashboard.Queries.GetAtRiskCustomers;

/// <summary>
/// The database narrows to customers past the recency cut; the segment itself comes from
/// <see cref="CustomerRfm"/>, so the list always agrees with the customer details.
/// </summary>
public sealed class GetAtRiskCustomersQueryHandler(ICustomerPurchaseReader reader, TimeProvider timeProvider)
    : IRequestHandler<GetAtRiskCustomersQuery, Result<AtRiskCustomersResponse>>
{
    public async Task<Result<AtRiskCustomersResponse>> Handle(
        GetAtRiskCustomersQuery query, CancellationToken cancellationToken)
    {
        var take = Math.Clamp(query.Take, 1, GetAtRiskCustomersQuery.MaxTake);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        // DaysSince counts calendar days: more than LapsedAfterDays means a last purchase before this date.
        var lapsed = await reader.GetLapsedAsync(
            now.AddDays(-CustomerRfm.WindowDays),
            now.Date.AddDays(-CustomerRfm.LapsedAfterDays),
            cancellationToken);

        var atRisk = lapsed.Customers
            .Select(c => (Customer: c, Days: CustomerRfm.DaysSince(c.LastPurchaseAt, now)))
            .Where(x => CustomerRfm.Calculate(
                    x.Days, x.Customer.PurchasesInWindow, x.Customer.SpentInWindow, lapsed.StoreAverageSpentInWindow)
                .Segment == RfmSegment.AtRisk)
            .Select(x => new AtRiskCustomerRow(
                x.Customer.CustomerId,
                x.Customer.Name,
                x.Customer.LastPurchaseAt,
                x.Days,
                x.Customer.PurchasesInWindow,
                x.Customer.SpentInWindow))
            .ToList();

        var items = atRisk
            .OrderByDescending(c => c.SpentInWindow)
            .ThenByDescending(c => c.PurchasesInWindow)
            .ThenBy(c => c.Name)
            .Take(take)
            .ToList();

        return new AtRiskCustomersResponse(atRisk.Count, atRisk.Sum(c => c.SpentInWindow), items);
    }
}
