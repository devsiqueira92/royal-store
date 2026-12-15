namespace RoyalStore.Application.Abstractions.Data;

/// <summary>A cash shift closed by the system that nobody confirmed yet: what its notification needs.</summary>
public sealed record PendingValidationShift(Guid Id, string? UserId, string? OperatorName, DateTime OpenedAt);
