using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Commands.AddProductVariant;

public sealed class AddProductVariantCommandHandler
    : IRequestHandler<AddProductVariantCommand, Result<ProductVariantResponse>>
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;
    private readonly IStockMovementRepository _stockMovementRepository;

    public AddProductVariantCommandHandler(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext,
        IStockMovementRepository stockMovementRepository)
    {
        _productRepository = productRepository;
        _stockMovementRepository = stockMovementRepository;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
    }

    public async Task<Result<ProductVariantResponse>> Handle(
        AddProductVariantCommand command,
        CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(command.ProductId, cancellationToken);
        if (product is null)
            return Error.NotFound("product.not_found", "Product not found.");

        var variantResult = product.AddVariant(
            _tenantContext.TenantId,
            command.Size, command.Color, command.OptionName, command.Sku, command.Barcode,
            command.StockQuantity, command.MinStockQuantity);

        if (!variantResult.IsSuccess)
            return variantResult.Error;

        await _productRepository.AddVariantAsync(variantResult.Value, cancellationToken);

        // A variant added with stock opens its history (074 US5).
        if (product.OpenStockBalance(variantResult.Value.Id, DateTimeOffset.UtcNow) is { } opening)
            await _stockMovementRepository.AddRangeAsync([opening], cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductVariantResponse.From(variantResult.Value, product);
    }
}
