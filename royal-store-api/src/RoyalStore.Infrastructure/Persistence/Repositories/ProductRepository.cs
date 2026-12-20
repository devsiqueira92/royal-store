using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Application.Products.Queries.GetProducts;
using RoyalStore.Application.Purchases.Queries.SearchPurchasableVariants;
using RoyalStore.Application.Sales.Queries.GetPosProducts;
using RoyalStore.Domain.Catalog;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly RoyalStoreContext _context;

    public ProductRepository(RoyalStoreContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Product product, CancellationToken ct = default) =>
        await _context.Products.AddAsync(product, ct);

    public async Task AddVariantAsync(ProductVariant variant, CancellationToken ct = default) =>
        await _context.ProductVariants.AddAsync(variant, ct);

    public async Task AddPriceAsync(ProductPrice price, CancellationToken ct = default) =>
        await _context.ProductPrices.AddAsync(price, ct);

    public void RemovePrice(ProductPrice price) => _context.ProductPrices.Remove(price);

    // Split query: variants, photos, prices and the cost composition's items are collections on the
    // same parent; in a single statement they would multiply each other's rows (5 variants x 3
    // photos x 3 price lists = 45 rows per product, before cost items).
    // Exact match, like the (TenantId, Sku) unique index it mirrors; the query filter scopes the store.
    public async Task<SkuOwner?> FindSkuOwnerAsync(
        string sku, Guid? excludeProductId, CancellationToken ct = default) =>
        await _context.Products
            .AsNoTracking()
            .Where(p => p.Sku == sku && (excludeProductId == null || p.Id != excludeProductId))
            .Select(p => new SkuOwner(p.Sku, p.Name, p.IsActive))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<SkuOwner>> FindVariantSkuOwnersAsync(
        IReadOnlyCollection<string> skus, Guid? excludeProductId, CancellationToken ct = default) =>
        await _context.ProductVariants
            .AsNoTracking()
            .Where(v => v.Sku != null && skus.Contains(v.Sku)
                && (excludeProductId == null || v.ProductId != excludeProductId))
            .Join(_context.Products, v => v.ProductId, p => p.Id,
                (v, p) => new SkuOwner(v.Sku!, p.Name, p.IsActive))
            .ToListAsync(ct);

    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Include(p => p.Variants)
            .Include(p => p.Photos)
            .Include(p => p.Prices).ThenInclude(pp => pp.PriceList)
            .Include(p => p.CostComposition).ThenInclude(c => c!.Items)
            .Include(p => p.TaxProfileTemplate)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Include(p => p.Variants)
            .Include(p => p.Photos)
            .Include(p => p.Prices).ThenInclude(pp => pp.PriceList)
            .Include(p => p.CostComposition).ThenInclude(c => c!.Items)
            .Include(p => p.TaxProfileTemplate)
            .AsSplitQuery()
            .Where(p => ids.Contains(p.Id))
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Product>> GetForRepricingAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await _context.Products
            .Include(p => p.Prices).ThenInclude(pp => pp.PriceList)
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProductListItemResponse>> GetPageAsync(
        ProductsListFilter filter, ProductsListCursor? after, int take, CancellationToken ct = default)
    {
        var query = _context.Products.AsNoTracking().AsQueryable();

        if (filter.IsActive.HasValue)
            query = query.Where(p => p.IsActive == filter.IsActive.Value);

        if (filter.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);

        if (filter.Type.HasValue)
            query = query.Where(p => p.Type == filter.Type.Value);

        if (filter.SupplierId.HasValue)
            query = query.Where(p => p.SupplierId == filter.SupplierId.Value);

        if (filter.StockStatus.HasValue)
            query = WhereStockStatus(query, filter.StockStatus.Value);

        if (filter.StagnantSince.HasValue)
            query = WhereStagnant(query, filter.StagnantSince.Value);

        if (!string.IsNullOrEmpty(filter.NormalizedSearchTerm))
        {
            var pattern = "%" + filter.NormalizedSearchTerm + "%";
            query = query.Where(p =>
                EF.Functions.Like(EF.Property<string>(p, "NormalizedName"), pattern) ||
                EF.Functions.Like(EF.Property<string>(p, "NormalizedSku"), pattern) ||
                p.Variants.Any(v => EF.Functions.Like(EF.Property<string>(v, "NormalizedSku"), pattern)));
        }

        // Keyset: strictly after the last product delivered, as a row-value comparison
        // ("CreatedAt", "Id") < (@createdAt, @id): the same columns and direction as the ORDER BY
        // below, so every page costs the same (067 FR-007). Npgsql only writes a zero-offset
        // DateTimeOffset to "timestamp with time zone", hence ToUniversalTime.
        if (after is not null)
        {
            var afterCreatedAt = after.CreatedAt.ToUniversalTime();
            var afterId = after.Id;
            query = query.Where(p => EF.Functions.LessThan(
                ValueTuple.Create(p.CreatedAt, p.Id), ValueTuple.Create(afterCreatedAt, afterId)));
        }

        // Projected, not loaded: the list needs a handful of columns, the variants' stock figures
        // (Status column) and the default-list price, none of the product's other collections.
        return await query
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Take(take)
            .Select(p => new ProductListItemResponse(
                p.Id,
                p.Name,
                p.Photos.Where(ph => ph.IsCover).Select(ph => ph.Url).FirstOrDefault(),
                p.Sku,
                p.CategoryId,
                p.Category.Name,
                p.Category.Color,
                p.IsActive,
                p.StockTrack,
                p.Variants
                    .Select(v => new ProductListVariantResponse(v.StockQuantity, v.MinStockQuantity))
                    .ToList(),
                p.Prices
                    .Where(pp => pp.PriceList.IsDefault)
                    .Select(pp => (decimal?)pp.SalePrice)
                    .FirstOrDefault(),
                p.BaseCostPrice,
                p.CostComposition != null ? p.CostComposition.TotalValue : 0m,
                p.CreatedAt))
            .ToListAsync(ct);
    }

    /// <summary>
    /// Mirrors Product.GetStockStatus() as an EF-translatable predicate: EF Core cannot translate a
    /// call to that method into SQL. Keep both in sync (and the UI's getStockStatus).
    /// </summary>
    private static IQueryable<Product> WhereStockStatus(IQueryable<Product> query, StockStatus stockStatus) =>
        stockStatus switch
        {
            // Every variant sold out. Any() first: All() is true on no variants, which the domain
            // rule (Product.GetStockStatus) treats as in stock.
            StockStatus.OutOfStock => query.Where(p =>
                p.StockTrack && p.Variants.Any() && p.Variants.All(v => v.StockQuantity != null && v.StockQuantity <= 0)),
            // Some sold out, some not.
            StockStatus.PartialStock => query.Where(p =>
                p.StockTrack
                && p.Variants.Any(v => v.StockQuantity != null && v.StockQuantity <= 0)
                && p.Variants.Any(v => v.StockQuantity == null || v.StockQuantity > 0)),
            StockStatus.LowStock => query.Where(p =>
                p.StockTrack
                && !p.Variants.Any(v => v.StockQuantity != null && v.StockQuantity <= 0)
                && p.Variants.Any(v => v.StockQuantity != null && v.MinStockQuantity != null
                    && v.StockQuantity <= v.MinStockQuantity)),
            StockStatus.InStock => query.Where(p =>
                !p.StockTrack || !p.Variants.Any(v =>
                    v.StockQuantity != null && (v.StockQuantity <= 0
                        || (v.MinStockQuantity != null && v.StockQuantity <= v.MinStockQuantity)))),
            _ => query,
        };

    /// <summary>
    /// Stagnant products (Application <c>StagnantProducts</c>): active, stock-tracked, units on hand, created
    /// before <paramref name="sinceUtc"/> and not sold since. Same rule as the dashboard card.
    /// </summary>
    private IQueryable<Product> WhereStagnant(IQueryable<Product> query, DateTime sinceUtc)
    {
        var since = new DateTimeOffset(DateTime.SpecifyKind(sinceUtc, DateTimeKind.Utc));
        var saleItems = _context.SaleItems;
        var sales = _context.Sales;
        return query.Where(p =>
            p.IsActive
            && p.StockTrack
            && p.CreatedAt < since
            && p.Variants.Any(v => v.StockQuantity > 0)
            && !saleItems.Any(item => item.ProductId == p.Id
                && sales.Any(sale => sale.Id == item.SaleId && sale.SoldAt >= sinceUtc)));
    }

    public async Task<ProductsSummary> GetSummaryAsync(
        Guid? categoryId, Guid? supplierId, DateTime stagnantSince, CancellationToken ct = default)
    {
        var query = _context.Products.AsQueryable();

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (supplierId.HasValue)
            query = query.Where(p => p.SupplierId == supplierId.Value);

        // Every product has at least one variant, so a plain (inner) join on variants is enough — no
        // product is ever dropped by it. The default-list price is left-joined: a product without
        // one still counts, valued at zero. GroupBy(x => 1) gets all three aggregates, including a
        // distinct product count, in a single round trip instead of three.
        var defaultPrices = _context.ProductPrices.Where(pp => pp.PriceList.IsDefault);

        var totals = await (
                from p in query
                from v in p.Variants
                join dp in defaultPrices on p.Id equals dp.ProductId into prices
                from price in prices.DefaultIfEmpty()
                select new
                {
                    ProductId = p.Id,
                    // Only units actually on hand count, in value and in quantity: a product that does
                    // not track stock (its stored quantity means nothing) and a variant at zero or below
                    // add nothing, so a negative balance never lowers the totals.
                    QuantityOnHand = p.StockTrack && v.StockQuantity > 0 ? v.StockQuantity.Value : 0m,
                    SalePrice = price == null ? 0m : price.SalePrice,
                    BasePrice = p.BaseCostPrice,
                })
            .GroupBy(x => 1)
            .Select(g => new
            {
                StockValue = g.Sum(x => x.SalePrice * x.QuantityOnHand),
                StockCost = g.Sum(x => x.BasePrice * x.QuantityOnHand),
                TotalQuantity = g.Sum(x => x.QuantityOnHand),
                Result = g.Select(x => x.ProductId).Distinct().Count()
            })
            .FirstOrDefaultAsync(ct);

        // Same predicates as the list's stockStatus filter, so a count always matches the rows that
        // filter returns.
        var categoryCount = await query.Select(p => p.CategoryId).Distinct().CountAsync(ct);
        var inStockCount = await WhereStockStatus(query, StockStatus.InStock).CountAsync(ct);
        var lowStockCount = await WhereStockStatus(query, StockStatus.LowStock).CountAsync(ct);
        var outOfStockCount = await WhereStockStatus(query, StockStatus.OutOfStock).CountAsync(ct);
        var partialStockCount = await WhereStockStatus(query, StockStatus.PartialStock).CountAsync(ct);
        var stagnantCount = await WhereStagnant(query, stagnantSince).CountAsync(ct);

        return new ProductsSummary(
            totals?.StockValue ?? 0m,
            totals?.StockCost ?? 0m,
            totals?.TotalQuantity ?? 0m,
            totals?.Result ?? 0,
            categoryCount,
            inStockCount,
            lowStockCount,
            outOfStockCount,
            partialStockCount,
            stagnantCount);
    }

    public Task UpdateAsync(Product product, int? expectedVersion, CancellationToken ct = default)
    {
        // Every caller loads the product through GetByIdAsync first, so it's already
        // tracked and its mutations are already picked up by SaveChanges. Calling
        // Update() here would re-walk the whole graph and mark it all Modified,
        // including newly added child entities whose client-generated Guid key makes
        // EF mistake them for existing rows (producing a spurious 0-rows-affected
        // concurrency failure instead of an insert). Only attach explicitly if the
        // entity truly isn't tracked yet.
        if (_context.Entry(product).State == EntityState.Detached)
            _context.Products.Update(product);

        // Override the auto-captured OriginalValue (the value we just loaded, which is
        // always "current") with the version the caller last saw, so SaveChanges can
        // detect that the row changed in between, even though this same request only
        // ever sees the up-to-date row.
        if (expectedVersion.HasValue)
            _context.Entry(product).Property(p => p.Version).OriginalValue = expectedVersion.Value;

        return Task.CompletedTask;
    }

    public void Remove(Product product) => _context.Products.Remove(product);

    private const string LikeEscape = "\\";

    private static string ContainsPattern(string term) =>
        "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    public async Task<IReadOnlyList<PosProductRow>> GetPosPageAsync(
        PosProductsFilter filter, PosProductsCursor? after, int take, CancellationToken ct = default)
    {
        var products = _context.Products
            .Where(p => p.IsActive && p.Prices.Any(pp => pp.PriceList.IsDefault));

        if (filter.CategoryId.HasValue)
            products = products.Where(p => p.CategoryId == filter.CategoryId.Value);

        var rows = products.SelectMany(p => p.Variants, (p, v) => new { Product = p, Variant = v });

        // Mirrors PosProductDto.SoldOut.
        if (filter.InStockOnly)
            rows = rows.Where(r => !r.Product.StockTrack || r.Variant.StockQuantity > 0);

        // Contains-search, served by the trigram (GIN) indexes. What the user typed is matched literally:
        // '%', '_' and '\' are escaped.
        if (filter.Search is { } search)
        {
            var pattern = ContainsPattern(search.Normalized);
            var barcodePattern = ContainsPattern(search.Barcode);
            rows = rows.Where(r =>
                EF.Functions.Like(EF.Property<string>(r.Product, "NormalizedName"), pattern, LikeEscape) ||
                EF.Functions.Like(EF.Property<string>(r.Product, "NormalizedSku"), pattern, LikeEscape) ||
                EF.Functions.Like(EF.Property<string>(r.Variant, "NormalizedSku"), pattern, LikeEscape) ||
                EF.Functions.ILike(r.Variant.Barcode!, barcodePattern, LikeEscape));
        }

        // Keyset: same columns and direction as the ORDER BY below (067 FR-007).
        if (after is not null)
            rows = rows.Where(r => EF.Functions.GreaterThan(
                ValueTuple.Create(
                    EF.Property<string>(r.Product, "NormalizedName"), r.Product.Id, r.Variant.Size ?? "", r.Variant.Id),
                ValueTuple.Create(after.NormalizedName, after.ProductId, after.Size, after.VariantId)));

        // One statement: the page is ordered, cut and projected in the database. Cover and default-list price are
        // correlated subqueries; no entity is loaded or tracked. The fiscal precedence rule runs client-side, on
        // the columns read, through the domain's own ProductFiscalProfile.Resolve.
        return await rows
            .OrderBy(r => EF.Property<string>(r.Product, "NormalizedName"))
            .ThenBy(r => r.Product.Id)
            .ThenBy(r => r.Variant.Size ?? "")
            .ThenBy(r => r.Variant.Id)
            .Take(take)
            .Select(r => new PosProductRow(
                new PosProductsCursor(
                    EF.Property<string>(r.Product, "NormalizedName"), r.Product.Id, r.Variant.Size ?? "", r.Variant.Id),
                r.Product.Id,
                r.Variant.Id,
                r.Product.Name,
                r.Product.Category.Name,
                r.Product.Category.Color,
                r.Variant.Color,
                r.Variant.Barcode,
                r.Variant.Sku ?? r.Product.Sku,
                r.Product.Prices.Where(pp => pp.PriceList.IsDefault).Select(pp => (decimal?)pp.SalePrice).FirstOrDefault(),
                r.Product.Photos.Where(ph => ph.IsCover).Select(ph => ph.Url).FirstOrDefault(),
                r.Variant.Size,
                r.Product.StockTrack,
                r.Variant.StockQuantity,
                r.Product.Origin,
                r.Product.Type,
                r.Product.Ncm,
                ProductFiscalProfile.Resolve(
                    r.Product.OverrideTaxProfile,
                    new ProductFiscalProfile(r.Product.DefaultCfop, r.Product.IcmsCst, r.Product.PisCofinsCst,
                        r.Product.IsSelectiveTax ?? false),
                    r.Product.TaxProfileTemplate == null
                        ? new ProductFiscalProfile(null, null, null, false)
                        : new ProductFiscalProfile(r.Product.TaxProfileTemplate.DefaultCfop,
                            r.Product.TaxProfileTemplate.IcmsCst, r.Product.TaxProfileTemplate.PisCofinsCst,
                            r.Product.TaxProfileTemplate.IsSelectiveTax))))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetForCheckoutAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default)
    {
        if (variantIds.Count == 0)
            return [];

        // Tracked, not AsNoTracking: RegisterSaleCommandHandler debits stock on these same
        // instances right after enriching the sale lines, and needs EF to pick up that change.
        // Prices (with their list) are loaded so each line is charged on the checkout's price list.
        return await _context.Products
            .Include(p => p.Variants.Where(v => variantIds.Contains(v.Id)))
            .Include(p => p.TaxProfileTemplate)
            .Include(p => p.Prices).ThenInclude(pp => pp.PriceList)
            .Where(p => p.IsActive && p.Variants.Any(v => variantIds.Contains(v.Id)))
            .AsSplitQuery()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetForPurchaseAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default)
    {
        if (variantIds.Count == 0)
            return [];

        // Every variant, not only the requested ones: a variant's label may fall back to its product's name.
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Variants)
            .Where(p => p.Variants.Any(v => variantIds.Contains(v.Id)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PurchasableVariantRow>> SearchPurchasableVariantsAsync(
        PurchasableVariantsSearch? search, int take, CancellationToken ct = default)
    {
        var rows = _context.Products
            .Where(p => p.IsActive && p.Type == ItemType.Product)
            .SelectMany(p => p.Variants, (p, v) => new { Product = p, Variant = v });

        // Same literal contains-match as the POS search, served by the trigram indexes.
        if (search is not null)
        {
            var pattern = ContainsPattern(search.Normalized);
            var barcodePattern = ContainsPattern(search.Barcode);
            rows = rows.Where(r =>
                EF.Functions.Like(EF.Property<string>(r.Product, "NormalizedName"), pattern, LikeEscape) ||
                EF.Functions.Like(EF.Property<string>(r.Product, "NormalizedSku"), pattern, LikeEscape) ||
                EF.Functions.Like(EF.Property<string>(r.Variant, "NormalizedSku"), pattern, LikeEscape) ||
                EF.Functions.ILike(r.Variant.Barcode!, barcodePattern, LikeEscape));
        }

        return await rows
            .OrderBy(r => EF.Property<string>(r.Product, "NormalizedName"))
            .ThenBy(r => r.Product.Id)
            .ThenBy(r => r.Variant.Size ?? "")
            .ThenBy(r => r.Variant.Id)
            .Take(take)
            .Select(r => new PurchasableVariantRow(
                r.Product.Id,
                r.Variant.Id,
                r.Product.Name,
                r.Variant.Size,
                r.Variant.Color,
                r.Variant.OptionName,
                r.Variant.Sku ?? r.Product.Sku,
                r.Variant.Barcode,
                r.Product.StockTrack,
                r.Variant.StockQuantity,
                r.Product.BaseCostPrice))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetForStockAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return [];

        // Tracked and with every variant: the average cost needs the product's total stock (074 FR-010).
        return await _context.Products
            .Include(p => p.Variants)
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetForPricingAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default)
    {
        if (variantIds.Count == 0)
            return [];

        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Variants.Where(v => variantIds.Contains(v.Id)))
            .Include(p => p.Prices).ThenInclude(pp => pp.PriceList)
            .Where(p => p.IsActive && p.Variants.Any(v => variantIds.Contains(v.Id)))
            .AsSplitQuery()
            .ToListAsync(ct);
    }
}
