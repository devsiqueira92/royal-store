using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Commands.SetDefaultPrice;

public sealed class SetDefaultPriceCommandHandler(
    IProductRepository productRepository,
    IPriceListRepository priceListRepository,
    IUnitOfWork unitOfWork,
    ISecurityAuditService auditService,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService)
    : IRequestHandler<SetDefaultPriceCommand, Result<ProductResponse>>
{
    public async Task<Result<ProductResponse>> Handle(
        SetDefaultPriceCommand command, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(command.ProductId, cancellationToken);
        if (product is null || product.Type != ItemType.Product)
            return Error.NotFound("product.not_found", "Product not found.");

        var priceLists = await priceListRepository.GetAllAsync(null, cancellationToken);

        var prices = ProductPriceInputs.ForDefaultListAndRules(command.SalePrice, product, priceLists);
        if (prices.IsFailure)
            return prices.Error;

        var changes = product.SetPrices(prices.Value, priceLists);
        if (changes.IsFailure)
            return changes.Error;

        // Only a product that had no price on the default list gets a new row; it has to be registered
        // explicitly (see ProductPriceChanges).
        foreach (var price in changes.Value.Added)
            await productRepository.AddPriceAsync(price, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            "product.updated",
            tenantContext.TenantId,
            $"Product '{product.Id}' repriced.",
            currentUserService.CurrentUserId ?? "unknown",
            cancellationToken);

        // Re-read so the response carries each price's list.
        var saved = await productRepository.GetByIdAsync(product.Id, cancellationToken);
        return ProductResponse.From(saved!);
    }
}
