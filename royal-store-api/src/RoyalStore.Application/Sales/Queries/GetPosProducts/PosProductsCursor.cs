using RoyalStore.Domain.Catalog;
using System.Text.Json.Serialization;

namespace RoyalStore.Application.Sales.Queries.GetPosProducts;

/// <summary>
/// Keyset key of the POS catalog: by product name, then by size inside the product. The ids keep products with the
/// same name, and variants with the same size, in a stable order (067 FR-010).
/// </summary>
public sealed record PosProductsCursor(
    [property: JsonRequired] string NormalizedName,
    [property: JsonRequired] Guid ProductId,
    [property: JsonRequired] string Size,
    [property: JsonRequired] Guid VariantId);

/// <summary>
/// One sellable variant of a page, with its place in the list: only the values the POS shows, read in a single
/// statement (no entity is loaded). <see cref="Price"/> is the default-list price; <see cref="Fiscal"/> is the
/// classification in force (<see cref="ProductFiscalProfile.Resolve"/>).
/// </summary>
public sealed record PosProductRow(
    PosProductsCursor Key,
    Guid ProductId,
    Guid VariantId,
    string ProductName,
    string Category,
    string? CategoryColor,
    string? VariantColor,
    string? Barcode,
    string Sku,
    decimal? Price,
    string? CoverImage,
    string? VariantSize,
    bool StockTrack,
    decimal? StockQuantity,
    string Origin,
    ItemType Type,
    string? Ncm,
    ProductFiscalProfile Fiscal);
