namespace RoyalStore.Application.Abstractions.Billing;

/// <summary>
/// The integrations the current store may use: on its subscription and confirmed by the provider, until the provider
/// confirms their removal. No subscription, or billing not started: none.
/// </summary>
public interface ITenantAddonAccess
{
    Task<bool> HasAsync(string addonCode, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetUsableCodesAsync(CancellationToken ct = default);
}
