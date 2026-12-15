namespace RoyalStore.Application.Sales.DTOs;

/// <summary>A shift of the caller closed by the system, waiting for validation.</summary>
public sealed record PendingValidationShiftResponse(Guid Id, DateTime OpenedAt);
