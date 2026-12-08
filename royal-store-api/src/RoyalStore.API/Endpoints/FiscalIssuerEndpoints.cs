using MediatR;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Fiscal.Codes;
using RoyalStore.Application.Fiscal.Issuer;
using RoyalStore.Domain.Const;

namespace RoyalStore.API.Endpoints;

/// <summary>The store as NFC-e issuer: company data, CRT and its registration (A1 certificate, CSC) at the provider.</summary>
public sealed class FiscalIssuerEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/fiscal/issuer").WithTags("FiscalIssuer")
            .RequireAuthorization(PolicyNames.Admin)
            .RequireFiscalFeature();

        // 204 while the store has not set itself up as issuer.
        routes.MapGet("", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new GetFiscalIssuerQuery(), ct))
                .ToHttpResult(r => r is null ? TypedResults.NoContent() : TypedResults.Ok(r)));

        // The .pfx goes as base64 in the body; it is forwarded to the provider and never stored.
        routes.MapPut("", async (SaveFiscalIssuerCommand command, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(command, ct)).ToHttpResult(r => TypedResults.Ok(r)));

        // The official tables the tax profile and product forms pick from, narrowed to the store's regime.
        app.MapGet("api/fiscal/codes", async (IMediator mediator, CancellationToken ct) =>
                (await mediator.Send(new GetFiscalCodesQuery(), ct)).ToHttpResult(r => TypedResults.Ok(r)))
            .WithTags("FiscalIssuer")
            .RequireAuthorization()
            .RequireFiscalFeature();
    }
}
