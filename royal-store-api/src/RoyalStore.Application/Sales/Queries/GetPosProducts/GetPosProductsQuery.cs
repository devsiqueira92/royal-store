using MediatR;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Sales.Queries.GetPosProducts;

/// <summary>The sellable variants, by product name, one cursor page at a time (067).</summary>
/// <param name="InStockOnly">Leaves out sold-out variants. Items without stock control always stay.</param>
/// <param name="Search">Part of the name, SKU or barcode.</param>
public record GetPosProductsQuery(
    Guid? CategoryId, bool InStockOnly = false, string? Search = null, PageRequest? Page = null)
    : IRequest<Result<CursorPageResponse<PosProductDto>>>;
