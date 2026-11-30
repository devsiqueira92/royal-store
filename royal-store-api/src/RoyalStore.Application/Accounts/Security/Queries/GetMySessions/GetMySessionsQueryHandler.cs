using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Security.Queries.GetMySessions;

public sealed class GetMySessionsQueryHandler(
    ICurrentUserService currentUserService,
    IUserSessionRepository sessionRepository)
    : IRequestHandler<GetMySessionsQuery, Result<IReadOnlyList<UserSessionResponse>>>
{
    public async Task<Result<IReadOnlyList<UserSessionResponse>>> Handle(
        GetMySessionsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var sessions = await sessionRepository.GetActiveByUserAsync(userId, DateTimeOffset.UtcNow, cancellationToken);
        var currentSessionId = currentUserService.SessionId;

        IReadOnlyList<UserSessionResponse> response = sessions
            .Select(session => UserSessionResponse.From(session, currentSessionId))
            .OrderByDescending(session => session.IsCurrent)
            .ThenByDescending(session => session.LastSeenAt)
            .ToList();

        return Result<IReadOnlyList<UserSessionResponse>>.Success(response);
    }
}
