using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.Application.Sales.Commands.ConfirmCashShift;

/// <summary>The same people who may close a shift may confirm it: its operator, or anyone allowed to close registers.</summary>
public sealed class ConfirmCashShiftCommandHandler(
    ICashShiftRepository cashShiftRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService,
    TimeProvider timeProvider)
    : IRequestHandler<ConfirmCashShiftCommand, Result<CloseCashShiftResponse>>
{
    public async Task<Result<CloseCashShiftResponse>> Handle(
        ConfirmCashShiftCommand command, CancellationToken cancellationToken)
    {
        var shift = await cashShiftRepository.GetByIdForUpdateAsync(command.ShiftId, cancellationToken);
        if (shift is null)
            return CashShiftErrors.NotFound;

        if (!shift.IsOperatedBy(currentUserService.CurrentUserId)
            && !currentUserService.HasPermission(Permission.CashRegisterClose))
            return CashShiftErrors.ConfirmForbidden;

        var confirmed = shift.ConfirmValidation(
            command.ActualEndingCash, command.ClosingNote, timeProvider.GetUtcNow().UtcDateTime);
        if (confirmed.IsFailure)
            return confirmed.Error;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Confirmed by someone else in the meantime.
            return CashShiftErrors.ConcurrentUpdate;
        }

        return new CloseCashShiftResponse(
            shift.Id,
            shift.ClosedAt!.Value,
            shift.ExpectedEndingCash!.Value,
            shift.ActualEndingCash!.Value,
            shift.ClosingNote);
    }
}
