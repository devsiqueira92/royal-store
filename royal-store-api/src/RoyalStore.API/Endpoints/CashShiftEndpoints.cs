using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Sales.Commands.CloseCashShift;
using RoyalStore.Application.Sales.Commands.ConfirmCashShift;
using RoyalStore.Application.Sales.Commands.OpenCashShift;
using RoyalStore.Application.Sales.Commands.RecordCashMovement;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Application.Sales.Queries.GetCashShiftById;
using RoyalStore.Application.Sales.Queries.GetCashShiftMovements;
using RoyalStore.Application.Sales.Queries.GetCashShifts;
using RoyalStore.Application.Sales.Queries.GetCurrentCashShift;
using RoyalStore.Application.Sales.Queries.GetMyPendingValidationShifts;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;
using RoyalStore.Domain.Sales;

namespace RoyalStore.API.Endpoints;

public sealed class CashShiftEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/cash-shifts").WithTags("CashShifts");

        routes.MapPost("", Open).RequireAuthorization(PolicyNames.Admin);
        routes.MapGet("", GetAll).RequireAuthorization(PolicyNames.Admin);
        routes.MapPatch("close", Close).RequireAuthorization(PolicyNames.Admin);
        routes.MapPatch("{shiftId:guid}/close", CloseById).RequireAuthorization(PolicyNames.Admin);
        // A shift the system closed at the end of its day: counted and confirmed.
        routes.MapPatch("{shiftId:guid}/confirm", Confirm)
            .RequireAuthorization(PolicyNames.Admin)
            .Produces<CloseCashShiftResponse>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
        // Before /{shiftId}: the caller's shifts waiting for validation, which block opening another.
        routes.MapGet("pending-validation", GetMyPendingValidation)
            .RequireAuthorization(PolicyNames.Permission(Permission.CashRegisterView))
            .Produces<IReadOnlyList<PendingValidationShiftResponse>>();
        routes.MapGet("current", GetCurrent)
            .RequireAuthorization(PolicyNames.Permission(Permission.CashRegisterView))
            .Produces<CashShiftResponse>()
            .Produces(StatusCodes.Status204NoContent);
        routes.MapPost("current/withdrawals", RecordWithdrawal)
            .RequireAuthorization(PolicyNames.Permission(Permission.CashRegisterCashDrop));
        routes.MapPost("current/supplements", RecordSupplement)
            .RequireAuthorization(PolicyNames.Permission(Permission.CashRegisterCashDrop));
        routes.MapGet("{shiftId:guid}", GetById)
            .RequireAuthorization(PolicyNames.Permission(Permission.CashRegisterView))
            .Produces<CashShiftDetailsResponse>()
            .Produces(StatusCodes.Status404NotFound);
        routes.MapGet("{shiftId:guid}/movements", GetMovements)
            .RequireAuthorization(PolicyNames.Permission(Permission.CashRegisterView))
            .Produces<CursorPageResponse<CashMovementResponse>>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Open(
        OpenCashShiftCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/cash-shifts/{r.Id}", r));
    }

    private static async Task<IResult> GetAll(
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetCashShiftsQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Close(
        CloseCashShiftCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { ShiftId = null }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> CloseById(
        Guid shiftId,
        CloseCashShiftCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { ShiftId = shiftId }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Confirm(
        Guid shiftId,
        ConfirmCashShiftCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { ShiftId = shiftId }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetMyPendingValidation(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyPendingValidationShiftsQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetCurrent(
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetCurrentCashShiftQuery(), ct);
        return result.ToHttpResult(r => r is null ? TypedResults.NoContent() : TypedResults.Ok(r));
    }

    private static async Task<IResult> RecordWithdrawal(
        RecordCashMovementCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { Type = MovementType.Out }, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/cash-shifts/{r.CashShiftId}/movements", r));
    }

    private static async Task<IResult> RecordSupplement(
        RecordCashMovementCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { Type = MovementType.In }, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/cash-shifts/{r.CashShiftId}/movements", r));
    }

    private static async Task<IResult> GetById(
        Guid shiftId,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetCashShiftByIdQuery(shiftId), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetMovements(
        Guid shiftId,
        [FromQuery(Name = "cursor")] string? cursor,
        [FromQuery(Name = "page-size")] int? pageSize,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetCashShiftMovementsQuery(shiftId, new PageRequest(cursor, pageSize)), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }
}
