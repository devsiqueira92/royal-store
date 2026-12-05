using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Launch;

/// <summary>
/// Someone opened the launch page: only when, never who. Deliberately not an <see cref="IAuditableEntity"/>, whose
/// <c>CreatedBy</c> would name a visitor who happens to be signed in.
/// </summary>
public sealed class LaunchVisit : Entity
{
    public DateTimeOffset VisitedAt { get; private set; }

    private LaunchVisit() : base(Guid.NewGuid()) { }

    public static LaunchVisit Create(DateTimeOffset now) => new() { VisitedAt = now };
}
