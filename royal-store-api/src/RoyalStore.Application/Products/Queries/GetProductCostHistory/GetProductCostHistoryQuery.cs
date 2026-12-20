using FluentValidation;
using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Queries.GetProductCostHistory;

/// <summary>The latest <see cref="MaxPoints"/> events that set a product's average cost (074 phase 4).</summary>
public sealed record GetProductCostHistoryQuery(Guid ProductId) : IRequest<Result<ProductCostHistoryResponse>>
{
    public const int MaxPoints = 50;
}

public sealed class GetProductCostHistoryQueryValidator : AbstractValidator<GetProductCostHistoryQuery>
{
    public GetProductCostHistoryQueryValidator() => RuleFor(x => x.ProductId).NotEmpty();
}

public sealed class GetProductCostHistoryQueryHandler(
    IProductRepository productRepository,
    IStockMovementRepository stockMovementRepository)
    : IRequestHandler<GetProductCostHistoryQuery, Result<ProductCostHistoryResponse>>
{
    // A purchase line per variant: generous enough that the latest MaxPoints events are whole.
    private const int MovementsToRead = GetProductCostHistoryQuery.MaxPoints * 20;
    private const int CostDecimals = 4;

    public async Task<Result<ProductCostHistoryResponse>> Handle(
        GetProductCostHistoryQuery request, CancellationToken cancellationToken)
    {
        // The tenant filter makes another store's product indistinguishable from a missing one.
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null)
            return Error.NotFound("product.not_found", "Product not found.");

        var rows = await stockMovementRepository.GetCostHistoryAsync(request.ProductId, MovementsToRead, cancellationToken);

        var points = rows
            // A purchase (or its cancellation) is one event; opening balances of one product share their instant.
            .GroupBy(r => (r.Type, Key: r.SourceId?.ToString() ?? r.OccurredAt.UtcTicks.ToString()))
            .Select(ToPoint)
            .OrderByDescending(p => p.OccurredAt)
            .Take(GetProductCostHistoryQuery.MaxPoints)
            .OrderBy(p => p.OccurredAt)
            .ToList();

        return new ProductCostHistoryResponse(product.Id, product.BaseCostPrice, product.CostFromPurchases, points);
    }

    internal static CostHistoryPoint ToPoint(IEnumerable<StockMovementRow> group)
    {
        var lines = group.ToList();
        var quantity = lines.Sum(l => l.Quantity);
        var weight = lines.Sum(l => Math.Abs(l.Quantity));
        var unitCost = weight == 0
            ? lines[0].UnitCost
            : Math.Round(lines.Sum(l => Math.Abs(l.Quantity) * l.UnitCost) / weight, CostDecimals, MidpointRounding.AwayFromZero);

        // Lines move the average one after another: the chain starts where no other line ended, and ends
        // where no other line starts. Equal costs make that ambiguous, but then any pick gives the same value.
        var first = lines.FirstOrDefault(l => !lines.Any(o => o.Id != l.Id && o.AverageCostAfter == l.AverageCostBefore)) ?? lines[^1];
        var last = lines.FirstOrDefault(l => !lines.Any(o => o.Id != l.Id && o.AverageCostBefore == l.AverageCostAfter)) ?? lines[0];

        return new CostHistoryPoint(
            lines.Max(l => l.OccurredAt),
            StockMovementResponse.ToName(lines[0].Type),
            lines[0].SourceId,
            lines[0].PurchaseNumber,
            quantity,
            unitCost,
            first.AverageCostBefore,
            last.AverageCostAfter);
    }
}
