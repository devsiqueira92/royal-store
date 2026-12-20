using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Inventory;

namespace RoyalStore.Application.Products.Commands.AdjustVariantStock;

/// <summary>Sets a variant to its counted quantity, with a reason (074 US4, FR-019). The cost does not change.</summary>
public sealed record AdjustVariantStockCommand(Guid ProductId, Guid VariantId, decimal CountedQuantity, string Reason)
    : IRequest<Result<ProductVariantResponse>>;

public sealed class AdjustVariantStockValidator : AbstractValidator<AdjustVariantStockCommand>
{
    public AdjustVariantStockValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.CountedQuantity).GreaterThanOrEqualTo(0).PrecisionScale(18, 3, true);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(StockMovement.ReasonMaxLength);
    }
}

public sealed class AdjustVariantStockCommandHandler(
    IProductRepository productRepository,
    IStockMovementRepository stockMovementRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<AdjustVariantStockCommand, Result<ProductVariantResponse>>
{
    public async Task<Result<ProductVariantResponse>> Handle(
        AdjustVariantStockCommand command, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(command.ProductId, cancellationToken);
        if (product is null)
            return Error.NotFound("product.not_found", "Product not found.");

        var movement = product.AdjustVariantStock(
            command.VariantId, command.CountedQuantity, command.Reason, DateTimeOffset.UtcNow);
        if (movement.IsFailure)
            return movement.Error;

        if (movement.Value is not null)
        {
            await stockMovementRepository.AddRangeAsync([movement.Value], cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Error.Conflict("product.stale",
                    "The product's stock changed at the same time. Reload and try again.");
            }
        }

        var variant = product.Variants.First(v => v.Id == command.VariantId);
        return ProductVariantResponse.From(variant, product);
    }
}
