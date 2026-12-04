using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Commands.MarkNotificationRead;

public sealed class MarkNotificationReadCommandHandler(
    INotificationRepository notificationRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<MarkNotificationReadCommand, Result>
{
    public async Task<Result> Handle(MarkNotificationReadCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Result.Failure(Error.Unauthorized("auth.not_authenticated", "No authenticated user."));

        // Someone else's item is simply not in this user's inbox.
        var item = await notificationRepository.GetInboxItemAsync(command.Id, userId, cancellationToken);
        if (item is null)
            return Result.Failure(Error.NotFound("notification.not_found", "Notification not found."));

        item.MarkAsRead(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
