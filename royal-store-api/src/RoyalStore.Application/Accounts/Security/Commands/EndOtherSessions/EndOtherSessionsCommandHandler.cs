using MediatR;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Application.Auth.Services;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Accounts.Security.Commands.EndOtherSessions;

public sealed class EndOtherSessionsCommandHandler(
    ICurrentUserService currentUserService,
    ITenantContext tenantContext,
    IUserSessionRepository sessionRepository,
    SessionTracker sessionTracker,
    IUnitOfWork unitOfWork,
    ILogger<EndOtherSessionsCommandHandler> logger)
    : IRequestHandler<EndOtherSessionsCommand, Result<IReadOnlyList<UserSessionResponse>>>
{
    public async Task<Result<IReadOnlyList<UserSessionResponse>>> Handle(
        EndOtherSessionsCommand command,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var now = DateTimeOffset.UtcNow;
        var currentSessionId = currentUserService.SessionId;
        var sessions = await sessionRepository.GetActiveByUserAsync(userId, now, cancellationToken);

        var others = sessions.Where(session => session.Id != currentSessionId).ToList();
        foreach (var session in others)
            session.Revoke(now);

        if (others.Count > 0)
            await sessionTracker.RecordAsync(tenantContext.TenantId, userId, SecurityEventType.SessionsEnded, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "User {UserId} ended {EndedSessions} other session(s).", userId, others.Count);

        IReadOnlyList<UserSessionResponse> remaining = sessions
            .Where(session => !session.IsRevoked)
            .Select(session => UserSessionResponse.From(session, currentSessionId))
            .ToList();

        return Result<IReadOnlyList<UserSessionResponse>>.Success(remaining);
    }
}
