namespace RoyalStore.Application.Abstractions.Security;

public interface ISecurityAuditService
{
    /// <summary>Saves the event at once, in its own transaction. For events that must stay even when the request
    /// fails, such as a refused login.</summary>
    Task RecordAsync(
        string eventType,
        Guid tenantId,
        string failureReason,
        string obfuscatedIdentifier,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the event to the current unit of work without saving: it is committed by the caller's
    /// <c>SaveChangesAsync</c>, together with the change it records, or not at all.</summary>
    void Stage(string eventType, Guid tenantId, string detail, string actor);
}
