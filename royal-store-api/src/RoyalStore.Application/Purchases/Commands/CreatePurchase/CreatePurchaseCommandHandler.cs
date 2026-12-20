using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.Commands.CreatePurchase;

public sealed class CreatePurchaseCommandHandler(
    IPurchaseRepository purchaseRepository,
    IProductRepository productRepository,
    ISupplierRepository supplierRepository,
    IUniqueConstraintDetector uniqueConstraintDetector,
    ITenantContext tenantContext,
    IUnitOfWork unitOfWork) : IRequestHandler<CreatePurchaseCommand, Result<PurchaseResponse>>
{
    public async Task<Result<PurchaseResponse>> Handle(CreatePurchaseCommand command, CancellationToken cancellationToken)
    {
        var supplierName = await PurchaseSupplierGuard.ResolveAsync(
            supplierRepository, command.SupplierId, null, cancellationToken);
        if (supplierName.IsFailure)
            return supplierName.Error;

        var number = await purchaseRepository.GetNextNumberAsync(cancellationToken);

        var created = Purchase.Create(tenantContext.TenantId, number, command.SupplierId, command.PurchaseDate,
            command.InvoiceNumber, command.Freight, command.Discount, command.Notes);
        if (created.IsFailure)
            return created.Error;

        var purchase = created.Value;

        // A new purchase is added as a whole graph: its items need no explicit registration.
        var items = await PurchaseItemsSync.ApplyAsync(purchase, command.Items, productRepository, cancellationToken);
        if (items.IsFailure)
            return items.Error;

        await purchaseRepository.AddAsync(purchase, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (uniqueConstraintDetector.IsUniqueViolation(ex))
        {
            // Another purchase took this number between our read and our save (FR-001): nothing was saved.
            return Error.Conflict("purchase.number_taken",
                "Another purchase was registered at the same time. Try again.");
        }

        return PurchaseResponse.From(purchase, supplierName.Value);
    }
}
