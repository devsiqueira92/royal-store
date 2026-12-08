using MediatR;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Addresses.Queries.LookupZipCode;

namespace RoyalStore.API.Endpoints;

public sealed class ZipCodeEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/zip-codes").WithTags("ZipCodes");

        routes.MapGet("{zipCode}", Lookup).RequireAuthorization();
    }

    private static async Task<IResult> Lookup(
        string zipCode,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new LookupZipCodeQuery(zipCode), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }
}
