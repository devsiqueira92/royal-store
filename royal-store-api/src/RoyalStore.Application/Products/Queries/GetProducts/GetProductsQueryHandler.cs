using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Queries.GetProducts;

public sealed class GetProductsQueryHandler(IProductRepository productRepository, TimeProvider timeProvider)
    : IRequestHandler<GetProductsQuery, Result<CursorPageResponse<ProductListItemResponse>>>
{
    public async Task<Result<CursorPageResponse<ProductListItemResponse>>> Handle(
        GetProductsQuery request,
        CancellationToken cancellationToken)
    {
        var page = request.Page ?? new PageRequest();
        var after = CursorCodec.Decode<ProductsListCursor>(page.Cursor);
        if (after.IsFailure)
            return Result<CursorPageResponse<ProductListItemResponse>>.Failure(after.Error);

        var term = TextSearchNormalizer.Normalize(request.Search);
        var filter = new ProductsListFilter(
            request.IsActive, request.CategoryId, request.StockStatus, request.SupplierId,
            term.Length == 0 ? null : term, request.Type,
            request.Stagnant ? StagnantProducts.Since(timeProvider.GetUtcNow().UtcDateTime) : null);

        // One extra row tells whether another page exists (067 FR-008).
        var rows = await productRepository.GetPageAsync(filter, after.Value, page.Size + 1, cancellationToken);

        var response = CursorPage.Create(rows, page.Size, r => new ProductsListCursor(r.CreatedAt, r.Id), r => r);
        return Result<CursorPageResponse<ProductListItemResponse>>.Success(response);
    }
}
