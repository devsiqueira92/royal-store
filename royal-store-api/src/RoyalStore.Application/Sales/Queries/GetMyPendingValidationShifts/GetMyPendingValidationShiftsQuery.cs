using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Sales.Queries.GetMyPendingValidationShifts;

/// <summary>The caller's shifts closed by the system that wait for validation, oldest first. While there is one,
/// the caller cannot open another.</summary>
public sealed record GetMyPendingValidationShiftsQuery : IRequest<Result<IReadOnlyList<PendingValidationShiftResponse>>>;

public sealed class GetMyPendingValidationShiftsQueryHandler(
    ICashShiftRepository cashShiftRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<GetMyPendingValidationShiftsQuery, Result<IReadOnlyList<PendingValidationShiftResponse>>>
{
    public async Task<Result<IReadOnlyList<PendingValidationShiftResponse>>> Handle(
        GetMyPendingValidationShiftsQuery request, CancellationToken cancellationToken)
    {
        if (currentUserService.CurrentUserId is not { } userId)
            return Result<IReadOnlyList<PendingValidationShiftResponse>>.Success([]);

        var shifts = await cashShiftRepository.GetPendingValidationByUserIdAsync(userId, cancellationToken);
        return Result<IReadOnlyList<PendingValidationShiftResponse>>.Success(
            shifts.Select(s => new PendingValidationShiftResponse(s.Id, s.OpenedAt)).ToList());
    }
}
