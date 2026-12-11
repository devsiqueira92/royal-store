using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Sales.Queries.GetPosProducts;

public sealed class GetPosProductsQueryHandler(
    IProductRepository productRepository, IIbptTaxRepository ibptTaxRepository, TimeProvider timeProvider)
    : IRequestHandler<GetPosProductsQuery, Result<CursorPageResponse<PosProductDto>>>
{
    private static readonly TimeZoneInfo StoreTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public async Task<Result<CursorPageResponse<PosProductDto>>> Handle(
        GetPosProductsQuery request,
        CancellationToken cancellationToken)
    {
        var page = request.Page ?? new PageRequest();
        var after = CursorCodec.Decode<PosProductsCursor>(page.Cursor);
        if (after.IsFailure)
            return after.Error;

        var term = TextSearchNormalizer.Normalize(request.Search);
        var filter = new PosProductsFilter(request.CategoryId, request.InStockOnly,
            term.Length == 0 ? null : new PosProductsSearch(term, request.Search!.Trim().ToLowerInvariant()));

        // One extra row tells whether another page exists (067 FR-008). The rows carry the full product
        // PosProductDto.From needs: fiscal classification, cover and default-list price.
        var rows = await productRepository.GetPosPageAsync(filter, after.Value, page.Size + 1, cancellationToken);

        var codes = rows
            .Select(r => r.Product.Ncm)
            .Where(ncm => !string.IsNullOrWhiteSpace(ncm))
            .Select(ncm => ncm!)
            .Distinct()
            .ToList();

        // IBPT rates are in force by the store's calendar day, not UTC's.
        var asOf = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), StoreTimeZone).DateTime);
        var ibptByCode = await ibptTaxRepository.GetCurrentByCodesAsync(codes, asOf, cancellationToken);

        var response = CursorPage.Create(rows, page.Size, r => r.Key, r => PosProductDto.From(
            r.Product,
            r.Variant,
            r.Product.Ncm is not null && ibptByCode.TryGetValue(r.Product.Ncm, out var ibptTax) ? ibptTax : null));
        return response;
    }
}
