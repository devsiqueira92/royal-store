using MediatR;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Queries.GetProducts;

/// <summary>The store's products, newest first (by creation), one cursor page at a time (067).</summary>
public record GetProductsQuery(
    bool? IsActive,
    Guid? CategoryId,
    StockStatus? StockStatus = null,
    Guid? SupplierId = null,
    string? Search = null,
    PageRequest? Page = null,
    ItemType? Type = null,
    bool Stagnant = false)
    : IRequest<Result<CursorPageResponse<ProductListItemResponse>>>;
