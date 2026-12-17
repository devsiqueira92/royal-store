using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Fiscal;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Receivables.Commands.ReceiveReceivable;

/// <summary>
/// The baixa of an installment. Like an expense payment, it names the account the money went into and never
/// touches the cash shift: the shift is the drawer of one operator on one day, a receivable is the store's.
/// </summary>
public sealed class ReceiveReceivableCommandHandler(
    IReceivableRepository receivableRepository,
    IFinancialAccountRepository financialAccountRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ReceiveReceivableCommand, Result>
{
    public async Task<Result> Handle(ReceiveReceivableCommand command, CancellationToken cancellationToken)
    {
        var receivable = await receivableRepository.GetByIdAsync(command.Id, cancellationToken);
        if (receivable is null)
            return Result.Failure(ReceivableErrors.NotFound);

        var account = await financialAccountRepository.GetByIdAsync(command.FinancialAccountId, cancellationToken);
        if (account is null)
            return Result.Failure(Error.NotFound("financialaccount.not_found", "Financial account was not found."));

        if (!account.IsActive)
            return Result.Failure(Error.Validation("financialaccount.inactive",
                "This financial account is inactive and cannot receive new payments."));

        var received = receivable.Receive(command.ReceivedOn, command.Amount, account.Id, command.Notes,
            FiscalDay.Of(timeProvider.GetUtcNow()));
        if (received.IsFailure)
            return received;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Received or reversed by someone else since it was loaded: nothing is recorded twice.
            return Result.Failure(ReceivableErrors.ConcurrentUpdate);
        }

        return Result.Success();
    }
}
