using MediatR;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Sales.Commands.ConfirmCashShift;

/// <summary>Confirms a shift the system closed at the end of its day, with the cash counted in the drawer.</summary>
/// <param name="ShiftId">Always set by the endpoint from the route, never from the body.</param>
public sealed record ConfirmCashShiftCommand(
    decimal ActualEndingCash,
    string? ClosingNote,
    Guid ShiftId = default) : IRequest<Result<CloseCashShiftResponse>>;
