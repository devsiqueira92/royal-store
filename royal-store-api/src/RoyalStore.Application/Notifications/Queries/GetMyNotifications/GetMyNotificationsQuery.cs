using MediatR;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Notifications.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Queries.GetMyNotifications;

/// <summary>The signed-in user's in-app inbox, newest first, one cursor page at a time.</summary>
public sealed record GetMyNotificationsQuery(PageRequest? Page = null)
    : IRequest<Result<CursorPageResponse<NotificationResponse>>>;
