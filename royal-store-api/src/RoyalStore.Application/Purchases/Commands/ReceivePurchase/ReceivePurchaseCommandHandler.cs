using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Inventory;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.Commands.ReceivePurchase;

public sealed class ReceivePurchaseCommandHandler(
    IPurchaseRepository purchaseRepository,
    IProductRepository productRepository,
    IStockMovementRepository stockMovementRepository,
    ISupplierRepository supplierRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<ReceivePurchaseCommand, Result<PurchaseResponse>>
{
    public async Task<Result<PurchaseResponse>> Handle(ReceivePurchaseCommand command, CancellationToken cancellationToken)
    {
        var purchase = await purchaseRepository.GetByIdAsync(command.Id, cancellationToken);
        if (purchase is null)
            return PurchaseErrors.NotFound;

        if (command.Version != purchase.Version)
            return PurchaseErrors.Stale;

        var now = DateTimeOffset.UtcNow;

        // Fixes the purchase and allocates freight and discount: the landed costs below come from here.
        var received = purchase.Receive(now);
        if (received.IsFailure)
            return received.Error;

        var productIds = purchase.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = (await productRepository.GetForStockAsync(productIds, cancellationToken))
            .ToDictionary(p => p.Id);

        // In item order: two variants of one product each fold into the average the previous one left.
        var movements = new List<StockMovement>();
        foreach (var item in purchase.Items.OrderBy(i => i.SortOrder))
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                return PurchaseErrors.ProductMissing(item.ProductName);

            var movement = product.ReceiveStock(item.VariantId, item.Quantity, item.LandedUnitCost, purchase.Id, now);
            if (movement.IsFailure)
                return movement.Error.Code == "variant.not_found"
                    ? PurchaseErrors.ProductMissing(item.ProductName)
                    : movement.Error;

            movements.Add(movement.Value);
        }

        await stockMovementRepository.AddRangeAsync(movements, cancellationToken);

        // One SaveChanges: the purchase, every product's stock and cost and every movement commit together.
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            return ex.Entries.Any(e => e.Entity is Purchase) ? PurchaseErrors.Stale : PurchaseErrors.ProductChanged;
        }

        var supplierName = await PurchaseSupplierGuard.NameAsync(supplierRepository, purchase.SupplierId, cancellationToken);
        return PurchaseResponse.From(purchase, supplierName);
    }
}
