using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Queries.GetPurchaseById;

public sealed record GetPurchaseByIdQuery(Guid Id) : IRequest<Result<PurchaseResponse>>;

public sealed class GetPurchaseByIdQueryHandler(
    IPurchaseRepository purchaseRepository,
    ISupplierRepository supplierRepository) : IRequestHandler<GetPurchaseByIdQuery, Result<PurchaseResponse>>
{
    public async Task<Result<PurchaseResponse>> Handle(GetPurchaseByIdQuery request, CancellationToken cancellationToken)
    {
        var purchase = await purchaseRepository.GetByIdAsync(request.Id, cancellationToken);
        if (purchase is null)
            return PurchaseErrors.NotFound;

        var supplierName = await PurchaseSupplierGuard.NameAsync(supplierRepository, purchase.SupplierId, cancellationToken);
        return PurchaseResponse.From(purchase, supplierName);
    }
}
