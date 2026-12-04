using MediatR;
using RoyalStore.Application.Notifications.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Queries.GetUnreadNotificationCount;

/// <summary>How many items of the signed-in user's inbox are unread: the number on the bell.</summary>
public sealed record GetUnreadNotificationCountQuery : IRequest<Result<UnreadNotificationCountResponse>>;
