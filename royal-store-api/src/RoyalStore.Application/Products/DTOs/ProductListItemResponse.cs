namespace RoyalStore.Application.Products.DTOs;

/// <summary>
/// One row of the products list: only what the table shows. The variants carry just their stock
/// figures, enough for the Status column (see the UI's getStockDisplayStatus); the full product
/// comes from <c>GET /api/products/{id}</c>.
/// </summary>
/// <param name="BaseCostPrice">Unit cost (cost composition included): what the pricing table prices from.</param>
/// <param name="SalePrice">Sale price on the store's default price list; null when the product has none.</param>
public sealed record ProductListItemResponse(
    Guid Id,
    string Name,
    string? CoverPhotoUrl,
    string Sku,
    Guid CategoryId,
    string CategoryName,
    string? CategoryColor,
    bool IsActive,
    bool StockTrack,
    IReadOnlyList<ProductListVariantResponse> Variants,
    decimal? SalePrice,
    decimal BaseCostPrice,
    DateTimeOffset CreatedAt);

public sealed record ProductListVariantResponse(decimal? StockQuantity, decimal? MinStockQuantity);
