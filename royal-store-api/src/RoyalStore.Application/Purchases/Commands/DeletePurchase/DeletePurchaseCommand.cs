using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.Commands.DeletePurchase;

/// <summary>Deletes a draft for good. A received purchase is history: it is cancelled, never deleted.</summary>
public sealed record DeletePurchaseCommand(Guid Id) : IRequest<Result>;

public sealed class DeletePurchaseCommandHandler(
    IPurchaseRepository purchaseRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<DeletePurchaseCommand, Result>
{
    public async Task<Result> Handle(DeletePurchaseCommand command, CancellationToken cancellationToken)
    {
        var purchase = await purchaseRepository.GetByIdAsync(command.Id, cancellationToken);
        if (purchase is null)
            return Result.Failure(PurchaseErrors.NotFound);

        if (purchase.Status != PurchaseStatus.Draft)
            return Result.Failure(Error.Conflict("purchase.not_draft",
                "Only a draft purchase can be deleted; cancel it instead."));

        purchaseRepository.Remove(purchase);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
