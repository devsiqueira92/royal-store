using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Permissions;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Sales.Commands.CloseCashShift;

public sealed class CloseCashShiftCommandHandler
    : IRequestHandler<CloseCashShiftCommand, Result<CloseCashShiftResponse>>
{
    private readonly ICashShiftRepository _cashShiftRepository;
    private readonly ISaleRepository _saleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    public CloseCashShiftCommandHandler(
        ICashShiftRepository cashShiftRepository,
        ISaleRepository saleRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _cashShiftRepository = cashShiftRepository;
        _saleRepository = saleRepository;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<Result<CloseCashShiftResponse>> Handle(
        CloseCashShiftCommand command,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.CurrentUserId ?? string.Empty;

        CashShift? shift;
        if (command.ShiftId is { } shiftId)
        {
            // Any open shift of the caller's store: its operator, or anyone allowed to close registers.
            shift = await _cashShiftRepository.GetByIdForUpdateAsync(shiftId, cancellationToken);
            if (shift is null)
                return Error.NotFound("cashshift.not_found", "Cash shift not found.");

            if (!shift.IsOperatedBy(userId) && !_currentUserService.HasPermission(Permission.CashRegisterClose))
                return Error.Forbidden("cashshift.close_forbidden",
                    "Only the shift's operator or a user allowed to close registers can close this shift.");
        }
        else
        {
            shift = await _cashShiftRepository.GetOpenByUserIdAsync(userId, cancellationToken);
            if (shift is null)
                return Error.NotFound("cashshift.no_open_shift", "No active cash shift found for this user.");
        }

        var totals = await _saleRepository.GetShiftSalesTotalsAsync(shift.Id, cancellationToken);

        var closeResult = shift.Close(command.ActualEndingCash, totals.CashSales, command.ClosingNote);
        if (!closeResult.IsSuccess)
            return closeResult.Error;

        await _cashShiftRepository.UpdateAsync(shift, cancellationToken);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A movement was recorded on this shift after it was loaded — the expected ending cash
            // computed above is stale, so nothing is committed and the caller retries.
            return Error.Conflict("cashshift.concurrent_update",
                "The cash shift was changed by another operation. Refresh and try again.");
        }

        return new CloseCashShiftResponse(
            shift.Id,
            shift.ClosedAt!.Value,
            shift.ExpectedEndingCash!.Value,
            shift.ActualEndingCash!.Value,
            shift.ClosingNote);
    }
}
