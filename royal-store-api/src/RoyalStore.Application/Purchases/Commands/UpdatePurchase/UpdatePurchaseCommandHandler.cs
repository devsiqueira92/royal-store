using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Commands.UpdatePurchase;

public sealed class UpdatePurchaseCommandHandler(
    IPurchaseRepository purchaseRepository,
    IProductRepository productRepository,
    ISupplierRepository supplierRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdatePurchaseCommand, Result<PurchaseResponse>>
{
    public async Task<Result<PurchaseResponse>> Handle(UpdatePurchaseCommand command, CancellationToken cancellationToken)
    {
        var purchase = await purchaseRepository.GetByIdAsync(command.Id, cancellationToken);
        if (purchase is null)
            return PurchaseErrors.NotFound;

        if (command.Version != purchase.Version)
            return PurchaseErrors.Stale;

        var supplierName = await PurchaseSupplierGuard.ResolveAsync(
            supplierRepository, command.SupplierId, purchase.SupplierId, cancellationToken);
        if (supplierName.IsFailure)
            return supplierName.Error;

        var header = purchase.UpdateHeader(command.SupplierId, command.PurchaseDate, command.InvoiceNumber,
            command.Freight, command.Discount, command.Notes);
        if (header.IsFailure)
            return header.Error;

        var changes = await PurchaseItemsSync.ApplyAsync(purchase, command.Items, productRepository, cancellationToken);
        if (changes.IsFailure)
            return changes.Error;

        foreach (var item in changes.Value.Added)
            await purchaseRepository.AddItemAsync(item, cancellationToken);

        foreach (var item in changes.Value.Removed)
            purchaseRepository.RemoveItem(item);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PurchaseResponse.From(purchase, supplierName.Value);
    }
}
