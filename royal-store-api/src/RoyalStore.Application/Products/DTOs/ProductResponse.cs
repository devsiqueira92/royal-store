using RoyalStore.Domain.Catalog;

namespace RoyalStore.Application.Products.DTOs;

public record ProductResponse(
    Guid Id,
    Guid TenantId,
    Guid CategoryId,
    string CategoryName,
    string? CategoryColor,
    string Name,
    string Sku,
    string? Description,
    bool IsActive,
    string UnitOfMeasure,
    int Type,
    bool StockTrack,
    decimal BaseCostPrice,
    string? Ncm,
    string? Cest,
    string Origin,
    string? Nbs,
    string? IssCode,
    ProductMeasureResponse Measure,
    Guid? TaxProfileTemplateId,
    bool OverrideTaxProfile,
    string? DefaultCfop,
    string? IcmsCst,
    string? PisCofinsCst,
    bool? IsSelectiveTax,
    int Version,
    string? CoverPhotoUrl,
    IReadOnlyList<ProductPhotoResponse> Photos,
    IReadOnlyList<ProductVariantResponse> Variants,
    Guid? SupplierId,
    string? SupplierName,
    IReadOnlyList<ProductPriceResponse> Prices,
    Guid? CostCompositionId,
    IReadOnlyList<ProductCostItemResponse> CostItems,
    DateTimeOffset CreatedAt,
    bool CostFromPurchases)
{
    public static ProductResponse From(Product product) =>
        new(product.Id, product.TenantId, product.CategoryId,
            product.Category.Name, product.Category.Color,
            product.Name, product.Sku, product.Description, product.IsActive,
            product.UnitOfMeasure, (int)product.Type, product.StockTrack,
            product.BaseCostPrice,
            product.Ncm, product.Cest, product.Origin.ToString(),
            product.Nbs, product.IssCode,
            ProductMeasureResponse.From(product.Measure),
            product.TaxProfileTemplateId, product.OverrideTaxProfile,
            product.DefaultCfop, product.IcmsCst, product.PisCofinsCst, product.IsSelectiveTax,
            product.Version,
            product.Photos.FirstOrDefault(p => p.IsCover)?.Url,
            product.Photos.Select(p => new ProductPhotoResponse(p.Id, p.Url, p.IsCover)).ToList(),
            product.Variants.Select(v => ProductVariantResponse.From(v, product)).ToList(),
            product.SupplierId, product.Supplier?.Name,
            product.Prices
                .Select(price => ProductPriceResponse.From(price, product))
                .OrderByDescending(p => p.IsDefault)
                .ThenBy(p => p.PriceListName)
                .ToList(),
            product.CostComposition?.Id,
            // Ordered in memory, not by a filtered Include (063 research D4). A product with no list
            // gets an empty list, never a missing field (064 FR-021).
            (product.CostComposition?.Items ?? [])
                .OrderBy(c => c.SortOrder)
                .Select(ProductCostItemResponse.From)
                .ToList(),
            product.CreatedAt,
            // True once a purchase set the cost: the form shows it read-only as the average cost (074 FR-014).
            product.CostFromPurchases);
}
