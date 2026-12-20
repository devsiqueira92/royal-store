using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Inventory;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.Commands.CancelPurchase;

public sealed class CancelPurchaseCommandHandler(
    IPurchaseRepository purchaseRepository,
    IProductRepository productRepository,
    IStockMovementRepository stockMovementRepository,
    ISupplierRepository supplierRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CancelPurchaseCommand, Result<PurchaseResponse>>
{
    public async Task<Result<PurchaseResponse>> Handle(CancelPurchaseCommand command, CancellationToken cancellationToken)
    {
        var purchase = await purchaseRepository.GetByIdAsync(command.Id, cancellationToken);
        if (purchase is null)
            return PurchaseErrors.NotFound;

        if (command.Version != purchase.Version)
            return PurchaseErrors.Stale;

        var now = DateTimeOffset.UtcNow;

        if (purchase.Status == PurchaseStatus.Received)
        {
            var reversal = await ReverseAsync(purchase, now, cancellationToken);
            if (reversal.IsFailure)
                return reversal.Error;
        }

        var cancelled = purchase.Cancel(now);
        if (cancelled.IsFailure)
            return cancelled.Error;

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

    /// <summary>
    /// Takes every item back out, in reverse item order so each product's average unwinds the way it was
    /// built. Each item returns to the average its entry movement recorded as "before" when nothing would be
    /// left (FR-011). A product deleted since, or a variant removed, has no stock left to take back: skipped.
    /// </summary>
    private async Task<Result> ReverseAsync(Purchase purchase, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var entries = (await stockMovementRepository.GetBySourceAsync(
                purchase.Id, StockMovementType.PurchaseEntry, cancellationToken))
            .GroupBy(m => m.VariantId)
            .ToDictionary(g => g.Key, g => g.First().AverageCostBefore);

        var productIds = purchase.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = (await productRepository.GetForStockAsync(productIds, cancellationToken))
            .ToDictionary(p => p.Id);

        var movements = new List<StockMovement>();
        foreach (var item in purchase.Items.OrderByDescending(i => i.SortOrder))
        {
            if (!products.TryGetValue(item.ProductId, out var product)
                || product.Variants.All(v => v.Id != item.VariantId))
                continue;

            var costBeforeEntry = entries.TryGetValue(item.VariantId, out var cost) ? cost : product.BaseCostPrice;
            var movement = product.ReverseStock(item.VariantId, item.Quantity, item.LandedUnitCost, costBeforeEntry,
                purchase.Id, now);
            if (movement.IsFailure)
                return Result.Failure(movement.Error.Code == "product.insufficient_stock_to_reverse"
                    ? Error.Conflict("purchase.insufficient_stock_to_cancel",
                        $"'{item.ProductName} — {item.VariantLabel}' no longer holds the {item.Quantity} units this purchase brought in.")
                    : movement.Error);

            movements.Add(movement.Value);
        }

        await stockMovementRepository.AddRangeAsync(movements, cancellationToken);
        return Result.Success();
    }
}
