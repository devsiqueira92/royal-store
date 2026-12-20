using FluentValidation;
using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Queries.GetProductStockMovements;

/// <summary>Keyset key of a product's stock history: newest first, then by id.</summary>
public sealed record StockMovementsCursor(DateTimeOffset OccurredAt, Guid Id);

/// <summary>Where a product's stock and cost came from (074 US2), newest first, one cursor page at a time.</summary>
public sealed record GetProductStockMovementsQuery(Guid ProductId, PageRequest? Page = null)
    : IRequest<Result<CursorPageResponse<StockMovementResponse>>>;

public sealed class GetProductStockMovementsQueryValidator : AbstractValidator<GetProductStockMovementsQuery>
{
    public GetProductStockMovementsQueryValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();

        RuleFor(x => x.Page!)
            .SetValidator(new PageRequestValidator())
            .When(x => x.Page is not null);
    }
}

public sealed class GetProductStockMovementsQueryHandler(
    IProductRepository productRepository,
    IStockMovementRepository stockMovementRepository)
    : IRequestHandler<GetProductStockMovementsQuery, Result<CursorPageResponse<StockMovementResponse>>>
{
    public async Task<Result<CursorPageResponse<StockMovementResponse>>> Handle(
        GetProductStockMovementsQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page ?? new PageRequest();
        var after = CursorCodec.Decode<StockMovementsCursor>(page.Cursor);
        if (after.IsFailure)
            return after.Error;

        // The tenant filter makes another store's product indistinguishable from a missing one.
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null)
            return Error.NotFound("product.not_found", "Product not found.");

        var rows = await stockMovementRepository.GetProductPageAsync(
            request.ProductId, after.Value, page.Size + 1, cancellationToken);

        // A removed variant keeps its history (074 edge cases) with no label to show.
        var labels = product.Variants.ToDictionary(v => v.Id, v => v.BuildLabel(product));

        return CursorPage.Create(rows, page.Size, r => new StockMovementsCursor(r.OccurredAt, r.Id),
            r => StockMovementResponse.From(r, labels.GetValueOrDefault(r.VariantId)));
    }
}
