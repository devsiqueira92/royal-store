using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.Launch;
using RoyalStore.Domain.Const;

namespace RoyalStore.API.Endpoints;

/// <summary>The public launch page, and the list it fills for the platform's own team (073).</summary>
public sealed class LaunchEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/launch").WithTags("Launch").AllowWhenReadOnly();

        // Anonymous route by route, as in AuthEndpoints: on the group it would open the SuperAdmin ones too.
        routes.MapGet("terms", async (IMediator mediator, CancellationToken ct) =>
                (await mediator.Send(new GetLaunchTermsQuery(), ct)).ToHttpResult(r => TypedResults.Ok(r)))
            .AllowAnonymous();
        routes.MapPost("visits", async (IMediator mediator, CancellationToken ct) =>
                (await mediator.Send(new RegisterLaunchVisitCommand(), ct)).ToHttpResult(() => TypedResults.NoContent()))
            .AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Launch);
        routes.MapPost("signups", async (SignUpForLaunchCommand command, IMediator mediator, CancellationToken ct) =>
                (await mediator.Send(command, ct)).ToHttpResult(() => TypedResults.NoContent()))
            .AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Launch);

        routes.MapGet("stats", async (IMediator mediator, CancellationToken ct) =>
                (await mediator.Send(new GetLaunchStatsQuery(), ct)).ToHttpResult(r => TypedResults.Ok(r)))
            .RequireAuthorization(PolicyNames.SuperAdmin);
        routes.MapGet("signups", async (
                string? cursor, [FromQuery(Name = "page-size")] int? pageSize, IMediator mediator, CancellationToken ct) =>
                (await mediator.Send(new GetLaunchSignupsQuery(new PageRequest(cursor, pageSize)), ct))
                    .ToHttpResult(r => TypedResults.Ok(r)))
            .RequireAuthorization(PolicyNames.SuperAdmin);
        routes.MapDelete("signups/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
                (await mediator.Send(new DeleteLaunchSignupCommand(id), ct)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireAuthorization(PolicyNames.SuperAdmin);
    }
}
