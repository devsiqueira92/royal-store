using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Commands.MarkNotificationRead;

/// <summary>Marks an item of the signed-in user's inbox as read. Repeating it keeps the first time.</summary>
public sealed record MarkNotificationReadCommand(Guid Id) : IRequest<Result>;
