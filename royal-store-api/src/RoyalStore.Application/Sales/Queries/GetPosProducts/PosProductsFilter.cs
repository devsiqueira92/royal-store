namespace RoyalStore.Application.Sales.Queries.GetPosProducts;

/// <summary>POS catalog filters, combined with AND.</summary>
/// <param name="InStockOnly">Leaves out sold-out variants. Items without stock control always stay.</param>
/// <param name="Search">Part of the name or SKU (normalized) or of the barcode (as typed).</param>
public sealed record PosProductsFilter(
    Guid? CategoryId = null, bool InStockOnly = false, PosProductsSearch? Search = null);

public sealed record PosProductsSearch(string Normalized, string Barcode);
