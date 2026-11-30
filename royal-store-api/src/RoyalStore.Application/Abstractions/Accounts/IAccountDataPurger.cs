namespace RoyalStore.Application.Abstractions.Accounts;

/// <summary>Irreversible erasure behind an <c>AccountDeletionRequest</c>.</summary>
public interface IAccountDataPurger
{
    /// <summary>Deletes every row of the tenant, its users and finally the tenant itself.</summary>
    Task PurgeTenantAsync(Guid tenantId, CancellationToken ct = default);

    /// <summary>Erases one user's personal data and anonymizes their identity row, keeping the
    /// store's own records (sales, cash shifts) that point at it.</summary>
    Task PurgeUserAsync(string userId, CancellationToken ct = default);
}
