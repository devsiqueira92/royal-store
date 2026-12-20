using FluentValidation;
using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Queries.SearchPurchasableVariants;

/// <summary>Search terms as the repository matches them: normalized for name and SKU, lower-case for barcode.</summary>
public sealed record PurchasableVariantsSearch(string Normalized, string Barcode);

/// <summary>One variant of an active product of the product kind, as the purchase form lists it.</summary>
public sealed record PurchasableVariantRow(
    Guid ProductId,
    Guid VariantId,
    string ProductName,
    string? Size,
    string? Color,
    string? OptionName,
    string Sku,
    string? Barcode,
    bool StockTrack,
    decimal? StockQuantity,
    decimal CurrentCost);

/// <summary>A variant the purchase form can add. <c>CurrentCost</c> is the product's cost today (its average once bought).</summary>
public sealed record PurchasableVariantResponse(
    Guid ProductId,
    Guid VariantId,
    string ProductName,
    string VariantLabel,
    string Sku,
    string? Barcode,
    bool StockTrack,
    decimal? StockQuantity,
    decimal CurrentCost);

/// <summary>
/// Variants that can go on a purchase (074 US1): active items of the product kind, matched by name, SKU or barcode.
/// A short list, not a page: the form shows the best matches while the user types.
/// </summary>
public sealed record SearchPurchasableVariantsQuery(string? Search, int Take = SearchPurchasableVariantsQuery.DefaultTake)
    : IRequest<Result<IReadOnlyList<PurchasableVariantResponse>>>
{
    public const int DefaultTake = 20;
    public const int MaxTake = 50;
}

public sealed class SearchPurchasableVariantsValidator : AbstractValidator<SearchPurchasableVariantsQuery>
{
    public SearchPurchasableVariantsValidator()
    {
        RuleFor(x => x.Take).InclusiveBetween(1, SearchPurchasableVariantsQuery.MaxTake);
        RuleFor(x => x.Search).MaximumLength(100);
    }
}

public sealed class SearchPurchasableVariantsQueryHandler(IProductRepository productRepository)
    : IRequestHandler<SearchPurchasableVariantsQuery, Result<IReadOnlyList<PurchasableVariantResponse>>>
{
    public async Task<Result<IReadOnlyList<PurchasableVariantResponse>>> Handle(
        SearchPurchasableVariantsQuery request, CancellationToken cancellationToken)
    {
        var term = TextSearchNormalizer.Normalize(request.Search);
        var search = term.Length == 0
            ? null
            : new PurchasableVariantsSearch(term, request.Search!.Trim().ToLowerInvariant());

        var rows = await productRepository.SearchPurchasableVariantsAsync(search, request.Take, cancellationToken);

        IReadOnlyList<PurchasableVariantResponse> response = rows
            .Select(r => new PurchasableVariantResponse(
                r.ProductId,
                r.VariantId,
                r.ProductName,
                Label(r),
                r.Sku,
                r.Barcode,
                r.StockTrack,
                r.StockQuantity,
                r.CurrentCost))
            .ToList();
        return Result<IReadOnlyList<PurchasableVariantResponse>>.Success(response);
    }

    /// <summary>Same rule as <c>ProductVariant.BuildLabel</c>: size / color / option, else the product's name.</summary>
    private static string Label(PurchasableVariantRow row)
    {
        var label = string.Join(" / ", new[] { row.Size, row.Color, row.OptionName }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => part!.Trim()));
        return label.Length == 0 ? row.ProductName : label;
    }
}
