using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Notifications.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Queries.GetUnreadNotificationCount;

public sealed class GetUnreadNotificationCountQueryHandler(
    INotificationRepository notificationRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<GetUnreadNotificationCountQuery, Result<UnreadNotificationCountResponse>>
{
    public async Task<Result<UnreadNotificationCountResponse>> Handle(
        GetUnreadNotificationCountQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        return new UnreadNotificationCountResponse(
            await notificationRepository.CountUnreadAsync(userId, cancellationToken));
    }
}
