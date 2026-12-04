namespace RoyalStore.Application.Abstractions.Data;

/// <summary>A customer to be phoned on their birthday, with no more than the notification needs.</summary>
public sealed record CustomerBirthDate(Guid Id, string Name, DateOnly BirthDate, bool HasPhone);
