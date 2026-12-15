using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Abstractions.Data;

public sealed record CashShiftWithMovementTotals(
    Guid Id,
    string? UserId,
    string? UserName,
    decimal StartingCash,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    CashShiftStatus Status,
    decimal TotalSupplements,
    decimal TotalWithdrawals,
    int MovementCount);
