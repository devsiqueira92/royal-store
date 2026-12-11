using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Permissions;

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
        var result = await _cashShiftRepository.GetByIdWithOperatorNameAsync(request.CashShiftId, cancellationToken);
        if (result is null)
            return Error.NotFound("cashshift.not_found", "Cash shift not found.");

        var totals = await _saleRepository.GetShiftSalesTotalsAsync(result.Shift.Id, cancellationToken);

        var shift = result.Shift;
        var canClose = shift.ClosedAt is null
            && (shift.IsOperatedBy(_currentUserService.CurrentUserId)
                || _currentUserService.HasPermission(Permission.CashRegisterClose));

        return CashShiftDetailsResponse.From(shift, result.OperatorName, totals, canClose);
    }
}
