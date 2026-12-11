using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Sales.Queries.GetCashShiftMovements;

public sealed class GetCashShiftMovementsQueryHandler(ICashShiftRepository cashShiftRepository)
    : IRequestHandler<GetCashShiftMovementsQuery, Result<CursorPageResponse<CashMovementResponse>>>
{
    public async Task<Result<CursorPageResponse<CashMovementResponse>>> Handle(
        GetCashShiftMovementsQuery request,
        CancellationToken cancellationToken)
    {
        var page = request.Page ?? new PageRequest();
        var after = CursorCodec.Decode<CashMovementsCursor>(page.Cursor);
        if (after.IsFailure)
            return after.Error;

        // Any shift of the caller's store, open or closed, regardless of owner. The tenant query filter
        // makes another store's shift indistinguishable from a missing one. One extra row tells whether
        // another page exists.
        var rows = await cashShiftRepository.GetMovementsPageAsync(
            request.CashShiftId, after.Value, page.Size + 1, cancellationToken);
        if (rows is null)
            return CashShiftErrors.NotFound;

        return CursorPage.Create(
            rows, page.Size, m => new CashMovementsCursor(m.MovedAt, m.Id), CashMovementResponse.From);
    }
}
