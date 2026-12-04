using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Notifications.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Queries.GetMyNotifications;

public sealed class GetMyNotificationsQueryHandler(
    INotificationRepository notificationRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<GetMyNotificationsQuery, Result<CursorPageResponse<NotificationResponse>>>
{
    public async Task<Result<CursorPageResponse<NotificationResponse>>> Handle(
        GetMyNotificationsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var page = request.Page ?? new PageRequest();
        var after = CursorCodec.Decode<NotificationsCursor>(page.Cursor);
        if (after.IsFailure)
            return after.Error;

        // One extra row tells whether another page exists.
        var rows = await notificationRepository.GetInboxPageAsync(userId, after.Value, page.Size + 1, cancellationToken);

        return CursorPage.Create(
            rows, page.Size, r => new NotificationsCursor(r.CreatedAt, r.Id), NotificationResponse.From);
    }
}
