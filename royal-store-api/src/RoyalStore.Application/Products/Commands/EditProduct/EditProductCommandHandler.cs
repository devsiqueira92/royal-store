using MediatR;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Suppliers;

namespace RoyalStore.Application.Products.Commands.EditProduct;

public sealed class EditProductCommandHandler
    : IRequestHandler<EditProductCommand, Result<ProductResponse>>
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ITaxProfileTemplateRepository _taxProfileTemplateRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly IPriceListRepository _priceListRepository;
    private readonly ICostCompositionRepository _costCompositionRepository;
    private readonly ILogger<EditProductCommandHandler> _logger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISecurityAuditService _auditService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IStockMovementRepository _stockMovementRepository;

    public EditProductCommandHandler(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        ITaxProfileTemplateRepository taxProfileTemplateRepository,
        ISupplierRepository supplierRepository,
        IPriceListRepository priceListRepository,
        ICostCompositionRepository costCompositionRepository,
        IUnitOfWork unitOfWork,
        ISecurityAuditService auditService,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService,
        ILogger<EditProductCommandHandler> logger,
        IStockMovementRepository stockMovementRepository)
    {
        _stockMovementRepository = stockMovementRepository;
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _taxProfileTemplateRepository = taxProfileTemplateRepository;
        _supplierRepository = supplierRepository;
        _priceListRepository = priceListRepository;
        _costCompositionRepository = costCompositionRepository;
        _logger = logger;
        _unitOfWork = unitOfWork;
        _auditService = auditService;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
    }

    public async Task<Result<ProductResponse>> Handle(
        EditProductCommand command,
        CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(command.Id, cancellationToken);
        if (product is null)
            return Error.NotFound("product.not_found", "Product not found.");

        if (product.Type != ItemType.Product)
            return Error.NotFound("product.not_found", "Product not found.");

        if (command.Version != product.Version)
            return Error.Conflict("product.stale", "The product was modified by someone else. Reload and try again.");

        var category = await _categoryRepository.GetByIdAsync(command.CategoryId, cancellationToken);
        if (category is null || !category.IsActive)
            return Error.Validation("product.category_invalid", "Category not found or inactive.");

        // Optional: without one, the item has no fiscal classification until it gets one or overrides it.
        TaxProfileTemplate? taxProfileTemplate = null;
        if (command.TaxProfileTemplateId is { } taxProfileTemplateId)
        {
            taxProfileTemplate = await _taxProfileTemplateRepository.GetByIdAsync(taxProfileTemplateId, cancellationToken);
            if (taxProfileTemplate is null || !taxProfileTemplate.IsActive)
                return Error.NotFound("product.tax_profile_template_not_found", "Tax profile template not found or inactive.");
        }

        Supplier? supplier = null;
        if (command.SupplierId.HasValue)
        {
            supplier = await _supplierRepository.GetByIdAsync(command.SupplierId.Value, cancellationToken);
            if (supplier is null || !supplier.IsActive)
                return Error.Validation("product.supplier_invalid", "Supplier not found or inactive.");
        }

        // The list this product has now, to tell after the save whether it changed (064 FR-016).
        var previousCostCompositionId = product.CostComposition?.Id;

        // Named by identifier. A list that does not exist, or belongs to another store (the tenant filter
        // hides it), is refused before anything is created or changed (064 FR-017).
        CostCompositionList? costComposition = null;
        if (command.CostCompositionId.HasValue)
        {
            costComposition = await _costCompositionRepository.GetByIdAsync(command.CostCompositionId.Value, cancellationToken);
            if (costComposition is null)
                return Error.NotFound("costcomposition.not_found", "Cost composition was not found.");
        }

        var variantsToAdd = command.VariantsToAdd
            .Select(v => new NewVariantRequest(
                v.Size, v.Color, v.OptionName, v.Sku, v.Barcode, v.StockQuantity, v.MinStockQuantity))
            .ToList();

        var variantsToUpdate = command.VariantsToUpdate
            .Select(v => new VariantUpdateRequest(
                v.VariantId, v.Size, v.Color, v.OptionName, v.Sku, v.Barcode, v.StockQuantity, v.MinStockQuantity))
            .ToList();

        var existingVariantIds = product.Variants.Select(v => v.Id).ToHashSet();

        // The SKUs the variants will hold once saved: the edited ones' new SKUs, the untouched ones'
        // current SKUs, and the added ones'.
        var updatedVariantIds = command.VariantsToUpdate.Select(v => v.VariantId).ToHashSet();
        var finalVariantSkus = product.Variants
            .Where(v => !updatedVariantIds.Contains(v.Id))
            .Select(v => v.Sku)
            .Concat(command.VariantsToUpdate.Select(v => v.Sku))
            .Concat(command.VariantsToAdd.Select(v => v.Sku));

        var skuCheck = await ProductSkuGuard.EnsureAvailableAsync(
            _productRepository, command.Sku, finalVariantSkus, product.Id, cancellationToken);
        if (skuCheck.IsFailure)
            return skuCheck.Error;

        // Every list of the store, active or not: the aggregate decides which ones may be priced.
        var priceLists = await _priceListRepository.GetAllAsync(null, cancellationToken);

        var prices = ProductPriceInputs.Resolve(command.Prices, priceLists);
        if (!prices.IsSuccess)
            return prices.Error;

        // What each variant held before the save, to record what the save changed (074 FR-015).
        var stockBefore = product.StockSnapshot();
        var stockTrackBefore = product.StockTrack;

        var updateResult = product.UpdateProductWithVariants(
            command.CategoryId, command.Name, command.Sku, command.StockTrack,
            prices.Value, priceLists, command.BaseCostPrice, command.Description, command.UnitOfMeasure,
            command.Ncm, command.Cest, command.Origin,
            command.Measure.NetWeight, command.Measure.GrossWeight, command.Measure.Width, command.Measure.Height, command.Measure.Length,
            taxProfileTemplate, command.OverrideTaxProfile,
            command.DefaultCfop, command.IcmsCst, command.PisCofinsCst, command.IsSelectiveTax,
            variantsToAdd, variantsToUpdate, costComposition, supplier);

        if (!updateResult.IsSuccess)
            return updateResult.Error;

        await _productRepository.UpdateAsync(product, command.Version, cancellationToken);

        var newVariants = product.Variants.Where(v => !existingVariantIds.Contains(v.Id));
        foreach (var variant in newVariants)
            await _productRepository.AddVariantAsync(variant, cancellationToken);

        // Same reason as the variants above: children added to an already-tracked aggregate (prices)
        // are registered explicitly.
        foreach (var price in updateResult.Value.Added)
            await _productRepository.AddPriceAsync(price, cancellationToken);

        foreach (var price in updateResult.Value.Removed)
            _productRepository.RemovePrice(price);

        await _stockMovementRepository.AddRangeAsync(
            product.StockChangesSince(stockBefore, stockTrackBefore, DateTimeOffset.UtcNow), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var currentCostCompositionId = product.CostComposition?.Id;
        if (currentCostCompositionId != previousCostCompositionId)
        {
            _logger.LogInformation(
                "Cost composition {CostCompositionId} linked to product {ProductId} for tenant {TenantId}.",
                currentCostCompositionId, product.Id, _tenantContext.TenantId);

            if (previousCostCompositionId.HasValue)
                _logger.LogInformation(
                    "Cost composition {PreviousCostCompositionId} is no longer linked to product {ProductId}; it stays stored.",
                    previousCostCompositionId, product.Id);
        }

        var userId = _currentUserService.CurrentUserId ?? "unknown";
        await _auditService.RecordAsync(
            "product.updated",
            _tenantContext.TenantId,
            $"Product '{product.Id}' updated.",
            userId,
            cancellationToken);

        // Re-read so the response carries each new price's list (name, default and active flags).
        var saved = await _productRepository.GetByIdAsync(product.Id, cancellationToken);
        return ProductResponse.From(saved!);
    }
}
