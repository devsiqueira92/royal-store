using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.Purchases.Commands.CancelPurchase;
using RoyalStore.Application.Purchases.Commands.CreatePurchase;
using RoyalStore.Application.Purchases.Commands.DeletePurchase;
using RoyalStore.Application.Purchases.Commands.ReceivePurchase;
using RoyalStore.Application.Purchases.Commands.UpdatePurchase;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Application.Purchases.Queries.GetPurchaseById;
using RoyalStore.Application.Purchases.Queries.GetPurchases;
using RoyalStore.Application.Purchases.Queries.SearchPurchasableVariants;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.API.Endpoints;

/// <summary>
/// Purchases of goods (074): drafts are registered and changed freely; receiving puts them into stock and
/// into each product's weighted average cost. Viewing needs inventory.view; everything else inventory.receive.
/// </summary>
public sealed class PurchaseEndpoints : IEndpointDefinition
{
    /// <summary>The version the screen last saw, for receive and cancel.</summary>
    public sealed record PurchaseVersionRequest(int Version);

    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/purchases").WithTags("Purchases");

        routes.MapPost("", Create)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryReceive));

        routes.MapGet("", GetAll)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryView));

        routes.MapGet("variants", SearchVariants)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryReceive));

        routes.MapGet("{id:guid}", GetById)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryView));

        routes.MapPut("{id:guid}", Update)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryReceive));

        routes.MapDelete("{id:guid}", Delete)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryReceive));

        routes.MapPatch("{id:guid}/receive", Receive)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryReceive));

        routes.MapPatch("{id:guid}/cancel", Cancel)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryReceive));
    }

    private static async Task<IResult> Create(CreatePurchaseCommand command, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/purchases/{r.Id}", r));
    }

    private static async Task<IResult> GetAll(
        [FromQuery(Name = "status")] string? status,
        [FromQuery(Name = "supplier-id")] Guid? supplierId,
        [FromQuery(Name = "from")] DateOnly? from,
        [FromQuery(Name = "to")] DateOnly? to,
        [FromQuery(Name = "cursor")] string? cursor,
        [FromQuery(Name = "page-size")] int? pageSize,
        IMediator mediator,
        CancellationToken ct)
    {
        var parsedStatus = PurchaseStatusNames.TryParse(status);
        if (!string.IsNullOrWhiteSpace(status) && parsedStatus is null)
            return Results.BadRequest(new
            {
                Code = "purchase.status_invalid",
                Message = "Status must be one of: draft, received, cancelled.",
            });

        var result = await mediator.Send(new GetPurchasesQuery(
            new PurchasesListFilter(parsedStatus, supplierId, from, to), new PageRequest(cursor, pageSize)), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> SearchVariants(
        [FromQuery(Name = "search")] string? search,
        [FromQuery(Name = "take")] int? take,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new SearchPurchasableVariantsQuery(search, take ?? SearchPurchasableVariantsQuery.DefaultTake), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetById(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetPurchaseByIdQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Update(
        Guid id, UpdatePurchaseCommand command, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(command with { Id = id }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Delete(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new DeletePurchaseCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> Receive(
        Guid id, PurchaseVersionRequest request, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new ReceivePurchaseCommand(id, request.Version), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Cancel(
        Guid id, PurchaseVersionRequest request, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new CancelPurchaseCommand(id, request.Version), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }
}
