using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.Notifications.Commands.MarkAllNotificationsRead;
using RoyalStore.Application.Notifications.Commands.MarkNotificationRead;
using RoyalStore.Application.Notifications.Queries.GetMyNotifications;
using RoyalStore.Application.Notifications.Queries.GetUnreadNotificationCount;

namespace RoyalStore.API.Endpoints;

/// <summary>The signed-in user's in-app inbox (070). Any role may have one: who gets what is decided when a
/// notification is created, and here everyone only sees their own.</summary>
public sealed class NotificationEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/notifications").WithTags("Notifications").RequireAuthorization().AllowWhenReadOnly();

        routes.MapGet("", GetAll);
        routes.MapGet("unread-count", GetUnreadCount);
        routes.MapPatch("{id:guid}/read", MarkRead);
        routes.MapPatch("read", MarkAllRead);
    }

    private static async Task<IResult> GetAll(
        [FromQuery(Name = "cursor")] string? cursor,
        [FromQuery(Name = "page-size")] int? pageSize,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyNotificationsQuery(new PageRequest(cursor, pageSize)), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetUnreadCount(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetUnreadNotificationCountQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> MarkRead(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new MarkNotificationReadCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> MarkAllRead(
        MarkAllNotificationsReadCommand command, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }
}
