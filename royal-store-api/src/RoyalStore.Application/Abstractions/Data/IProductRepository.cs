using RoyalStore.Application.Products.DTOs;
using RoyalStore.Application.Products.Queries.GetProducts;
using RoyalStore.Application.Purchases.Queries.SearchPurchasableVariants;
using RoyalStore.Application.Sales.Queries.GetPosProducts;
using RoyalStore.Domain.Catalog;

namespace RoyalStore.Application.Abstractions.Data;

public interface IProductRepository
{
    Task AddAsync(Product product, CancellationToken ct = default);
    Task AddVariantAsync(ProductVariant variant, CancellationToken ct = default);

    /// <summary>Registers a price added to an already-tracked product (see ProductPriceChanges).</summary>
    Task AddPriceAsync(ProductPrice price, CancellationToken ct = default);

    /// <summary>Registers the removal of a price taken off an already-tracked product.</summary>
    void RemovePrice(ProductPrice price);

    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>The item (active or not) holding <paramref name="sku"/> in this store, other than
    /// <paramref name="excludeProductId"/>; null when the SKU is free.</summary>
    Task<SkuOwner?> FindSkuOwnerAsync(string sku, Guid? excludeProductId, CancellationToken ct = default);

    /// <summary>The items (active or not) whose variants hold any of <paramref name="skus"/> in this
    /// store, other than <paramref name="excludeProductId"/>'s own variants.</summary>
    Task<IReadOnlyList<SkuOwner>> FindVariantSkuOwnersAsync(
        IReadOnlyCollection<string> skus, Guid? excludeProductId, CancellationToken ct = default);
    /// <summary>
    /// One page of the products list, newest first (CreatedAt, then Id, both descending),
    /// strictly after <paramref name="after"/>
    /// (null → first page). Read-only projection: no entity is loaded.
    /// </summary>
    Task<IReadOnlyList<ProductListItemResponse>> GetPageAsync(
        ProductsListFilter filter, ProductsListCursor? after, int take, CancellationToken ct = default);

    /// <summary>Full, read-only products for <paramref name="ids"/>; ids not found are left out.</summary>
    Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>The items in <paramref name="ids"/>, tracked, with nothing loaded but their prices and each
    /// price's list; ids not found are left out.</summary>
    Task<IReadOnlyList<Product>> GetForRepricingAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <param name="stagnantSince">Start of the stagnant window, for <see cref="ProductsSummary.StagnantCount"/>.</param>
    Task<ProductsSummary> GetSummaryAsync(
        Guid? categoryId, Guid? supplierId, DateTime stagnantSince, CancellationToken ct = default);
    Task UpdateAsync(Product product, int? expectedVersion, CancellationToken ct = default);

    /// <summary>Deletes the product for good, with its variants, photos and prices (cascade). Sales keep their
    /// snapshot: sale lines hold no foreign key to the catalog.</summary>
    void Remove(Product product);

    /// <summary>
    /// One page of the variants the POS can sell (active product with a price on the default list), by product
    /// name and size, strictly after <paramref name="after"/> (null → first page). Read-only.
    /// </summary>
    Task<IReadOnlyList<PosProductRow>> GetPosPageAsync(
        PosProductsFilter filter, PosProductsCursor? after, int take, CancellationToken ct = default);

    /// <summary>
    /// Loads, in a single round trip, the active products owning the supplied variants together with
    /// those variants and each product's tax profile template — everything a checkout needs to
    /// enrich its lines. Returns tracked entities, so the caller's later writes to the same
    /// instances (e.g. debiting stock) are picked up by SaveChanges. Tenant isolation comes from the
    /// global query filters.
    /// </summary>
    Task<IReadOnlyList<Product>> GetForCheckoutAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default);

    /// <summary>
    /// Read-only: the active products owning the supplied variants, with those variants and every
    /// price (and its list) — what pricing a cart on each price list needs.
    /// </summary>
    Task<IReadOnlyList<Product>> GetForPricingAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default);

    /// <summary>
    /// Read-only: the products (active or not) owning the supplied variants, each with every variant —
    /// what putting a variant on a purchase needs (its product's name and kind, its label) (074).
    /// </summary>
    Task<IReadOnlyList<Product>> GetForPurchaseAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default);

    /// <summary>
    /// Variants of active items of the product kind, ordered by product name, matched by name, SKU or barcode when
    /// <paramref name="search"/> is given (074 purchase form). Read-only projection.
    /// </summary>
    Task<IReadOnlyList<PurchasableVariantRow>> SearchPurchasableVariantsAsync(
        PurchasableVariantsSearch? search, int take, CancellationToken ct = default);

    /// <summary>
    /// Tracked: the products in <paramref name="ids"/> with every variant, so their total stock and weighted
    /// average cost can be recomputed (074 FR-010) and saved with the caller's SaveChanges.
    /// </summary>
    Task<IReadOnlyList<Product>> GetForStockAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
}
