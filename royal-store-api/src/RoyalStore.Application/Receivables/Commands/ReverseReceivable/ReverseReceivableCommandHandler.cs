using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Receivables.Commands.ReverseReceivable;

public sealed class ReverseReceivableCommandHandler(
    IReceivableRepository receivableRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ReverseReceivableCommand, Result>
{
    public async Task<Result> Handle(ReverseReceivableCommand command, CancellationToken cancellationToken)
    {
        var receivable = await receivableRepository.GetByIdAsync(command.Id, cancellationToken);
        if (receivable is null)
            return Result.Failure(ReceivableErrors.NotFound);

        var reversed = receivable.ReverseReceipt();
        if (reversed.IsFailure)
            return reversed;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(ReceivableErrors.ConcurrentUpdate);
        }

        return Result.Success();
    }
}
