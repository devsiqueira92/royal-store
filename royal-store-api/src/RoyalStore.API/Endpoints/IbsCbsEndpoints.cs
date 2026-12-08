using MediatR;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Fiscal.IbsCbs;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.API.Endpoints;

/// <summary>The official CST and cClassTrib tables, read-only, and the store's rules that choose between them (072).</summary>
public sealed class IbsCbsEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/ibs-cbs").WithTags("IbsCbs").RequireAuthorization().RequireFiscalFeature();

        routes.MapGet("csts", async (DateOnly? date, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new GetIbsCbsCstsQuery(date), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        routes.MapGet("classifications", async (string? cst, DateOnly? date, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new GetIbsCbsClassificationsQuery(cst, date), ct)).ToHttpResult(r => TypedResults.Ok(r)));

        var rules = routes.MapGroup("rules")
            .RequireAuthorization(PolicyNames.Permission(Permission.CatalogManageTaxProfiles));

        rules.MapGet("", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new GetIbsCbsRulesQuery(), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        rules.MapPost("", async (CreateIbsCbsRuleCommand command, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(command, ct))
                .ToHttpResult(r => TypedResults.Created($"/api/ibs-cbs/rules/{r.Id}", r)));
        rules.MapPut("{id:guid}", async (Guid id, UpdateIbsCbsRuleCommand command, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(command with { Id = id }, ct)).ToHttpResult(r => TypedResults.Ok(r)));
        rules.MapDelete("{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new DeleteIbsCbsRuleCommand(id), ct)).ToHttpResult(() => TypedResults.NoContent()));
    }
}
