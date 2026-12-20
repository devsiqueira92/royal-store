using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Commands.UpdateProductVariant;

public sealed class UpdateProductVariantCommandHandler
    : IRequestHandler<UpdateProductVariantCommand, Result<ProductVariantResponse>>
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStockMovementRepository _stockMovementRepository;

    public UpdateProductVariantCommandHandler(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        IStockMovementRepository stockMovementRepository)
    {
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _stockMovementRepository = stockMovementRepository;
    }

    public async Task<Result<ProductVariantResponse>> Handle(
        UpdateProductVariantCommand command,
        CancellationToken cancellationToken)
    {
        var product = await _productRepository.GetByIdAsync(command.ProductId, cancellationToken);
        if (product is null)
            return Error.NotFound("product.not_found", "Product not found.");

        var stockBefore = product.StockSnapshot();

        var updateResult = product.UpdateVariant(
            command.VariantId,
            command.Size, command.Color, command.OptionName, command.Sku, command.Barcode,
            command.StockQuantity, command.MinStockQuantity);

        if (!updateResult.IsSuccess)
            return updateResult.Error;

        await _productRepository.UpdateAsync(product, null, cancellationToken);

        // A quantity typed differently is a correction in the stock history (074 FR-015).
        await _stockMovementRepository.AddRangeAsync(
            product.StockChangesSince(stockBefore, product.StockTrack, DateTimeOffset.UtcNow), cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var variant = product.Variants.First(v => v.Id == command.VariantId);
        return ProductVariantResponse.From(variant, product);
    }
}
