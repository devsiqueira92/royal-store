using MediatR;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Sales.Commands.CloseCashShift;

/// <param name="ShiftId">The shift to close. Endpoints always set it from the route, never from the body:
/// null closes the caller's own open shift.</param>
public record CloseCashShiftCommand(
    decimal ActualEndingCash,
    string? ClosingNote,
    Guid? ShiftId = null) : IRequest<Result<CloseCashShiftResponse>>;
