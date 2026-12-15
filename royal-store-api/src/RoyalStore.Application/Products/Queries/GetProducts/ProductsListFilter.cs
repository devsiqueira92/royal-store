using RoyalStore.Domain.Catalog;

namespace RoyalStore.Application.Products.Queries.GetProducts;

/// <summary>
/// Products list filters; all optional, combined with AND. The search term is already normalized.
/// <see cref="StagnantSince"/> keeps only stagnant products (see <see cref="StagnantProducts"/>).
/// </summary>
public sealed record ProductsListFilter(
    bool? IsActive = null,
    Guid? CategoryId = null,
    StockStatus? StockStatus = null,
    Guid? SupplierId = null,
    string? NormalizedSearchTerm = null,
    ItemType? Type = null,
    DateTime? StagnantSince = null);
