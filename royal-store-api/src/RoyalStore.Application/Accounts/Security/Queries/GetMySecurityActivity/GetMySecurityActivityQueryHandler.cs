using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Security.Queries.GetMySecurityActivity;

public sealed class GetMySecurityActivityQueryHandler(
    ICurrentUserService currentUserService,
    IUserSecurityEventRepository securityEventRepository)
    : IRequestHandler<GetMySecurityActivityQuery, Result<IReadOnlyList<SecurityEventResponse>>>
{
    public async Task<Result<IReadOnlyList<SecurityEventResponse>>> Handle(
        GetMySecurityActivityQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var events = await securityEventRepository.GetRecentByUserAsync(userId, request.Limit, cancellationToken);

        IReadOnlyList<SecurityEventResponse> response = events.Select(SecurityEventResponse.From).ToList();
        return Result<IReadOnlyList<SecurityEventResponse>>.Success(response);
    }
}
