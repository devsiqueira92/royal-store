using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Commands.MarkAllNotificationsRead;

public sealed class MarkAllNotificationsReadCommandHandler(
    INotificationRepository notificationRepository,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<MarkAllNotificationsReadCommand, Result>
{
    public async Task<Result> Handle(MarkAllNotificationsReadCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Result.Failure(Error.Unauthorized("auth.not_authenticated", "No authenticated user."));

        var now = timeProvider.GetUtcNow();
        foreach (var item in await notificationRepository.GetUnreadAsync(userId, command.UpTo ?? now, cancellationToken))
            item.MarkAsRead(now);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
