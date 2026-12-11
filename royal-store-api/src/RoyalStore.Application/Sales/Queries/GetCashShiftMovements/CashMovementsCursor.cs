namespace RoyalStore.Application.Sales.Queries.GetCashShiftMovements;

/// <summary>Keyset key of a shift's movements: newest first, then by <see cref="Id"/> so movements recorded at the
/// same instant keep a stable order.</summary>
public sealed record CashMovementsCursor(DateTime MovedAt, Guid Id);
