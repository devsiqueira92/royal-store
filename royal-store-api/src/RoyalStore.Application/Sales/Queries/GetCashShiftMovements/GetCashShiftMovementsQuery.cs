using MediatR;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Sales.Queries.GetCashShiftMovements;

/// <summary>A shift's movements (supplements, withdrawals and sales), newest first, one cursor page at a time.</summary>
public sealed record GetCashShiftMovementsQuery(Guid CashShiftId, PageRequest? Page = null)
    : IRequest<Result<CursorPageResponse<CashMovementResponse>>>;
