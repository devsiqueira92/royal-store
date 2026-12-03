using MediatR;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Payments.Commands.ActivatePayment;
using RoyalStore.Application.Payments.Commands.CreatePayment;
using RoyalStore.Application.Payments.Commands.DeactivatePayment;
using RoyalStore.Application.Payments.Commands.UpdatePayment;
using RoyalStore.Application.Payments.Commands.UpdatePaymentDiscount;
using RoyalStore.Application.Payments.Queries.GetPayments;
using RoyalStore.Domain.Const;

namespace RoyalStore.API.Endpoints;

/// <summary>
/// Tenant-scoped payment method catalog: seeded with defaults, then extended by the store. There is
/// deliberately no delete route — methods are only deactivated, so past sales keep theirs (FR-004).
/// </summary>
public sealed class PaymentEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/payments").WithTags("Payments");

        routes.MapGet("", GetAll).RequireAuthorization(PolicyNames.StaffRead);

        routes.MapPost("", Create).RequireAuthorization(PolicyNames.Admin);
        routes.MapPut("{id:guid}", Update).RequireAuthorization(PolicyNames.Admin);
        routes.MapPatch("{id:guid}/discount", UpdateDiscount).RequireAuthorization(PolicyNames.Admin);
        routes.MapPatch("{id:guid}/activate", Activate).RequireAuthorization(PolicyNames.Admin);
        routes.MapPatch("{id:guid}/deactivate", Deactivate).RequireAuthorization(PolicyNames.Admin);
    }

    private static async Task<IResult> GetAll(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetPaymentsQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Create(IMediator mediator, CreatePaymentCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/payments/{r.Id}", r));
    }

    private static async Task<IResult> Update(
        Guid id,
        IMediator mediator,
        UpdatePaymentCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { Id = id }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> UpdateDiscount(
        Guid id,
        IMediator mediator,
        UpdatePaymentDiscountCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { Id = id }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Activate(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new ActivatePaymentCommand(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Deactivate(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new DeactivatePaymentCommand(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }
}
