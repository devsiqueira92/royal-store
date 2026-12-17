using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Receivables;
using RoyalStore.Application.Receivables.Commands.ReceiveReceivable;
using RoyalStore.Application.Receivables.Commands.ReverseReceivable;
using RoyalStore.Application.Receivables.Queries.GetReceivables;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.API.Endpoints;

/// <summary>Accounts receivable: the installments of sales received after the day of the sale (D+N).</summary>
public sealed class ReceivableEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/receivables").WithTags("Receivables");

        routes.MapGet("", GetPage)
            .RequireAuthorization(PolicyNames.Permission(Permission.ReceivablesView));

        routes.MapPost("{id:guid}/receive", Receive)
            .RequireAuthorization(PolicyNames.Permission(Permission.ReceivablesReceive));

        routes.MapPost("{id:guid}/reverse", Reverse)
            .RequireAuthorization(PolicyNames.Permission(Permission.ReceivablesReceive));
    }

    private static async Task<IResult> GetPage(
        [FromQuery(Name = "status")] string? status,
        [FromQuery(Name = "due-from")] DateOnly? dueFrom,
        [FromQuery(Name = "due-to")] DateOnly? dueTo,
        [FromQuery(Name = "search")] string? search,
        [FromQuery(Name = "page")] int? page,
        [FromQuery(Name = "page-size")] int? pageSize,
        IMediator mediator,
        CancellationToken ct)
    {
        var filter = ReceivableFilter.Open;
        if (!string.IsNullOrWhiteSpace(status) && !ReceivableFilters.TryParse(status, out filter))
        {
            return Results.BadRequest(new
            {
                Code = "receivable.status_invalid",
                Message = "Status must be one of: open, overdue, pending, scheduled, received, all.",
            });
        }

        var result = await mediator.Send(new GetReceivablesQuery(filter, dueFrom, dueTo, search, page ?? 1,
            pageSize ?? GetReceivablesQuery.DefaultPageSize), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Receive(
        Guid id,
        ReceiveReceivableCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        // The route id wins over the body.
        var result = await mediator.Send(command with { Id = id }, ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> Reverse(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new ReverseReceivableCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }
}
