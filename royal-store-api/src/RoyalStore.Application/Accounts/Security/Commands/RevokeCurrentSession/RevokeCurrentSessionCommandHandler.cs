using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Security.Commands.RevokeCurrentSession;

public sealed class RevokeCurrentSessionCommandHandler(
    ICurrentUserService currentUserService,
    IUserSessionRepository sessionRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RevokeCurrentSessionCommand, Result>
{
    public async Task<Result> Handle(RevokeCurrentSessionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId) || currentUserService.SessionId is not { } sessionId)
            return Result.Success();

        var session = await sessionRepository.GetByIdAsync(sessionId, cancellationToken);
        if (session is null || session.UserId != userId || session.IsRevoked)
            return Result.Success();

        session.Revoke(DateTimeOffset.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
