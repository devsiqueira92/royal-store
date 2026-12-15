using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Dashboard.Queries.GetStagnantProducts;

/// <summary>One narrow read; ranking and totals are shaped in memory.</summary>
public sealed class GetStagnantProductsQueryHandler(ISalesDashboardReader reader, TimeProvider timeProvider)
    : IRequestHandler<GetStagnantProductsQuery, Result<StagnantProductsResponse>>
{
    public async Task<Result<StagnantProductsResponse>> Handle(
        GetStagnantProductsQuery query, CancellationToken cancellationToken)
    {
        var days = Math.Clamp(query.Days, GetStagnantProductsQuery.MinDays, GetStagnantProductsQuery.MaxDays);
        var take = Math.Clamp(query.Take, 1, GetStagnantProductsQuery.MaxTake);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var rows = await reader.GetStagnantProductsAsync(now.AddDays(-days), cancellationToken);

        var products = rows
            .Select(r =>
            {
                var since = r.LastSoldAtUtc ?? r.CreatedAt.UtcDateTime;
                return new StagnantProductRow(
                    r.ProductId,
                    r.ProductName,
                    r.StockQuantity,
                    Math.Round(r.StockQuantity * r.CostPrice, 2, MidpointRounding.AwayFromZero),
                    r.LastSoldAtUtc,
                    Math.Max(0, (int)(now - since).TotalDays));
            })
            .ToList();

        var items = products
            .OrderByDescending(p => p.StockValue)
            .ThenByDescending(p => p.DaysWithoutSale)
            .ThenBy(p => p.ProductName)
            .Take(take)
            .ToList();

        return new StagnantProductsResponse(days, products.Count, products.Sum(p => p.StockValue), items);
    }
}
