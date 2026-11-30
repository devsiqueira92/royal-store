using MediatR;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Accounts;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Deletion.Commands.PurgeAccount;

/// <summary>
/// Erases the data and marks the request completed in one transaction: either both happen or the
/// request stays pending and the next run retries it.
/// </summary>
public sealed class PurgeAccountCommandHandler(
    IAccountDeletionRequestRepository deletionRequestRepository,
    IAccountDataPurger dataPurger,
    IUnitOfWork unitOfWork,
    ILogger<PurgeAccountCommandHandler> logger)
    : IRequestHandler<PurgeAccountCommand, Result>
{
    public async Task<Result> Handle(PurgeAccountCommand command, CancellationToken cancellationToken)
    {
        var request = await deletionRequestRepository.GetByIdAsync(command.DeletionRequestId, cancellationToken);
        if (request is null)
            return Result.Failure(Error.NotFound("account_deletion.not_found", "Deletion request not found."));

        var now = DateTimeOffset.UtcNow;
        if (!request.IsDueAt(now))
            return Result.Failure(Error.Conflict("account_deletion.not_due", "This deletion is not due."));

        var outcome = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (request.Scope == AccountDeletionScope.Tenant)
                await dataPurger.PurgeTenantAsync(request.TenantId, ct);
            else
                await dataPurger.PurgeUserAsync(request.UserId, ct);

            var complete = request.Complete(now);
            if (complete.IsFailure)
                return Result<bool>.Failure(complete.Error);

            await unitOfWork.SaveChangesAsync(ct);
            return Result<bool>.Success(true);
        }, cancellationToken);

        if (outcome.IsFailure)
        {
            logger.LogError(
                "Account deletion {DeletionRequestId} failed: {ErrorCode} {ErrorMessage}.",
                request.Id, outcome.Error.Code, outcome.Error.Message);
            return Result.Failure(outcome.Error);
        }

        logger.LogInformation(
            "Account deletion {DeletionRequestId} completed: scope {Scope}, tenant {TenantId}, user {UserId}.",
            request.Id, request.Scope, request.TenantId, request.UserId);

        return Result.Success();
    }
}
