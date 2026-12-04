using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Commands.MarkAllNotificationsRead;

/// <summary>Marks the signed-in user's inbox as read.</summary>
/// <param name="UpTo">
/// Creation time of the newest notification the user has on screen, so one that arrived after the list was loaded
/// does not become read without being seen. Null marks everything.
/// </param>
public sealed record MarkAllNotificationsReadCommand(DateTimeOffset? UpTo = null) : IRequest<Result>;
