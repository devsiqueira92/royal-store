using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Commands.SetDefaultPrices;

public sealed class SetDefaultPricesCommandHandler(
    IProductRepository productRepository,
    IPriceListRepository priceListRepository,
    IUnitOfWork unitOfWork,
    ISecurityAuditService auditService,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService)
    : IRequestHandler<SetDefaultPricesCommand, Result>
{
    public async Task<Result> Handle(SetDefaultPricesCommand command, CancellationToken cancellationToken)
    {
        var salePrices = command.Prices.ToDictionary(p => p.ProductId, p => p.SalePrice);

        // The tenant filter leaves another store's products out, so they count as not found.
        var products = await productRepository.GetForRepricingAsync([.. salePrices.Keys], cancellationToken);
        if (products.Count != salePrices.Count || products.Any(p => p.Type != ItemType.Product))
            return Result.Failure(Error.NotFound("product.not_found", "Product not found."));

        var priceLists = await priceListRepository.GetAllAsync(null, cancellationToken);

        // Nothing is saved until every product has accepted its price.
        foreach (var product in products)
        {
            var prices = ProductPriceInputs.ForDefaultListAndRules(salePrices[product.Id], product, priceLists);
            if (prices.IsFailure)
                return Result.Failure(prices.Error);

            var changes = product.SetPrices(prices.Value, priceLists);
            if (changes.IsFailure)
                return Result.Failure(changes.Error);

            // Only a product that had no price on the default list gets a new row; it has to be registered
            // explicitly (see ProductPriceChanges).
            foreach (var price in changes.Value.Added)
                await productRepository.AddPriceAsync(price, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            "product.updated",
            tenantContext.TenantId,
            products.Count == 1 ? $"Product '{products[0].Id}' repriced." : $"{products.Count} products repriced.",
            currentUserService.CurrentUserId ?? "unknown",
            cancellationToken);

        return Result.Success();
    }
}
