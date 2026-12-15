using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Permissions;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Sales.Queries.GetCashShiftById;

public sealed class GetCashShiftByIdQueryHandler
    : IRequestHandler<GetCashShiftByIdQuery, Result<CashShiftDetailsResponse>>
{
    private readonly ICashShiftRepository _cashShiftRepository;
    private readonly ISaleRepository _saleRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetCashShiftByIdQueryHandler(
        ICashShiftRepository cashShiftRepository,
        ISaleRepository saleRepository,
        ICurrentUserService currentUserService)
    {
        _cashShiftRepository = cashShiftRepository;
        _saleRepository = saleRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<CashShiftDetailsResponse>> Handle(
        GetCashShiftByIdQuery request,
        CancellationToken cancellationToken)
    {
        // Any shift of the caller's store, open or closed, regardless of owner. The tenant query
        // filter makes another store's shift indistinguishable from a missing one.
        var shift = await _cashShiftRepository.GetDetailsByIdAsync(request.CashShiftId, cancellationToken);
        if (shift is null)
            return CashShiftErrors.NotFound;

        var totals = await _saleRepository.GetShiftSalesTotalsAsync(shift.Id, cancellationToken);

        // Open: may close it; closed by the system: may confirm it.
        var canClose = shift.Status != CashShiftStatus.Closed
            && (CashShift.IsOperator(shift.UserId, _currentUserService.CurrentUserId)
                || _currentUserService.HasPermission(Permission.CashRegisterClose));

        return CashShiftDetailsResponse.From(shift, totals, canClose);
    }
}
