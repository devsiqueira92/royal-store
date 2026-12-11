namespace RoyalStore.Application.Abstractions.Data;

/// <summary>One shift as the details screen reads it: its columns, the operator's display name and the
/// supplement/withdrawal totals, all summed by the database so the movements are never loaded.</summary>
public sealed record CashShiftDetailsRow(
    Guid Id,
    string? UserId,
    string? OperatorName,
    decimal StartingCash,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    decimal? ExpectedEndingCash,
    decimal? ActualEndingCash,
    string? ClosingNote,
    decimal TotalSupplements,
    decimal TotalWithdrawals);
