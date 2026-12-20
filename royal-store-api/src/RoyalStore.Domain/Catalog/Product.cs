using RoyalStore.Domain.Common;
using RoyalStore.Domain.Inventory;
using RoyalStore.Domain.Primitives;
using RoyalStore.Domain.Suppliers;

namespace RoyalStore.Domain.Catalog;

public sealed class Product : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public Guid? SupplierId { get; private set; }
    public Supplier? Supplier { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Sku { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public const int UnitOfMeasureMaxLength = 6;
    public const string DefaultUnitOfMeasure = "UN";

    public string UnitOfMeasure { get; private set; } = DefaultUnitOfMeasure;
    public ItemType Type { get; private set; }
    public bool StockTrack { get; private set; }
    public decimal BaseCostPrice { get; private set; }

    /// <summary>True once a purchase of this product has been received (074 FR-014): from then on
    /// <see cref="BaseCostPrice"/> is the weighted average cost, moved only by purchases, and a product
    /// save keeps it as it is.</summary>
    public bool CostFromPurchases { get; private set; }
    public string? Ncm { get; private set; }
    public string? Cest { get; private set; }
    public string Origin { get; private set; }
    public string? Nbs { get; private set; }
    public string? IssCode { get; private set; }
    public string? DefaultCfop { get; private set; }
    public string? IcmsCst { get; private set; }
    public string? PisCofinsCst { get; private set; }
    public bool? IsSelectiveTax { get; private set; }
    public Guid? TaxProfileTemplateId { get; private set; }
    /// <summary>Optional. Without one and without an override, the product has no fiscal classification.</summary>
    public TaxProfileTemplate? TaxProfileTemplate { get; private set; }
    public bool OverrideTaxProfile { get; private set; }
    public ProductMeasure Measure { get; private set; } = ProductMeasure.Empty;
    public int Version { get; private set; }

    public ICollection<ProductVariant> Variants { get; private set; } = [];
    public ICollection<ProductPhoto> Photos { get; private set; } = [];

    /// <summary>One sale price per price list (061) — the only place a sale price is stored. Every
    /// product has at least the price on the store's default list.</summary>
    public ICollection<ProductPrice> Prices { get; private set; } = [];

    /// <summary>The price on the store's default list. Requires <see cref="Prices"/> loaded with
    /// their <see cref="ProductPrice.PriceList"/>; null when it is not loaded or missing.</summary>
    public decimal? DefaultSalePrice =>
        Prices.FirstOrDefault(p => p.PriceList is { IsDefault: true })?.SalePrice;

    /// <summary>
    /// The product's cost composition (064): a list of free-text cost lines with an amount, created on
    /// its own and named by a product save. Reusable: many products may use the same list.
    /// Informative only: <see cref="BaseCostPrice"/> is never derived from it.
    /// </summary>
    public Guid? CostCompositionId { get; private set; }
    public CostCompositionList? CostComposition { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private Product() : base(Guid.NewGuid()) { }

    private Product(Guid id, Guid tenantId, Guid categoryId, string name, string sku, ItemType type,
        bool stockTrack, decimal baseCostPrice, string? description, string unitOfMeasure,
        string? ncm, string? cest, string origin, string? nbs, string? issCode,
        Guid? taxProfileTemplateId, bool overrideTaxProfile,
        string? defaultCfop, string? icmsCst, string? pisCofinsCst, bool? isSelectiveTax,
        ProductMeasure measure)
        : base(id)
    {
        TenantId = tenantId;
        CategoryId = categoryId;
        Name = name;
        Sku = sku;
        Type = type;
        IsActive = true;
        StockTrack = stockTrack;
        BaseCostPrice = baseCostPrice;
        Description = description;
        UnitOfMeasure = unitOfMeasure;
        Ncm = ncm;
        Cest = cest;
        Origin = origin;
        Nbs = nbs;
        IssCode = issCode;
        TaxProfileTemplateId = taxProfileTemplateId;
        OverrideTaxProfile = overrideTaxProfile;
        DefaultCfop = defaultCfop;
        IcmsCst = icmsCst;
        PisCofinsCst = pisCofinsCst;
        IsSelectiveTax = isSelectiveTax;
        Measure = measure;
    }

    /// <summary>The unit goes out on the NFC-e as is (<c>uCom</c>/<c>uTrib</c>): a code such as UN or KG, at most
    /// <see cref="UnitOfMeasureMaxLength"/> characters. Empty means UN.</summary>
    private static Result<string> NormalizeUnitOfMeasure(string? unitOfMeasure)
    {
        var unit = string.IsNullOrWhiteSpace(unitOfMeasure) ? DefaultUnitOfMeasure : unitOfMeasure.Trim().ToUpperInvariant();
        if (unit.Length > UnitOfMeasureMaxLength)
            return Error.Validation("product.unit_of_measure_too_long",
                $"The unit of measure must be a code of up to {UnitOfMeasureMaxLength} characters (e.g. UN, KG).");

        return unit;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Result<(Guid TenantId, Guid CategoryId, string Name, string Sku, decimal BaseCostPrice)>
        ValidateCommonFields(Guid tenantId, Guid categoryId, string name, string sku, decimal baseCostPrice)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("product.tenant_required", "Tenant identifier is required.");

        if (categoryId == Guid.Empty)
            return Error.Validation("product.category_required", "Category is required.");

        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("product.name_required", "Product name is required.");

        name = name.Trim();

        if (name.Length > 120)
            return Error.Validation("product.name_too_long", "Product name must not exceed 120 characters.");

        if (string.IsNullOrWhiteSpace(sku))
            return Error.Validation("product.sku_required", "SKU is required.");

        sku = sku.Trim();

        if (sku.Length > 50)
            return Error.Validation("product.sku_too_long", "SKU must not exceed 50 characters.");

        if (baseCostPrice < 0)
            return Error.Validation("product.base_cost_price_negative", "Base cost price must be zero or greater.");

        return (tenantId, categoryId, name, sku, baseCostPrice);
    }

    private static Result ValidateTaxOverride(
        TaxProfileTemplate? taxProfileTemplate, ItemType expectedTargetType, bool overrideTaxProfile,
        string? pisCofinsCst, bool? isSelectiveTax,
        string? defaultCfop = null, string? icmsCst = null, bool requireGoodsFields = false)
    {
        if (taxProfileTemplate is not null && taxProfileTemplate.TargetItemType != expectedTargetType)
            return Result.Failure(Error.Conflict("product.tax_profile_template_kind_mismatch",
                $"The tax profile template must target {expectedTargetType}."));

        if (!overrideTaxProfile)
            return Result.Success();

        if (requireGoodsFields)
        {
            if (string.IsNullOrWhiteSpace(defaultCfop))
                return Result.Failure(Error.Validation("product.default_cfop_required", "Default CFOP is required when overriding the tax profile."));

            if (string.IsNullOrWhiteSpace(icmsCst))
                return Result.Failure(Error.Validation("product.icms_cst_required", "ICMS CST is required when overriding the tax profile."));
        }

        if (string.IsNullOrWhiteSpace(pisCofinsCst))
            return Result.Failure(Error.Validation("product.pis_cofins_cst_required", "PIS/COFINS CST is required when overriding the tax profile."));

        if (!isSelectiveTax.HasValue)
            return Result.Failure(Error.Validation("product.is_selective_tax_required", "The selective-tax flag is required when overriding the tax profile."));

        return Result.Success();
    }

    /// <param name="prices">One price per price list; the store's default list is mandatory (061 FR-010).</param>
    /// <param name="tenantLists">Every price list of the store, active or not.</param>
    /// <param name="costComposition">Optional cost composition list to link to the new product (064 FR-013).</param>
    public static Result<Product> CreateProduct(
        Guid tenantId, Guid categoryId, string name, string sku, bool stockTrack,
        IReadOnlyList<ProductPriceInput> prices, IReadOnlyList<PriceList> tenantLists,
        decimal baseCostPrice, string? description, string unitOfMeasure,
        string? ncm, string? cest, string origin,
        decimal? netWeight, decimal? grossWeight, decimal? width, decimal? height, decimal? length,
        TaxProfileTemplate? taxProfileTemplate, bool overrideTaxProfile,
        string? defaultCfop, string? icmsCst, string? pisCofinsCst, bool? isSelectiveTax,
        Supplier? supplier = null,
        CostCompositionList? costComposition = null)
    {
        // The sale price lives only in the price lists, applied by ApplyPrices below.
        var common = ValidateCommonFields(tenantId, categoryId, name, sku, baseCostPrice);
        if (!common.IsSuccess)
            return common.Error;

        var unit = NormalizeUnitOfMeasure(unitOfMeasure);
        if (unit.IsFailure)
            return unit.Error;

        var measureResult = ProductMeasure.Create(netWeight, grossWeight, width, height, length);
        if (!measureResult.IsSuccess)
            return measureResult.Error;

        var overrideResult = ValidateTaxOverride(taxProfileTemplate, ItemType.Product, overrideTaxProfile,
            pisCofinsCst, isSelectiveTax, defaultCfop, icmsCst, requireGoodsFields: true);
        if (!overrideResult.IsSuccess)
            return overrideResult.Error;

        var (tid, cid, trimmedName, trimmedSku, bcp) = common.Value;

        var product = new Product(Guid.NewGuid(), tid, cid, trimmedName, trimmedSku, ItemType.Product,
            stockTrack, bcp, description, unit.Value, Normalize(ncm), Normalize(cest), origin,
            null, null, taxProfileTemplate?.Id, overrideTaxProfile,
            overrideTaxProfile ? Normalize(defaultCfop) : null,
            overrideTaxProfile ? Normalize(icmsCst) : null,
            overrideTaxProfile ? Normalize(pisCofinsCst) : null,
            overrideTaxProfile ? isSelectiveTax : null,
            measureResult.Value)
        {
            TaxProfileTemplate = taxProfileTemplate,
            SupplierId = supplier?.Id,
            Supplier = supplier
        };

        var pricesResult = product.ApplyPrices(prices, tenantLists);
        if (!pricesResult.IsSuccess)
            return pricesResult.Error;

        // Links the named list last, once everything else about the new product is valid (064 FR-013).
        var compositionResult = product.UseCostComposition(costComposition);
        if (!compositionResult.IsSuccess)
            return compositionResult.Error;

        return product;
    }

    /// <param name="prices">One price per price list; the store's default list is mandatory.</param>
    /// <param name="tenantLists">Every price list of the store, active or not.</param>
    public static Result<Product> CreateService(
        Guid tenantId, Guid categoryId, string name, string sku,
        IReadOnlyList<ProductPriceInput> prices, IReadOnlyList<PriceList> tenantLists,
        decimal baseCostPrice, string? description, string unitOfMeasure,
        string nbs, string issCode,
        TaxProfileTemplate? taxProfileTemplate, bool overrideTaxProfile,
        string? pisCofinsCst, bool? isSelectiveTax, string origin,
        Supplier? supplier = null)
    {
        var common = ValidateCommonFields(tenantId, categoryId, name, sku, baseCostPrice);
        if (!common.IsSuccess)
            return common.Error;

        var unit = NormalizeUnitOfMeasure(unitOfMeasure);
        if (unit.IsFailure)
            return unit.Error;

        if (string.IsNullOrWhiteSpace(nbs))
            return Error.Validation("product.nbs_required", "NBS is required.");

        if (string.IsNullOrWhiteSpace(issCode))
            return Error.Validation("product.iss_code_required", "ISS code is required.");

        var overrideResult = ValidateTaxOverride(taxProfileTemplate, ItemType.Service, overrideTaxProfile,
            pisCofinsCst, isSelectiveTax);
        if (!overrideResult.IsSuccess)
            return overrideResult.Error;

        var (tid, cid, trimmedName, trimmedSku, bcp) = common.Value;

        var service = new Product(Guid.NewGuid(), tid, cid, trimmedName, trimmedSku, ItemType.Service,
            stockTrack: false, bcp, description, unit.Value, ncm: null, cest: null, origin: origin,
            Normalize(nbs), Normalize(issCode), taxProfileTemplate?.Id, overrideTaxProfile,
            defaultCfop: null, icmsCst: null,
            overrideTaxProfile ? Normalize(pisCofinsCst) : null,
            overrideTaxProfile ? isSelectiveTax : null,
            ProductMeasure.Empty)
        {
            TaxProfileTemplate = taxProfileTemplate,
            SupplierId = supplier?.Id,
            Supplier = supplier
        };

        var pricesResult = service.ApplyPrices(prices, tenantLists);
        if (!pricesResult.IsSuccess)
            return pricesResult.Error;

        return service;
    }

    public Result<ProductPriceChanges> UpdateProductFields(
        Guid categoryId, string name, string sku, bool stockTrack,
        IReadOnlyList<ProductPriceInput> prices, IReadOnlyList<PriceList> tenantLists,
        decimal baseCostPrice, string? description, string unitOfMeasure,
        string? ncm, string? cest, string origin,
        decimal? netWeight, decimal? grossWeight, decimal? width, decimal? height, decimal? length,
        TaxProfileTemplate? taxProfileTemplate, bool overrideTaxProfile,
        string? defaultCfop, string? icmsCst, string? pisCofinsCst, bool? isSelectiveTax,
        Supplier? supplier = null)
    {
        if (Type != ItemType.Product)
            return Error.Validation("product.wrong_kind", "This catalog line is not a physical product.");

        if (!IsActive)
            return Error.Validation("product.inactive", "Inactive products cannot be updated.");

        var common = ValidateCommonFields(TenantId, categoryId, name, sku, baseCostPrice);
        if (!common.IsSuccess)
            return common.Error;

        var unit = NormalizeUnitOfMeasure(unitOfMeasure);
        if (unit.IsFailure)
            return unit.Error;

        var measureResult = ProductMeasure.Create(netWeight, grossWeight, width, height, length);
        if (!measureResult.IsSuccess)
            return measureResult.Error;

        var overrideResult = ValidateTaxOverride(taxProfileTemplate, ItemType.Product, overrideTaxProfile,
            pisCofinsCst, isSelectiveTax, defaultCfop, icmsCst, requireGoodsFields: true);
        if (!overrideResult.IsSuccess)
            return overrideResult.Error;

        // Last check before anything is assigned: the prices are validated as a whole and only then
        // applied, so a rejected price leaves the product untouched (061 FR-013).
        var pricesResult = ApplyPrices(prices, tenantLists);
        if (!pricesResult.IsSuccess)
            return pricesResult.Error;

        var (_, cid, trimmedName, trimmedSku, bcp) = common.Value;

        CategoryId = cid;
        Name = trimmedName;
        Sku = trimmedSku;
        StockTrack = stockTrack;
        // Once purchases set the cost, a product save never overwrites it (074 FR-014).
        if (!CostFromPurchases)
            BaseCostPrice = bcp;
        Description = description;
        UnitOfMeasure = unit.Value;
        Ncm = Normalize(ncm);
        Cest = Normalize(cest);
        Origin = origin;
        Measure = measureResult.Value;
        TaxProfileTemplateId = taxProfileTemplate?.Id;
        TaxProfileTemplate = taxProfileTemplate;
        OverrideTaxProfile = overrideTaxProfile;
        DefaultCfop = overrideTaxProfile ? Normalize(defaultCfop) : null;
        IcmsCst = overrideTaxProfile ? Normalize(icmsCst) : null;
        PisCofinsCst = overrideTaxProfile ? Normalize(pisCofinsCst) : null;
        IsSelectiveTax = overrideTaxProfile ? isSelectiveTax : null;
        SupplierId = supplier?.Id;
        Supplier = supplier;
        Version++;

        return pricesResult.Value;
    }

    public Result<ProductPriceChanges> UpdateServiceFields(
        Guid categoryId, string name, string sku,
        IReadOnlyList<ProductPriceInput> prices, IReadOnlyList<PriceList> tenantLists,
        decimal baseCostPrice, string? description, string unitOfMeasure,
        string nbs, string issCode,
        TaxProfileTemplate? taxProfileTemplate, bool overrideTaxProfile,
        string? pisCofinsCst, bool? isSelectiveTax,
        Supplier? supplier = null)
    {
        if (Type != ItemType.Service)
            return Error.Validation("product.wrong_kind", "This catalog line is not a service.");

        if (!IsActive)
            return Error.Validation("product.inactive", "Inactive services cannot be updated.");

        var common = ValidateCommonFields(TenantId, categoryId, name, sku, baseCostPrice);
        if (!common.IsSuccess)
            return common.Error;

        var unit = NormalizeUnitOfMeasure(unitOfMeasure);
        if (unit.IsFailure)
            return unit.Error;

        if (string.IsNullOrWhiteSpace(nbs))
            return Error.Validation("product.nbs_required", "NBS is required.");

        if (string.IsNullOrWhiteSpace(issCode))
            return Error.Validation("product.iss_code_required", "ISS code is required.");

        var overrideResult = ValidateTaxOverride(taxProfileTemplate, ItemType.Service, overrideTaxProfile,
            pisCofinsCst, isSelectiveTax);
        if (!overrideResult.IsSuccess)
            return overrideResult.Error;

        // Last check before anything is assigned, as for a product (061 FR-013).
        var pricesResult = ApplyPrices(prices, tenantLists);
        if (!pricesResult.IsSuccess)
            return pricesResult.Error;

        var (_, cid, trimmedName, trimmedSku, bcp) = common.Value;

        CategoryId = cid;
        Name = trimmedName;
        Sku = trimmedSku;
        BaseCostPrice = bcp;
        Description = description;
        UnitOfMeasure = unit.Value;
        Nbs = Normalize(nbs);
        IssCode = Normalize(issCode);
        TaxProfileTemplateId = taxProfileTemplate?.Id;
        TaxProfileTemplate = taxProfileTemplate;
        OverrideTaxProfile = overrideTaxProfile;
        PisCofinsCst = overrideTaxProfile ? Normalize(pisCofinsCst) : null;
        IsSelectiveTax = overrideTaxProfile ? isSelectiveTax : null;
        SupplierId = supplier?.Id;
        Supplier = supplier;
        Version++;

        return pricesResult.Value;
    }

    public Result<ProductPriceChanges> UpdateProductWithVariants(
        Guid categoryId, string name, string sku, bool stockTrack,
        IReadOnlyList<ProductPriceInput> prices, IReadOnlyList<PriceList> tenantLists,
        decimal baseCostPrice, string? description, string unitOfMeasure,
        string? ncm, string? cest, string origin,
        decimal? netWeight, decimal? grossWeight, decimal? width, decimal? height, decimal? length,
        TaxProfileTemplate? taxProfileTemplate, bool overrideTaxProfile,
        string? defaultCfop, string? icmsCst, string? pisCofinsCst, bool? isSelectiveTax,
        IReadOnlyList<NewVariantRequest> variantsToAdd,
        IReadOnlyList<VariantUpdateRequest> variantsToUpdate,
        CostCompositionList? costComposition,
        Supplier? supplier = null)
    {
        // Checked before anything is assigned, so a refused list leaves the product and every list
        // untouched (064 FR-017, FR-018).
        var compositionCheck = CheckCostComposition(costComposition);
        if (compositionCheck.IsFailure)
            return compositionCheck.Error;

        var fieldsResult = UpdateProductFields(categoryId, name, sku, stockTrack, prices, tenantLists, baseCostPrice,
            description, unitOfMeasure, ncm, cest, origin, netWeight, grossWeight, width, height, length,
            taxProfileTemplate, overrideTaxProfile, defaultCfop, icmsCst, pisCofinsCst, isSelectiveTax,
            supplier);
        if (!fieldsResult.IsSuccess)
            return fieldsResult.Error;

        var variantsResult = ApplyVariantChanges(variantsToAdd, variantsToUpdate);
        if (!variantsResult.IsSuccess)
            return variantsResult.Error;

        // Last: by now every other part of the update is valid, so the link cannot be left half-done.
        var compositionResult = UseCostComposition(costComposition);
        if (compositionResult.IsFailure)
            return compositionResult.Error;

        return fieldsResult.Value;
    }

    public Result<ProductPriceChanges> UpdateServiceWithVariants(
        Guid categoryId, string name, string sku,
        IReadOnlyList<ProductPriceInput> prices, IReadOnlyList<PriceList> tenantLists,
        decimal baseCostPrice, string? description, string unitOfMeasure,
        string nbs, string issCode,
        TaxProfileTemplate? taxProfileTemplate, bool overrideTaxProfile,
        string? pisCofinsCst, bool? isSelectiveTax,
        IReadOnlyList<NewVariantRequest> variantsToAdd,
        IReadOnlyList<VariantUpdateRequest> variantsToUpdate,
        Supplier? supplier = null)
    {
        var fieldsResult = UpdateServiceFields(categoryId, name, sku, prices, tenantLists, baseCostPrice,
            description, unitOfMeasure, nbs, issCode,
            taxProfileTemplate, overrideTaxProfile, pisCofinsCst, isSelectiveTax,
            supplier);
        if (!fieldsResult.IsSuccess)
            return fieldsResult.Error;

        var variantsResult = ApplyVariantChanges(variantsToAdd, variantsToUpdate);
        if (!variantsResult.IsSuccess)
            return variantsResult.Error;

        return fieldsResult.Value;
    }

    private Result ApplyVariantChanges(
        IReadOnlyList<NewVariantRequest> variantsToAdd,
        IReadOnlyList<VariantUpdateRequest> variantsToUpdate)
    {
        foreach (var update in variantsToUpdate)
        {
            if (Variants.All(v => v.Id != update.VariantId))
                return Result.Failure(Error.NotFound("variant.not_found", $"Variant '{update.VariantId}' not found for this product."));
        }

        foreach (var update in variantsToUpdate)
        {
            var updateResult = UpdateVariant(update.VariantId, update.Size, update.Color, update.OptionName,
                update.Sku, update.Barcode, update.StockQuantity, update.MinStockQuantity);
            if (!updateResult.IsSuccess)
                return Result.Failure(AttributeError(updateResult.Error, $"Variant '{update.VariantId}'"));
        }

        foreach (var add in variantsToAdd)
        {
            var addResult = AddVariant(TenantId, add.Size, add.Color, add.OptionName,
                add.Sku, add.Barcode, add.StockQuantity, add.MinStockQuantity);
            if (!addResult.IsSuccess)
                return Result.Failure(AttributeError(addResult.Error, $"New variant"));
        }

        return Result.Success();
    }

    internal static Error AttributeError(Error error, string context)
    {
        var message = $"{context}: {error.Message}";
        return error.Type switch
        {
            ErrorType.Validation => Error.Validation(error.Code, message),
            ErrorType.NotFound => Error.NotFound(error.Code, message),
            ErrorType.Conflict => Error.Conflict(error.Code, message),
            ErrorType.Unauthorized => Error.Unauthorized(error.Code, message),
            ErrorType.RateLimit => Error.RateLimit(error.Code, message),
            ErrorType.Forbidden => Error.Forbidden(error.Code, message),
            _ => Error.Unexpected(error.Code, message)
        };
    }

    /// <summary>
    /// Replaces this product's prices with the submitted set (061 FR-012): submitted lists are
    /// created or updated; prices on active lists that were left out are removed; prices on
    /// inactive lists that were left out are kept. Nothing is changed unless every price is valid.
    /// </summary>
    public Result<ProductPriceChanges> SetPrices(
        IReadOnlyList<ProductPriceInput> prices, IReadOnlyList<PriceList> tenantLists)
    {
        var result = ApplyPrices(prices, tenantLists);
        if (result.IsSuccess)
            Version++;

        return result;
    }

    /// <summary>
    /// The non-mutating half of <see cref="UseCostComposition"/>: whether <paramref name="list"/> may
    /// become this product's cost composition (064 FR-017). <c>null</c> is always fine — it means
    /// "leave the composition as it is" (FR-015). A list already used by other products is fine too:
    /// lists are reusable.
    /// </summary>
    private Result CheckCostComposition(CostCompositionList? list)
    {
        // A list of another store is simply not a list this product can see (FR-017).
        if (list is not null && list.TenantId != TenantId)
            return Result.Failure(Error.NotFound("costcomposition.not_found", "Cost composition was not found."));

        return Result.Success();
    }

    /// <summary>
    /// Makes <paramref name="list"/> this product's cost composition (064 FR-013, FR-014, FR-016).
    /// The list this product had before stays stored and untouched for the other products using it.
    /// <para>
    /// Adds no <see cref="Version"/> bump of its own: every product update already bumps it, so an
    /// update that only switches the list is a real product change for the existing stale-save
    /// protection (FR-019).
    /// </para>
    /// </summary>
    private Result UseCostComposition(CostCompositionList? list)
    {
        var check = CheckCostComposition(list);
        if (check.IsFailure)
            return check;

        if (list is null || CostCompositionId == list.Id)
            return Result.Success();

        CostCompositionId = list.Id;
        CostComposition = list;

        return Result.Success();
    }

    /// <summary>
    /// Removes the price on one list. This is the only way to drop a price on an inactive list,
    /// which <see cref="SetPrices"/> deliberately leaves alone. The default-list price cannot go:
    /// it is the price the product sells at.
    /// </summary>
    public Result<ProductPrice> RemovePrice(Guid priceListId)
    {
        var price = Prices.FirstOrDefault(p => p.PriceListId == priceListId);
        if (price is null)
            return Error.NotFound("product.price_not_found", "This product has no price on that list.");

        if (price.PriceList is null)
            return Error.Unexpected("product.price_list_not_loaded",
                $"The price lists of product '{Name}' were not loaded.");

        if (price.PriceList.IsDefault)
            return Error.Validation("product.default_price_required",
                "The price on the default list is required and cannot be removed.");

        Prices.Remove(price);
        Version++;
        return price;
    }

    /// <summary>
    /// The price this product sells for on <paramref name="list"/>: the price saved on that list; else,
    /// for a list with a percentage rule, what the rules yield from the nearest list along its chain of
    /// bases the product is priced on; else the default-list price. Null only when the product has no
    /// price to fall back on at all.
    /// Requires <see cref="Prices"/> loaded with their <see cref="ProductPrice.PriceList"/>.
    /// </summary>
    /// <param name="storeLists">The store's lists, to follow a base the product has no price on.
    /// Without them the chain stops at such a base.</param>
    public decimal? SalePriceOn(PriceList list, IReadOnlyCollection<PriceList>? storeLists = null) =>
        RulePriceOn(list, storeLists, steps: 0) ?? DefaultSalePrice;

    /// <summary>The saved price, else the rule applied to the base's own price; null when the chain
    /// ends on a list the product has no price on.</summary>
    private decimal? RulePriceOn(PriceList list, IReadOnlyCollection<PriceList>? storeLists, int steps)
    {
        var stored = Prices.FirstOrDefault(p => p.PriceListId == list.Id);
        if (stored is not null)
            return stored.SalePrice;

        // Rules never form a circle (PriceList.SetRule); the bound only guards against bad data.
        if (list.BasePriceListId is not { } baseId || steps > MaxRuleChain)
            return null;

        var baseList = storeLists?.FirstOrDefault(l => l.Id == baseId)
            ?? Prices.FirstOrDefault(p => p.PriceListId == baseId)?.PriceList;

        return baseList is not null && RulePriceOn(baseList, storeLists, steps + 1) is { } basePrice
            ? list.SuggestPrice(basePrice)
            : null;
    }

    /// <summary>How many rules <see cref="SalePriceOn"/> follows at most.</summary>
    private const int MaxRuleChain = 32;

    /// <summary>
    /// Tells what the rule of a price's list suggests for this product today, and whether the stored
    /// price is that amount (062 FR-020). Reads only — a stored price is never changed by a rule.
    /// <para>
    /// <see cref="PriceRuleStatus.Differs"/> means "not what the rule gives now": the price was
    /// typed over, or the percentage or the base-list price changed since it was saved. Nothing is
    /// stored to tell those apart.
    /// </para>
    /// </summary>
    public PriceRuleEvaluation EvaluatePriceRule(ProductPrice price)
    {
        var list = price.PriceList;
        if (list is null || !list.HasRule)
            return PriceRuleEvaluation.None;

        // Nothing to calculate from: this product is not priced on the base list.
        var basePrice = Prices.FirstOrDefault(p => p.PriceListId == list.BasePriceListId);
        if (basePrice is null)
            return PriceRuleEvaluation.None;

        var suggested = list.SuggestPrice(basePrice.SalePrice);
        if (suggested is null)
            return PriceRuleEvaluation.None;

        return new PriceRuleEvaluation(
            suggested,
            price.SalePrice == suggested.Value ? PriceRuleStatus.Matches : PriceRuleStatus.Differs);
    }

    private Result<ProductPriceChanges> ApplyPrices(
        IReadOnlyList<ProductPriceInput> prices, IReadOnlyList<PriceList> tenantLists)
    {
        // Lists of another store are simply not this product's lists (FR-023).
        var lists = tenantLists.Where(l => l.TenantId == TenantId).ToDictionary(l => l.Id);

        var defaultList = lists.Values.FirstOrDefault(l => l.IsDefault);
        if (defaultList is null)
            return Error.Conflict("pricelist.default_missing",
                "This store has no default price list. Create or choose one before saving products.");

        if (prices.GroupBy(p => p.PriceListId).Any(g => g.Count() > 1))
            return Error.Validation("product.price_duplicate_list",
                "A product can have only one price per price list.");

        foreach (var input in prices)
        {
            if (!lists.TryGetValue(input.PriceListId, out var list))
                return Error.Validation("product.price_list_invalid",
                    $"Price list '{input.PriceListId}' was not found.");

            var validation = ProductPrice.Validate(input.SalePrice, input.MinPrice);
            if (!validation.IsSuccess)
                return Error.Validation(validation.Error.Code, $"Price list '{list.Name}': {validation.Error.Message}");

            // A price on an inactive list is frozen: it may be resubmitted unchanged, but not
            // created or given a new value until the list is reactivated.
            var stored = Prices.FirstOrDefault(p => p.PriceListId == list.Id);
            if (!list.IsActive && (stored is null || !stored.HasValues(input.SalePrice, input.MinPrice)))
                return Error.Validation("product.price_list_inactive",
                    $"Price list '{list.Name}' is inactive; its price cannot be set or changed.");
        }

        var defaultInput = prices.FirstOrDefault(p => p.PriceListId == defaultList.Id);
        if (defaultInput is null)
            return Error.Validation("product.default_price_required",
                $"A price on the default list '{defaultList.Name}' is required.");

        // Everything is valid — only now does the aggregate change (FR-013).
        var added = new List<ProductPrice>();
        var removed = new List<ProductPrice>();

        foreach (var input in prices)
        {
            var stored = Prices.FirstOrDefault(p => p.PriceListId == input.PriceListId);
            if (stored is not null)
            {
                stored.Change(input.SalePrice, input.MinPrice);
                continue;
            }

            var price = new ProductPrice(TenantId, Id, input.PriceListId, input.SalePrice, input.MinPrice);
            Prices.Add(price);
            added.Add(price);
        }

        var submitted = prices.Select(p => p.PriceListId).ToHashSet();
        foreach (var stored in Prices.ToList())
        {
            if (submitted.Contains(stored.PriceListId))
                continue;

            // Left out and on an active list: removed. Left out and on an inactive list: kept.
            if (lists.TryGetValue(stored.PriceListId, out var list) && list.IsActive)
            {
                Prices.Remove(stored);
                removed.Add(stored);
            }
        }

        return new ProductPriceChanges(added, removed);
    }

    public Result Disable()
    {
        if (!IsActive)
            return Result.Failure(Error.Conflict("product.already_disabled", "Product is already inactive."));

        IsActive = false;
        Version++;
        return Result.Success();
    }


    public Result Enable()
    {
        if (IsActive)
            return Result.Failure(Error.Conflict("product.already_enabled", "Product is already enabled."));

        IsActive = true;
        Version++;
        return Result.Success();
    }

    public Result<ProductVariant> AddVariant(Guid tenantId, string? size, string? color, string? optionName,
        string? sku, string? barcode, decimal? stockQuantity, decimal? minStockQuantity)
    {
        size = string.IsNullOrWhiteSpace(size) ? null : size.Trim();
        color = string.IsNullOrWhiteSpace(color) ? null : color.Trim();
        optionName = string.IsNullOrWhiteSpace(optionName) ? null : optionName.Trim();

        if (Type == ItemType.Service)
        {
            size = null;
            color = null;

            if (optionName is null)
                return Error.Validation("variant.option_name_required", "Option name is required for a service variant.");
        }
        else if (size is null && color is null)
        {
            return Error.Validation("variant.size_or_color_required", "Each variant must have at least one of Size or Color.");
        }

        // A variant has no price of its own — it is priced by the product's price lists.
        var validation = ProductVariant.Validate(StockTrack, sku, barcode, stockQuantity, minStockQuantity);
        if (!validation.IsSuccess)
            return validation.Error;

        if (HasDuplicateVariant(Guid.Empty, size, color, optionName))
            return Error.Conflict("variant.duplicate", Type == ItemType.Service
                ? "A variant with the same option name already exists for this service."
                : "A variant with the same size and color already exists for this product.");

        var variant = new ProductVariant(Id, tenantId, size, color, optionName, sku, barcode,
            stockQuantity, minStockQuantity);
        Variants.Add(variant);
        Version++;
        return variant;
    }

    public Result RemoveVariant(Guid variantId)
    {
        var variant = Variants.FirstOrDefault(v => v.Id == variantId);
        if (variant is null)
            return Result.Failure(Error.NotFound("variant.not_found", "Variant not found for this product."));

        if (Variants.Count == 1)
            return Result.Failure(Error.Validation("product.zero_variants", "A product must have at least one variant."));

        Variants.Remove(variant);
        Version++;
        return Result.Success();
    }

    public Result UpdateVariant(Guid variantId, string? size, string? color, string? optionName,
        string? sku, string? barcode, decimal? stockQuantity, decimal? minStockQuantity)
    {
        var variant = Variants.FirstOrDefault(v => v.Id == variantId);
        if (variant is null)
            return Result.Failure(Error.NotFound("variant.not_found", "Variant not found for this product."));

        size = string.IsNullOrWhiteSpace(size) ? null : size.Trim();
        color = string.IsNullOrWhiteSpace(color) ? null : color.Trim();
        optionName = string.IsNullOrWhiteSpace(optionName) ? null : optionName.Trim();

        if (Type == ItemType.Service)
        {
            size = null;
            color = null;

            if (optionName is null)
                return Result.Failure(Error.Validation("variant.option_name_required", "Option name is required for a service variant."));
        }
        else if (size is null && color is null)
        {
            return Result.Failure(Error.Validation("variant.size_or_color_required", "Each variant must have at least one of Size or Color."));
        }

        if (HasDuplicateVariant(variantId, size, color, optionName))
            return Result.Failure(Error.Conflict("variant.duplicate", Type == ItemType.Service
                ? "A variant with the same option name already exists for this service."
                : "A variant with the same size and color already exists for this product."));

        var updateResult = variant.Update(size, color, optionName, sku, barcode,
            stockQuantity, minStockQuantity, StockTrack);
        if (updateResult.IsSuccess)
            Version++;

        return updateResult;
    }

    /// <summary>Debits a sold quantity from one of this product's variants (RegisterSale). Mutations
    /// to a variant's stock go through the owning aggregate so the Version bump that guards against
    /// concurrent oversell is never forgotten at a call site.</summary>
    public Result DecreaseVariantStock(Guid variantId, decimal quantity)
    {
        var variant = Variants.FirstOrDefault(v => v.Id == variantId);
        if (variant is null)
            return Result.Failure(Error.NotFound("variant.not_found", "Variant not found for this product."));

        if (!StockTrack)
            return Result.Success();

        var result = variant.DecreaseStock(quantity, StockTrack);
        if (result.IsSuccess)
            Version++;

        return result;
    }

    // ---------------------------------------------------------------- stock movements and average cost (074)

    /// <summary>Decimals the weighted average cost is kept with (074 FR-012).</summary>
    public const int AverageCostDecimals = 4;

    /// <summary>Stock across every variant; zero when the product does not track stock. Requires
    /// <see cref="Variants"/> loaded.</summary>
    public decimal TotalStock => StockTrack ? Variants.Sum(v => v.StockQuantity ?? 0m) : 0m;

    /// <summary>
    /// Receives purchased units into a variant and folds their landed cost into the product's weighted
    /// average cost (074 FR-010). A product that does not track stock takes the landed cost as is and
    /// keeps its quantities untouched.
    /// </summary>
    public Result<StockMovement> ReceiveStock(Guid variantId, decimal quantity, decimal unitCost,
        Guid purchaseId, DateTimeOffset occurredAt)
    {
        var check = ValidateStockChange(variantId, quantity, unitCost);
        if (check.IsFailure)
            return check.Error;

        var variant = check.Value;
        var stockBefore = TotalStock;
        var costBefore = BaseCostPrice;

        BaseCostPrice = !StockTrack || stockBefore <= 0m
            ? RoundCost(unitCost)
            : RoundCost((stockBefore * costBefore + quantity * unitCost) / (stockBefore + quantity));

        if (StockTrack)
            variant.AddToStock(quantity);

        CostFromPurchases = true;
        Version++;
        return StockMovement.Create(TenantId, Id, variant.Id, StockMovementType.PurchaseEntry, quantity, unitCost,
            StockTrack ? variant.StockQuantity : null, costBefore, BaseCostPrice, purchaseId, null, occurredAt);
    }

    /// <summary>
    /// Takes the units of a cancelled purchase back out of a variant and out of the average (074 FR-011).
    /// <paramref name="costBeforeEntry"/> is the average the product had right before that purchase was
    /// received (the entry movement's <see cref="StockMovement.AverageCostBefore"/>); the cost returns to it
    /// when no units would be left, or when the reverse formula would turn negative.
    /// </summary>
    public Result<StockMovement> ReverseStock(Guid variantId, decimal quantity, decimal unitCost,
        decimal costBeforeEntry, Guid purchaseId, DateTimeOffset occurredAt)
    {
        var check = ValidateStockChange(variantId, quantity, unitCost);
        if (check.IsFailure)
            return check.Error;

        var variant = check.Value;
        if (StockTrack && (variant.StockQuantity ?? 0m) < quantity)
            return Error.Conflict("product.insufficient_stock_to_reverse",
                $"Variant '{variant.Id}' holds {variant.StockQuantity ?? 0m} units; {quantity} are needed to cancel the purchase.");

        var stockBefore = TotalStock;
        var costBefore = BaseCostPrice;
        var remaining = stockBefore - quantity;

        var reversed = StockTrack && remaining > 0m
            ? (stockBefore * costBefore - quantity * unitCost) / remaining
            : -1m;

        BaseCostPrice = reversed >= 0m ? RoundCost(reversed) : RoundCost(costBeforeEntry);

        if (StockTrack)
            variant.AddToStock(-quantity);

        Version++;
        return StockMovement.Create(TenantId, Id, variant.Id, StockMovementType.PurchaseCancellation, -quantity,
            unitCost, StockTrack ? variant.StockQuantity : null, costBefore, BaseCostPrice, purchaseId, null, occurredAt);
    }

    /// <summary>
    /// Sets a variant to its counted quantity with a reason (074 FR-019). The cost does not change.
    /// Returns null when the quantity is already the one on hand: nothing to record.
    /// </summary>
    public Result<StockMovement?> AdjustVariantStock(Guid variantId, decimal countedQuantity, string? reason,
        DateTimeOffset occurredAt)
    {
        if (!StockTrack)
            return Error.Conflict("product.stock_not_tracked", "This product does not track stock.");

        var variant = Variants.FirstOrDefault(v => v.Id == variantId);
        if (variant is null)
            return Error.NotFound("variant.not_found", "Variant not found for this product.");

        if (countedQuantity < 0m)
            return Error.Validation("variant.stock_negative", "Stock quantity must be zero or greater.");

        reason = Normalize(reason);
        if (reason is null)
            return Error.Validation("stock.adjustment_reason_required", "A reason is required to correct stock.");

        if (reason.Length > StockMovement.ReasonMaxLength)
            return Error.Validation("stock.adjustment_reason_too_long",
                $"The reason must not exceed {StockMovement.ReasonMaxLength} characters.");

        var difference = countedQuantity - (variant.StockQuantity ?? 0m);
        if (difference == 0m)
            return (StockMovement?)null;

        variant.SetStock(countedQuantity);
        Version++;
        return StockMovement.Create(TenantId, Id, variant.Id, StockMovementType.Adjustment, difference,
            BaseCostPrice, countedQuantity, BaseCostPrice, BaseCostPrice, null, reason, occurredAt);
    }

    /// <summary>
    /// Debits a sold quantity (as <see cref="DecreaseVariantStock"/>) and returns its sale exit (074 FR-015),
    /// at the cost written on the sale line. Null when nothing was debited: the product does not track
    /// stock, or the variant keeps no quantity.
    /// </summary>
    public Result<StockMovement?> RecordSaleExit(Guid variantId, decimal quantity, decimal unitCost,
        Guid saleId, DateTimeOffset occurredAt)
    {
        var variant = Variants.FirstOrDefault(v => v.Id == variantId);
        var debits = StockTrack && variant?.StockQuantity is not null;

        var result = DecreaseVariantStock(variantId, quantity);
        if (result.IsFailure)
            return result.Error;

        if (!debits)
            return (StockMovement?)null;

        return StockMovement.Create(TenantId, Id, variant!.Id, StockMovementType.SaleExit, -quantity, unitCost,
            variant.StockQuantity, BaseCostPrice, BaseCostPrice, saleId, null, occurredAt);
    }

    /// <summary>What each variant held before a product save, to tell afterwards what the save changed.</summary>
    public IReadOnlyDictionary<Guid, decimal?> StockSnapshot() =>
        Variants.ToDictionary(v => v.Id, v => StockTrack ? v.StockQuantity : null);

    /// <summary>
    /// The movements a product save made to its stock (074 FR-015), against the <see cref="StockSnapshot"/>
    /// taken before it: an opening balance for a variant that starts being tracked with stock (new, or the
    /// product just turned stock control on), a correction for a tracked quantity typed differently.
    /// Corrections from the product form carry <see cref="StockMovement.ProductFormReason"/>.
    /// </summary>
    public IReadOnlyList<StockMovement> StockChangesSince(IReadOnlyDictionary<Guid, decimal?> before,
        bool stockTrackBefore, DateTimeOffset occurredAt)
    {
        if (!StockTrack)
            return [];

        var movements = new List<StockMovement>();
        foreach (var variant in Variants)
        {
            if (!stockTrackBefore || !before.TryGetValue(variant.Id, out var previous))
            {
                if (OpenStockBalance(variant.Id, occurredAt) is { } opening)
                    movements.Add(opening);
                continue;
            }

            var difference = (variant.StockQuantity ?? 0m) - (previous ?? 0m);
            if (difference != 0m)
                movements.Add(StockMovement.Create(TenantId, Id, variant.Id, StockMovementType.Adjustment,
                    difference, BaseCostPrice, variant.StockQuantity ?? 0m, BaseCostPrice, BaseCostPrice, null,
                    StockMovement.ProductFormReason, occurredAt));
        }

        return movements;
    }

    /// <summary>The first movement of a variant created with stock, at the product's cost (074 FR-020).
    /// Null when the product does not track stock or the variant has none.</summary>
    public StockMovement? OpenStockBalance(Guid variantId, DateTimeOffset occurredAt)
    {
        var variant = Variants.FirstOrDefault(v => v.Id == variantId);
        if (!StockTrack || variant?.StockQuantity is not > 0m)
            return null;

        return StockMovement.Create(TenantId, Id, variant.Id, StockMovementType.OpeningBalance,
            variant.StockQuantity.Value, BaseCostPrice, variant.StockQuantity, BaseCostPrice, BaseCostPrice,
            null, null, occurredAt);
    }

    private Result<ProductVariant> ValidateStockChange(Guid variantId, decimal quantity, decimal unitCost)
    {
        if (Type != ItemType.Product)
            return Error.Conflict("product.not_purchasable", "Only items of the product kind can be bought.");

        var variant = Variants.FirstOrDefault(v => v.Id == variantId);
        if (variant is null)
            return Error.NotFound("variant.not_found", "Variant not found for this product.");

        if (quantity <= 0m)
            return Error.Validation("stock.quantity_invalid", "Quantity must be greater than zero.");

        if (unitCost < 0m)
            return Error.Validation("stock.unit_cost_negative", "Unit cost must be zero or greater.");

        return variant;
    }

    private static decimal RoundCost(decimal value) =>
        Math.Round(value, AverageCostDecimals, MidpointRounding.AwayFromZero);

    public Result<ProductPhoto> AddPhoto(Guid tenantId, string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return Error.Validation("photo.url_required", "Photo URL is required.");

        if (url.Length > 2048)
            return Error.Validation("photo.url_too_long", "Photo URL must not exceed 2048 characters.");

        var photo = new ProductPhoto(Id, tenantId, url);
        Photos.Add(photo);
        Version++;
        return photo;
    }

    public Result RemovePhoto(Guid photoId)
    {
        var photo = Photos.FirstOrDefault(p => p.Id == photoId);
        if (photo is null)
            return Result.Failure(Error.NotFound("photo.not_found", "Photo not found for this product."));

        if (photo.IsCover)
            return Result.Failure(Error.Validation("photo.cover_deletion_blocked",
                "Cannot delete the cover photo. Set another photo as cover first."));

        Photos.Remove(photo);
        Version++;
        return Result.Success();
    }

    public Result SetCoverPhoto(Guid photoId)
    {
        var photo = Photos.FirstOrDefault(p => p.Id == photoId);
        if (photo is null)
            return Result.Failure(Error.NotFound("photo.not_found", "Photo not found for this product."));

        foreach (var existing in Photos.Where(p => p.IsCover))
            existing.UnsetCover();

        photo.SetAsCover();
        Version++;
        return Result.Success();
    }

    /// <summary>
    /// Returns the fiscal classification actually in force for this product. When
    /// <see cref="OverrideTaxProfile"/> is false the product's own CFOP/CST columns are stored as
    /// null and the values come from the tax profile template; the flag selects the whole source,
    /// it does not merge field by field.
    /// </summary>
    public Result<ProductFiscalProfile> ResolveFiscalProfile()
    {
        var own = new ProductFiscalProfile(DefaultCfop, IcmsCst, PisCofinsCst, IsSelectiveTax ?? false);
        // No template: only the product's own columns, empty unless it overrides.
        if (OverrideTaxProfile || TaxProfileTemplateId is null)
            return own;

        if (TaxProfileTemplate is null)
            return Error.Unexpected("product.tax_profile_not_loaded",
                $"The tax profile template for product '{Name}' was not loaded.");

        return ProductFiscalProfile.Resolve(false, own, new ProductFiscalProfile(
            TaxProfileTemplate.DefaultCfop,
            TaxProfileTemplate.IcmsCst,
            TaxProfileTemplate.PisCofinsCst,
            TaxProfileTemplate.IsSelectiveTax));
    }

    /// <summary>
    /// Classifies this product's stock health from its variants. A product that doesn't track
    /// stock, or has no variants, is always <see cref="StockStatus.InStock"/>. Otherwise, by
    /// priority: every variant sold out → <see cref="StockStatus.OutOfStock"/>; some sold out →
    /// <see cref="StockStatus.PartialStock"/>; some at or below the minimum →
    /// <see cref="StockStatus.LowStock"/>; else <see cref="StockStatus.InStock"/>. A variant with a
    /// null <see cref="ProductVariant.StockQuantity"/> is untracked: never sold out nor low, so it
    /// keeps the product sellable. This is the source-of-truth rule for the <c>stockStatus</c> query filter
    /// on <c>GET /api/products</c>, which must express the same logic as an EF-translatable LINQ
    /// predicate in <c>ProductRepository.GetAllAsync</c> instead of calling this method, because EF
    /// Core cannot translate an arbitrary method call into SQL. Keep both in sync.
    /// </summary>
    public StockStatus GetStockStatus()
    {
        if (!StockTrack || Variants.Count == 0)
            return StockStatus.InStock;

        var soldOut = Variants.Count(v => v.StockQuantity is <= 0);
        if (soldOut == Variants.Count)
            return StockStatus.OutOfStock;

        if (soldOut > 0)
            return StockStatus.PartialStock;

        if (Variants.Any(v => v.StockQuantity.HasValue && v.MinStockQuantity.HasValue
            && v.StockQuantity.Value <= v.MinStockQuantity.Value))
            return StockStatus.LowStock;

        return StockStatus.InStock;
    }

    private bool HasDuplicateVariant(Guid excludeVariantId, string? size, string? color, string? optionName) =>
        Type == ItemType.Service
            ? Variants.Any(v =>
                v.Id != excludeVariantId &&
                string.Equals(v.OptionName, optionName, StringComparison.OrdinalIgnoreCase))
            : Variants.Any(v =>
                v.Id != excludeVariantId &&
                string.Equals(v.Size, size, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(v.Color, color, StringComparison.OrdinalIgnoreCase));
}
